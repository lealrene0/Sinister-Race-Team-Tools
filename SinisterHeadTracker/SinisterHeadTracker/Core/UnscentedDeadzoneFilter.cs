using System;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Filtro de zona morta adaptativa à incerteza, tradução de
    /// tracker-neuralnet/deadzone_filter.cpp do opentrack (licença ISC, ver
    /// THIRD_PARTY_NOTICES.txt). Esta é a peça central de por que o NeuralNet
    /// Tracker é tão mais suave: em vez de um limiar fixo, o tamanho da zona
    /// morta se adapta à incerteza que a REDE NEURAL devolve pra cada medição -
    /// quando a rede está confiante, deixa passar quase tudo; quando está
    /// incerta (luz ruim, ângulo difícil), atenua bem mais.
    ///
    /// Matemática: usa um Unscented Transform (o mesmo princípio de um Unscented
    /// Kalman Filter) pra propagar a incerteza da rede (dada em espaço da
    /// imagem/recorte) através da transformação não-linear pra pose no mundo
    /// 3D, chegando numa covariância do deslocamento em relação à pose anterior.
    /// O tamanho desse deslocamento é comparado (distância de Mahalanobis) contra
    /// essa incerteza pra decidir quanto atenuar - suave (sigmoide), não abrupto.
    /// </summary>
    public sealed class UnscentedDeadzoneFilter
    {
        private const int Dim = 6; // 3 posição + 3 rotação (vetor de rotação)
        private const int NumSigmas = 2 * Dim + 1;
        private const double ImgScale = 200.0;   // mesma escala de reparametrização do opentrack
        private const double WorldScale = 1000.0; // mm

        // Parâmetros do Merwe Scaled Sigma Points - mesmos defaults do opentrack.
        private const double Alpha = 0.01;
        private const double Beta = 2.0;
        private const double Kappa = 3.0 - Dim;
        private static readonly double Lambda = Alpha * Alpha * (Dim + Kappa) - Dim;
        private static readonly double Wm0 = Lambda / (Dim + Lambda);
        private static readonly double Wc0 = Wm0 + (1.0 - Alpha * Alpha + Beta);
        private static readonly double Wi = 0.5 / (Dim + Lambda);
        private static readonly double SigmaScale = Math.Sqrt(Lambda + Dim);

        public double DeadzoneSize = 1.0;     // "deadzone-size" do opentrack
        public double DeadzoneHardness = 1.5; // "deadzone-hardness" do opentrack

        private Quat _prevRot = Quat.Identity;
        private double[] _prevPos = new double[3];
        private bool _hasPrevious;

        public void Reset() => _hasPrevious = false;

        /// <summary>
        /// Aplica o filtro. <paramref name="face2World"/> converte (rotação na
        /// imagem, centro, tamanho) -&gt; (rotação no mundo, posição no mundo em mm) -
        /// normalmente PoseMath.FaceToWorld com os intrínsecos da câmera atual.
        /// </summary>
        public (Quat rot, double[] pos) Apply(Face face,
            Func<Quat, double, double, double, (Quat rot, double[] pos)> face2World)
        {
            if (!_hasPrevious)
            {
                var (rot0, pos0) = face2World(face.Rotation, face.CenterX, face.CenterY, face.Size);
                _prevRot = rot0; _prevPos = pos0; _hasPrevious = true;
                return (rot0, pos0);
            }

            // Fator de Cholesky da incerteza combinada (posição/tamanho + rotação),
            // já reparametrizado na escala usada pros sigma points.
            var covTril = new double[Dim, Dim];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j <= i; j++)
                    covTril[i, j] = face.CenterSizeCovTril[i, j] / ImgScale;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j <= i; j++)
                    covTril[3 + i, 3 + j] = face.RotAxisCovTril[i, j];

            // U = L^T * sqrt(lambda+dim) (L já é o fator triangular inferior).
            var sigmas = new double[NumSigmas][];
            sigmas[0] = new double[Dim];
            for (int k = 0; k < Dim; k++)
            {
                var plus = new double[Dim];
                var minus = new double[Dim];
                for (int row = 0; row < Dim; row++)
                {
                    // U.row(k) = coluna k de L, transposta -> U[k,row] = L[row,k]
                    double u = (row >= k) ? covTril[row, k] * SigmaScale : 0.0;
                    plus[row] = u;
                    minus[row] = -u;
                }
                sigmas[k + 1] = plus;
                sigmas[Dim + k + 1] = minus;
            }

            // Referência anterior, na escala de mundo reparametrizada.
            var prevPosScaled = new[] { _prevPos[0] / WorldScale, _prevPos[1] / WorldScale, _prevPos[2] / WorldScale };

            var deltas = new double[NumSigmas][];
            for (int s = 0; s < NumSigmas; s++)
            {
                var sp = sigmas[s];
                Quat dr = Quat.FromRotVec(sp[3], sp[4], sp[5]);
                Quat rotImg = face.Rotation * dr;
                double cx = face.CenterX + sp[0] * ImgScale;
                double cy = face.CenterY + sp[1] * ImgScale;
                double sz = Math.Max(0.1 * face.Size, face.Size + sp[2] * ImgScale);

                var (worldRot, worldPos) = face2World(rotImg, cx, cy, sz);
                double px = worldPos[0] / WorldScale, py = worldPos[1] / WorldScale, pz = worldPos[2] / WorldScale;

                Quat relRot = _prevRot.Conjugate() * worldRot;
                relRot.ToRotVec(out double rvx, out double rvy, out double rvz);

                deltas[s] = new[] { px - prevPosScaled[0], py - prevPosScaled[1], pz - prevPosScaled[2], rvx, rvy, rvz };
            }

            // Estatísticas do unscented transform: média e covariância ponderadas.
            var mean = new double[Dim];
            for (int s = 0; s < NumSigmas; s++)
            {
                double w = s == 0 ? Wm0 : Wi;
                for (int i = 0; i < Dim; i++) mean[i] += w * deltas[s][i];
            }
            var cov = new double[Dim, Dim];
            for (int s = 0; s < NumSigmas; s++)
            {
                double w = s == 0 ? Wc0 : Wi;
                for (int i = 0; i < Dim; i++)
                {
                    double di = deltas[s][i] - mean[i];
                    for (int j = 0; j < Dim; j++)
                    {
                        double dj = deltas[s][j] - mean[j];
                        cov[i, j] += w * di * dj;
                    }
                }
            }

            double attenuation = 1.0;
            if (PoseMath.Cholesky(cov, out double[,] L) && TrySolve(L, mean, out double[] y))
            {
                double lenDivSigmaSqr = 0;
                for (int i = 0; i < Dim; i++) lenDivSigmaSqr += mean[i] * y[i];
                double val = Math.Sqrt(Math.Max(0, lenDivSigmaSqr));
                attenuation = Sigmoid((val - DeadzoneSize) * DeadzoneHardness);
            }

            var scaledOffset = new double[Dim];
            for (int i = 0; i < Dim; i++) scaledOffset[i] = mean[i] * attenuation;

            Quat offsetRot = Quat.FromRotVec(scaledOffset[3], scaledOffset[4], scaledOffset[5]);
            Quat newRot = (_prevRot * offsetRot).Normalized();
            var newPos = new[]
            {
                (prevPosScaled[0] + scaledOffset[0]) * WorldScale,
                (prevPosScaled[1] + scaledOffset[1]) * WorldScale,
                (prevPosScaled[2] + scaledOffset[2]) * WorldScale,
            };

            _prevRot = newRot;
            _prevPos = newPos;
            return (newRot, newPos);
        }

        /// <summary>Resolve L*Lt*x = rhs (L é o fator de Cholesky) via substituição direta/reversa.</summary>
        private static bool TrySolve(double[,] L, double[] rhs, out double[] x)
        {
            int n = rhs.Length;
            var y = new double[n];
            for (int i = 0; i < n; i++)
            {
                double sum = rhs[i];
                for (int k = 0; k < i; k++) sum -= L[i, k] * y[k];
                if (Math.Abs(L[i, i]) < 1e-15) { x = Array.Empty<double>(); return false; }
                y[i] = sum / L[i, i];
            }
            x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = y[i];
                for (int k = i + 1; k < n; k++) sum -= L[k, i] * x[k];
                x[i] = sum / L[i, i];
            }
            return true;
        }

        private static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));
    }
}
