using System;
using System.Drawing;
using System.Linq;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Localizador de rosto do NeuralNet Tracker do opentrack (head-localizer.onnx).
    /// Tradução de tracker-neuralnet/model_adapters.cpp (classe Localizer), licença
    /// ISC do projeto opentrack (ver THIRD_PARTY_NOTICES.txt).
    ///
    /// Trabalha só com Mat (não Image&lt;TColor,TDepth&gt;) de propósito - a classe
    /// Image&lt;&gt; foi removida nas versões mais novas do Emgu.CV que usei pra
    /// verificar as outras APIs desta sessão, e o Bytes dela pode vir com
    /// padding de linha (stride) que estragaria os pixels do tensor sem avisar.
    /// Mat.CopyTo é garantidamente compacto quando IsContinuous (que é o caso
    /// logo após um Resize).
    ///
    /// Devolve uma caixa aproximada + confiança - é só pra achar ONDE está o
    /// rosto quando perdemos o rastreamento; a pose de verdade vem do
    /// NeuralNetPoseEstimator depois, rodando só no recorte desta caixa.
    /// </summary>
    public sealed class NeuralNetLocalizer : IDisposable
    {
        private const int InputW = 288;
        private const int InputH = 224;
        private readonly InferenceSession _session;

        public NeuralNetLocalizer(string onnxPath)
        {
            _session = new InferenceSession(onnxPath);
        }

        /// <summary>Roda o localizador sobre um Mat em tons de cinza (CV_8U). Devolve confiança (0-1) e a caixa em pixels do frame ORIGINAL.</summary>
        public (float score, RectangleF box) Run(Mat grayFrame)
        {
            int frameW = grayFrame.Width, frameH = grayFrame.Height;

            using (Mat scaled = new Mat())
            {
                CvInvoke.Resize(grayFrame, scaled, new Size(InputW, InputH), 0, 0, Inter.Area);

                byte[] pixels = new byte[InputW * InputH];
                scaled.CopyTo(pixels);

                var tensor = new DenseTensor<float>(new[] { 1, 1, InputH, InputW });
                var span = tensor.Buffer.Span;
                // Mesma normalização do Localizer::run: /255, depois -0.5.
                for (int i = 0; i < pixels.Length; i++)
                {
                    span[i] = pixels[i] / 255f - 0.5f;
                }

                var inputs = new[] { NamedOnnxValue.CreateFromTensor("x", tensor) };
                using (var results = _session.Run(inputs))
                {
                    float[] r = results.First().AsTensor<float>().ToArray();
                    // r = [logit_score, x0_norm, y0_norm, x1_norm, y1_norm], norm em [-1,1]
                    float score = Sigmoid(r[0]);
                    float x0 = Unnorm(r[1]) * frameW;
                    float y0 = Unnorm(r[2]) * frameH;
                    float x1 = Unnorm(r[3]) * frameW;
                    float y1 = Unnorm(r[4]) * frameH;
                    return (score, new RectangleF(x0, y0, x1 - x0, y1 - y0));
                }
            }
        }

        private static float Unnorm(float v) => 0.5f * (v + 1f);
        private static float Sigmoid(float x) => 1f / (1f + (float)Math.Exp(-x));

        public void Dispose() => _session.Dispose();
    }
}
