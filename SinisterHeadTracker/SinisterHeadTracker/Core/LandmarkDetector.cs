using System;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Dnn;
using Emgu.CV.Structure;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Localiza 106 pontos fiduciais do rosto usando o modelo PFLD (MobileNetV3,
    /// pfld_v3.onnx) dentro da caixa que o SSD (FaceTracker) já detectou.
    ///
    /// VOLTAMOS pro PFLD depois de tentar o MediaPipe Face Mesh: aquele modelo
    /// (exportado originalmente pra Unity/Barracuda) usa uma camada PRelu que o
    /// importador ONNX do OpenCV não conseguiu rodar sem quebrar (mesmo erro
    /// nativo persistindo depois de 3 tentativas de correção diferentes na
    /// leitura dos dados - sinal de que o problema era no Forward() em si, não
    /// em como eu lia o resultado). O PFLD já é comprovadamente estável.
    ///
    /// Índices verificados EMPIRICAMENTE: rodei o modelo numa foto de teste,
    /// desenhei os 106 pontos numerados e conferi visualmente qual índice cai
    /// em cima de qual parte do rosto.
    /// </summary>
    public class LandmarkDetector
    {
        private const int InputSize = 112;
        private Net? _net;

        public bool IsLoaded => _net != null;

        public LandmarkDetector(string onnxModelPath)
        {
            try
            {
                if (System.IO.File.Exists(onnxModelPath))
                {
                    _net = DnnInvoke.ReadNetFromONNX(onnxModelPath);
                }
            }
            catch
            {
                _net = null;
            }
        }

        /// <summary>
        /// Roda a rede sobre o recorte do rosto (com margem) e devolve os 106
        /// pontos já convertidos para coordenadas de pixel no frame ORIGINAL.
        /// Retorna null se a rede não carregou ou a caixa for inválida.
        /// </summary>
        public PointF[]? DetectLandmarks(Image<Bgr, byte> fullFrame, Rectangle faceBox, out bool frameTooTight)
        {
            frameTooTight = false;
            if (_net == null) return null;

            // Margem ASSIMÉTRICA: a caixa da SSD costuma cortar rente perto da
            // boca/queixo, então damos bem mais espaço embaixo (queixo/mandíbula)
            // do que em cima (testa já sobra na maioria das detecções).
            Rectangle roi = ExpandBoxAsymmetric(faceBox, fullFrame.Width, fullFrame.Height,
                topRatio: 0.15f, bottomRatio: 0.40f, sideRatio: 0.20f, out frameTooTight);
            if (roi.Width <= 4 || roi.Height <= 4) return null;

            using (Image<Bgr, byte> crop = fullFrame.Copy(roi))
            using (Image<Bgr, byte> resized = crop.Resize(InputSize, InputSize, Inter.Linear))
            {
                // Mesmo pré-processamento do treino original: BGR, /255, sem subtração de média.
                using (Mat blob = DnnInvoke.BlobFromImage(resized, 1.0 / 255.0, new Size(InputSize, InputSize), new MCvScalar(0, 0, 0), false, false))
                {
                    _net.SetInput(blob);

                    using (Mat output = _net.Forward("output"))
                    {
                        // saída: [1, 212] = 106 pontos * (x,y) normalizados [0,1] relativos ao recorte
                        float[,] data = (float[,])output.GetData();

                        var points = new PointF[106];
                        for (int i = 0; i < 106; i++)
                        {
                            float nx = Math.Clamp(data[0, i * 2], 0f, 1f);
                            float ny = Math.Clamp(data[0, i * 2 + 1], 0f, 1f);
                            points[i] = new PointF(
                                roi.X + nx * roi.Width,
                                roi.Y + ny * roi.Height);
                        }
                        return points;
                    }
                }
            }
        }

        private static Rectangle ExpandBoxAsymmetric(Rectangle box, int frameW, int frameH,
            float topRatio, float bottomRatio, float sideRatio, out bool bottomClipped)
        {
            int mx = (int)(box.Width * sideRatio);
            int mTop = (int)(box.Height * topRatio);
            int mBottom = (int)(box.Height * bottomRatio);

            int x = Math.Max(0, box.X - mx);
            int y = Math.Max(0, box.Y - mTop);
            int wantedH = box.Height + mTop + mBottom;
            int h = Math.Min(frameH - y, wantedH);

            int shortfall = wantedH - h;
            bottomClipped = shortfall > box.Height * 0.10f;

            int w = Math.Min(frameW - x, box.Width + mx * 2);
            return new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h));
        }
    }
}
