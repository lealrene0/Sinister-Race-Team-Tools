using System;

namespace SinisterHeadTracker.Core
{
    /// <summary>Quaternion (w, x, y, z) com a mesma convenção do cv::Quat do OpenCV.</summary>
    public readonly struct Quat
    {
        public readonly double W, X, Y, Z;

        public Quat(double w, double x, double y, double z) { W = w; X = x; Y = y; Z = z; }

        public static readonly Quat Identity = new Quat(1, 0, 0, 0);

        public static Quat operator *(Quat a, Quat b) => new Quat(
            a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z,
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
            a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W);

        public Quat Conjugate() => new Quat(W, -X, -Y, -Z);

        public Quat Normalized()
        {
            double n = Math.Sqrt(W * W + X * X + Y * Y + Z * Z);
            return n < 1e-30 ? Identity : new Quat(W / n, X / n, Y / n, Z / n);
        }

        public static Quat FromAxisAngle(double angle, double ax, double ay, double az)
        {
            double s = Math.Sin(angle / 2);
            return new Quat(Math.Cos(angle / 2), ax * s, ay * s, az * s);
        }

        /// <summary>Equivalente a cv::Quat::createFromRvec.</summary>
        public static Quat FromRotVec(double rx, double ry, double rz)
        {
            double a = Math.Sqrt(rx * rx + ry * ry + rz * rz);
            if (a < 1e-12) return Identity;
            return FromAxisAngle(a, rx / a, ry / a, rz / a);
        }

        /// <summary>Equivalente ao cvcontrib::toRotVec do opentrack (versão "melhorada" deles).</summary>
        public void ToRotVec(out double rx, out double ry, out double rz)
        {
            double len = Math.Sqrt(X * X + Y * Y + Z * Z);
            double angle = Math.Atan2(len, W) * 2.0;
            double k = angle / (len + 1e-12);
            rx = X * k; ry = Y * k; rz = Z * k;
        }

        /// <summary>Matriz de rotação 3x3 (assume quaternion unitário).</summary>
        public double[,] ToMatrix()
        {
            var q = Normalized();
            double w = q.W, x = q.X, y = q.Y, z = q.Z;
            return new double[,]
            {
                { 1 - 2 * (y * y + z * z), 2 * (x * y - z * w),     2 * (x * z + y * w) },
                { 2 * (x * y + z * w),     1 - 2 * (x * x + z * z), 2 * (y * z - x * w) },
                { 2 * (x * z - y * w),     2 * (y * z + x * w),     1 - 2 * (x * x + y * y) },
            };
        }
    }

    /// <summary>Resultado de uma inferência da rede de pose (equivale a PoseEstimator::Face do opentrack).</summary>
    public sealed class Face
    {
        public Quat Rotation;
        public double[,] RotAxisCovTril = new double[3, 3];    // incerteza da rotação (fator de Cholesky)
        public double CenterX, CenterY, Size;
        public double[,] CenterSizeCovTril = new double[3, 3]; // incerteza de posição/tamanho
        public double BoxX, BoxY, BoxW, BoxH;
    }

    /// <summary>
    /// Geometria de câmera e conversões de pose, traduzidas de
    /// opentrack/tracker-neuralnet/ftnoir_tracker_neuralnet.cpp (licença ISC).
    /// </summary>
    public static class PoseMath
    {
        public const double HeadSizeMm = 200.0;
        public const double DefaultFovDeg = 56.0;

        public static void Intrinsics(double aspect, double fovDeg, out double focalW, out double focalH)
        {
            double diag = fovDeg * Math.PI / 180.0;
            double a2 = aspect * aspect;
            double fovW = 2.0 * Math.Atan(Math.Tan(diag / 2.0) / Math.Sqrt(1.0 + 1.0 / a2));
            double fovH = 2.0 * Math.Atan(Math.Tan(diag / 2.0) / Math.Sqrt(1.0 + a2));
            focalW = 1.0 / Math.Tan(0.5 * fovW);
            focalH = 1.0 / Math.Tan(0.5 * fovH);
        }

