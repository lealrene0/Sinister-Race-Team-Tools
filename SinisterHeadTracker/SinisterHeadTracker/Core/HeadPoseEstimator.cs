using System;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Resolve a pose 3D real da cabeça (Yaw/Pitch/Roll) a partir de 16 pontos
    /// fiduciais 2D via solvePnPRansac contra um modelo 3D genérico de rosto.
    ///
    /// Esta classe não sabe (nem precisa saber) se os pontos vieram de uma
    /// detecção fresca do PFLD ou de rastreamento por optical flow - só espera
    /// receber as posições atuais, na ordem fixa das constantes Pt* abaixo.
    ///
    /// Por que isso resolve "vira a cabeça e ele lê como se tivesse ido de lado":
    /// solvePnP encontra a rotação (R) E a translação (t) que melhor explicam
    /// onde os pontos 2D caíram na imagem, dado um modelo 3D fixo e rígido.
    /// Rotação e translação saem como parâmetros SEPARADOS matematicamente.
    ///
    /// Com 16 pontos (6 a mais que a versão anterior: cantos internos dos
    /// olhos, meio das sobrancelhas, topo/base do lábio) + RANSAC, o ajuste
    /// fica bem mais resistente a qualquer ponto individual ruim - o algoritmo
    /// literalmente descarta o que não bate com o resto, em vez de deixar
    /// contaminar a rotação inteira.
    ///
    /// IMPORTANTE: se Yaw/Pitch saírem com o sinal trocado (ex: vira pra
    /// direita e o carro olha pra esquerda) na sua câmera/posição específica,
    /// isso é só uma questão de convenção de eixo — use os checkboxes
    /// "Inverter Yaw" / "Inverter Pitch" que já existem na interface. Não
    /// precisa mexer neste arquivo.
    /// </summary>
    public class HeadPoseEstimator
    {
        // Posição de cada ponto dentro do array que TryEstimate espera -
        // NÃO é mais índice dentro dos 106 pontos do PFLD (isso agora é
        // responsabilidade do FaceTracker, que extrai esses pontos na detecção
        // fresca e depois rastreia por optical flow nos frames seguintes).
        public const int PtNoseTip = 0;
        public const int PtChin = 1;
        public const int PtEyeImgLeft = 2;
        public const int PtEyeImgRight = 3;
        public const int PtMouthImgLeft = 4;
        public const int PtMouthImgRight = 5;
        public const int PtPupilImgLeft = 6;
        public const int PtPupilImgRight = 7;
        public const int PtBrowMid = 8;
        public const int PtNoseBridgeLow = 9;
        public const int PtEyeInnerLeft = 10;
        public const int PtEyeInnerRight = 11;
        public const int PtBrowArchLeft = 12;
        public const int PtBrowArchRight = 13;
        public const int PtMouthTop = 14;
        public const int PtMouthBottom = 15;
        public const int PointCount = 16;

        private static readonly MCvPoint3D32f[] ModelPoints = new[]
        {
            new MCvPoint3D32f(0f, 0f, 0f),           // ponta do nariz
            new MCvPoint3D32f(0f, -330f, -65f),      // queixo
            new MCvPoint3D32f(-225f, 170f, -135f),   // canto ext. olho (img-esquerda)
            new MCvPoint3D32f(225f, 170f, -135f),    // canto ext. olho (img-direita)
            new MCvPoint3D32f(-150f, -150f, -125f),  // canto da boca (img-esquerda)
            new MCvPoint3D32f(150f, -150f, -125f),   // canto da boca (img-direita)
            new MCvPoint3D32f(-160f, 178f, -110f),   // pupila esquerda
            new MCvPoint3D32f(160f, 184f, -110f),    // pupila direita
            new MCvPoint3D32f(0f, 184f, -145f),      // glabela (entre sobrancelhas)
            new MCvPoint3D32f(0f, 61f, -25f),        // ponte do nariz, acima da ponta
            new MCvPoint3D32f(-93f, 163f, -140f),    // canto interno olho (img-esquerda)
            new MCvPoint3D32f(85f, 167f, -140f),     // canto interno olho (img-direita)
            new MCvPoint3D32f(-195f, 299f, -120f),   // meio da sobrancelha (img-esquerda)
            new MCvPoint3D32f(173f, 303f, -120f),    // meio da sobrancelha (img-direita)
            new MCvPoint3D32f(5f, -117f, -115f),     // topo do lábio superior (arco de cupido)
            new MCvPoint3D32f(9f, -190f, -105f),     // base do lábio inferior
        };

        private Mat? _rvec;
        private Mat? _tvec;
        private bool _hasPrevious;

        /// <param name="points">Exatamente 16 pontos, na MESMA ordem de ModelPoints
        /// (ver constantes Pt* acima) - já sejam de uma detecção fresca ou de
        /// optical flow rastreando os pontos do frame anterior.</param>
        /// <param name="confidence">Fração de pontos que o RANSAC considerou
        /// "inlier" (0 a 1) - aproximação prática de "quão confiável está a
        /// medição deste frame", inspirada na incerteza que o NeuralNet Tracker
        /// do opentrack usa (lá vem de uma rede treinada especificamente pra
        /// isso; aqui é uma estimativa a partir do que o RANSAC já calcula).</param>
        public bool TryEstimate(PointF[] points, int frameWidth, int frameHeight,
            out float yawDeg, out float pitchDeg, out float rollDeg, out float confidence)
        {
            yawDeg = pitchDeg = rollDeg = 0;
            confidence = 0f;
            if (points == null || points.Length < PointCount) return false;

            try
            {
                using (VectorOfPoint3D32F objectPoints = new VectorOfPoint3D32F(ModelPoints))
                using (VectorOfPointF imgPoints = new VectorOfPointF(points))
                using (Matrix<double> cameraMatrix = BuildCameraMatrix(frameWidth, frameHeight))
                using (Matrix<double> distCoeffs = new Matrix<double>(4, 1))
                using (Mat inliers = new Mat())
                {
                    distCoeffs[0, 0] = 0; distCoeffs[1, 0] = 0; distCoeffs[2, 0] = 0; distCoeffs[3, 0] = 0;

                    _rvec ??= new Mat();
                    _tvec ??= new Mat();

                    // RANSAC: com 16 pontos, se algum vier ruim num frame específico
                    // (landmark mal detectado, oclusão parcial), o algoritmo consegue
                    // identificar que ele não bate com o resto e ignora, em vez de
                    // deixar um ponto ruim contaminar a rotação inteira.
                    bool ok = CvInvoke.SolvePnPRansac(
                        objectPoints, imgPoints, cameraMatrix, distCoeffs,
                        _rvec, _tvec, _hasPrevious,
                        iterationsCount: 100, reprojectionError: 8.0f, confident: 0.99,
                        inliers: inliers, flags: SolvePnpMethod.Iterative);

                    if (!ok) return false;
                    _hasPrevious = true;

                    // Quantos dos 16 pontos o RANSAC considerou consistentes com o
                    // resto - é a nossa aproximação de "confiança da medição".
                    int inlierCount = inliers.IsEmpty ? 0 : inliers.Rows * inliers.Cols;
                    confidence = Math.Clamp(inlierCount / (float)PointCount, 0f, 1f);

                    using (Mat rotMat = new Mat())
                    {
                        CvInvoke.Rodrigues(_rvec, rotMat);
                        double[,] r = (double[,])rotMat.GetData();

                        double yaw = Math.Atan2(r[1, 0], r[0, 0]);
                        double pitch = Math.Atan2(-r[2, 0], Math.Sqrt(r[2, 1] * r[2, 1] + r[2, 2] * r[2, 2]));
                        double roll = Math.Atan2(r[2, 1], r[2, 2]);

                        yawDeg = (float)(yaw * 180.0 / Math.PI);
                        pitchDeg = (float)(pitch * 180.0 / Math.PI);
                        rollDeg = (float)(roll * 180.0 / Math.PI);
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Projeta 3 eixos 3D (X, Y, Z) saindo da ponta do nariz de volta pra
        /// imagem 2D, usando a MESMA rotação/translação já calculadas em
        /// TryEstimate - é só a visualização da pose que já temos.
        /// </summary>
        public bool TryProjectAxes(int frameWidth, int frameHeight, float axisLength,
            out PointF origin, out PointF xAxisEnd, out PointF yAxisEnd, out PointF zAxisEnd)
        {
            origin = xAxisEnd = yAxisEnd = zAxisEnd = PointF.Empty;
            if (!_hasPrevious || _rvec == null || _tvec == null) return false;

            MCvPoint3D32f[] axisPoints3D =
            {
                new MCvPoint3D32f(0f, 0f, 0f),
                new MCvPoint3D32f(axisLength, 0f, 0f),
                new MCvPoint3D32f(0f, -axisLength, 0f),
                new MCvPoint3D32f(0f, 0f, axisLength),
            };

            try
            {
                using (VectorOfPoint3D32F objectPoints = new VectorOfPoint3D32F(axisPoints3D))
                using (Matrix<double> cameraMatrix = BuildCameraMatrix(frameWidth, frameHeight))
                using (Matrix<double> distCoeffs = new Matrix<double>(4, 1))
                using (VectorOfPointF projected = new VectorOfPointF())
                {
                    distCoeffs[0, 0] = 0; distCoeffs[1, 0] = 0; distCoeffs[2, 0] = 0; distCoeffs[3, 0] = 0;

                    CvInvoke.ProjectPoints(objectPoints, _rvec, _tvec, cameraMatrix, distCoeffs, projected);

                    PointF[] pts = projected.ToArray();
                    if (pts.Length < 4) return false;

                    origin = pts[0];
                    xAxisEnd = pts[1];
                    yAxisEnd = pts[2];
                    zAxisEnd = pts[3];
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static Matrix<double> BuildCameraMatrix(int frameWidth, int frameHeight)
        {
            double focalLength = frameWidth;
            double cx = frameWidth / 2.0;
            double cy = frameHeight / 2.0;

            var cameraMatrix = new Matrix<double>(3, 3);
            cameraMatrix[0, 0] = focalLength; cameraMatrix[0, 1] = 0; cameraMatrix[0, 2] = cx;
            cameraMatrix[1, 0] = 0; cameraMatrix[1, 1] = focalLength; cameraMatrix[1, 2] = cy;
            cameraMatrix[2, 0] = 0; cameraMatrix[2, 1] = 0; cameraMatrix[2, 2] = 1;
            return cameraMatrix;
        }

        public void Reset()
        {
            _hasPrevious = false;
            _rvec?.Dispose();
            _tvec?.Dispose();
            _rvec = null;
            _tvec = null;
        }
    }
}