        /// <summary>Troca de convenção de eixos imagem -> mundo (é a sua própria inversa).</summary>
        public static Quat ImageToWorld(Quat q) => new Quat(q.W, -q.Z, -q.Y, -q.X);

        public static Quat RotationFromTwoVectors(double[] a, double[] b)
        {
            double cx = a[1] * b[2] - a[2] * b[1];
            double cy = a[2] * b[0] - a[0] * b[2];
            double cz = a[0] * b[1] - a[1] * b[0];
            double dot = a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
            double len = Math.Sqrt(cx * cx + cy * cy + cz * cz);
            if (!(len > 1e-12) || double.IsNaN(len)) return Quat.Identity;
            return Quat.FromAxisAngle(Math.Atan2(len, dot), cx / len, cy / len, cz / len);
        }

        /// <summary>Posição 3D (mm) do rosto a partir da posição/tamanho na imagem.</summary>
        public static double[] ImageToWorldPos(double x, double y, double size, int imgW, int imgH, double focalW, double focalH)
        {
            double headSizeVertical = 2.0 * size;
            double xpos = -(focalW * imgW * 0.5) / headSizeVertical * HeadSizeMm;
            double zpos = (x / imgW * 2.0 - 1.0) * xpos / focalW;
            double ypos = (y / imgH * 2.0 - 1.0) * xpos / focalH;
            return new[] { xpos, ypos, zpos };
        }

        public static void WorldToImage(double[] pos, int imgW, int imgH, double focalW, double focalH, out double x, out double y)
        {
            double xscr = pos[2] / pos[0] * focalW;
            double yscr = pos[1] / pos[0] * focalH;
            x = (xscr + 1.0) * 0.5 * imgW;
            y = (yscr + 1.0) * 0.5 * imgH;
        }

        /// <summary>
        /// Converte a saída da rede (rotação na imagem + centro + tamanho) em pose no mundo,
        /// incluindo a correção de perspectiva por o rosto não estar no centro da imagem.
        /// </summary>
        public static void FaceToWorld(Quat faceRot, double cx, double cy, double size, int imgW, int imgH,
            double focalW, double focalH, out Quat rot, out double[] pos)
        {
            pos = ImageToWorldPos(cx, cy, size, imgW, imgH, focalW, focalH);
            Quat correction = RotationFromTwoVectors(new[] { -1.0, 0.0, 0.0 }, pos);
            rot = correction * ImageToWorld(faceRot);
        }

        /// <summary>Yaw/Pitch/Roll em graus, mesma fórmula de NeuralNetTracker::data().</summary>
        public static void ToYawPitchRoll(Quat rot, out double yaw, out double pitch, out double roll)
        {
            var R = rot.ToMatrix();
            double mx0 = R[0, 0], mx1 = R[1, 0], mx2 = R[2, 0];
            double my1 = R[1, 1];
            double mz1 = R[1, 2];
            const double rad2deg = 180.0 / Math.PI;
            yaw = rad2deg * Math.Atan2(mx2, mx0);
            pitch = rad2deg * -Math.Atan2(-mx1, Math.Sqrt(mx2 * mx2 + mx0 * mx0));
            roll = -rad2deg * Math.Atan2(-mz1, my1);
        }

        /// <summary>Decomposição de Cholesky (L tal que A = L L^T). Retorna false se A não for positiva definida.</summary>
        public static bool Cholesky(double[,] a, out double[,] l)
        {
            int n = a.GetLength(0);
            l = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j <= i; j++)
                {
                    double sum = a[i, j];
                    for (int k = 0; k < j; k++) sum -= l[i, k] * l[j, k];
                    if (i == j)
                    {
                        if (!(sum > 0)) return false;
                        l[i, i] = Math.Sqrt(sum);
                    }
                    else
                    {
                        l[i, j] = sum / l[j, j];
                    }
                }
            }
            return true;
        }
    }
}
