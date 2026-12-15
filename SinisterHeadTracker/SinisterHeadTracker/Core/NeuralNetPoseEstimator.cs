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
    /// Rede de pose do NeuralNet Tracker do opentrack (head-pose-0.2-small.onnx, a
    /// variante que vem no pacote portátil oficial - outras versões/variantes
    /// bundladas mudam nomes de saída, ver aviso no construtor abaixo) ou
    /// -big.onnx). Tradução de tracker-neuralnet/model_adapters.cpp (classe
    /// PoseEstimator), licença ISC do projeto opentrack (ver THIRD_PARTY_NOTICES.txt).
    ///
    /// Diferente do PFLD: em vez de pontos soltos, a rede devolve rotação
    /// (quaternion) + posição/tamanho do rosto JÁ prontos, mais uma estimativa de
    /// incerteza pra cada um - é essa incerteza que alimenta o
    /// UnscentedDeadzoneFilter e é o "segredo" da suavidade do opentrack.
    ///
    /// SIMPLIFICAÇÃO DELIBERADA: o código original deles usa uma pirâmide de
    /// imagens multi-resolução só por causa de PERFORMANCE em hardware fraco.
    /// Como isso não é uma preocupação aqui, sempre recortamos e processamos na
    /// resolução cheia do frame - o resultado matemático é o mesmo, só mais
    /// simples de manter.
    /// </summary>
    public sealed class NeuralNetPoseEstimator : IDisposable
    {
        private readonly InferenceSession _session;
        private readonly int _inputW, _inputH;

        public NeuralNetPoseEstimator(string onnxPath)
        {
            _session = new InferenceSession(onnxPath);
            var meta = _session.InputMetadata.First().Value;
            // Formato NCHW: [1, 1, H, W]
            _inputH = meta.Dimensions[2];
            _inputW = meta.Dimensions[3];
        }

        /// <summary>
        /// Roda a rede sobre o recorte ao redor de <paramref name="box"/>. Devolve
        /// null se o recorte cair fora da imagem (rosto perto demais da borda).
        /// </summary>
        public Face? Run(Mat grayFrame, RectangleF box)
        {
            float patchSize = Math.Max(box.Width, box.Height);
            if (patchSize < 4f) return null;

            float patchCx = Clamp(box.X + box.Width * 0.5f, 0, grayFrame.Cols);
            float patchCy = Clamp(box.Y + box.Height * 0.5f, 0, grayFrame.Rows);

            using (Mat cropped = new Mat())
            {
                CvInvoke.GetRectSubPix(grayFrame, new Size((int)patchSize, (int)patchSize),
                    new PointF(patchCx, patchCy), cropped);

                if (cropped.IsEmpty || cropped.Cols != (int)patchSize || cropped.Rows != (int)patchSize)
                    return null;

                using (Mat scaled = new Mat())
                {
                    CvInvoke.Resize(cropped, scaled, new Size(_inputW, _inputH), 0, 0, Inter.Area);

                    byte[] pixels = new byte[_inputW * _inputH];
                    scaled.CopyTo(pixels);

                    var tensor = new DenseTensor<float>(new[] { 1, 1, _inputH, _inputW });
                    NormalizeBrightness(pixels, tensor.Buffer.Span);

                    var inputs = new[] { NamedOnnxValue.CreateFromTensor("x", tensor) };
                    using (var results = _session.Run(inputs))
                    {
                        float[] posSize = GetOutput(results, "pos_size", 3);
                        float[] quat = GetOutput(results, "quat", 4);
                        float[] posSizeScales = GetOutput(results, "pos_size_scales", 3);
                        float[] rotTril9 = GetOutput(results, "rotaxis_scales_tril", 9);
                        float[] boxOut = GetOutput(results, "box", 4);

                        double half = 0.5 * patchSize;
                        var face = new Face
                        {
                            CenterX = patchCx + half * posSize[0],
                            CenterY = patchCy + half * posSize[1],
                            Size = half * posSize[2],
                            // OpenCV Quat é (w,x,y,z); a rede devolve (x,y,z,w).
                            Rotation = new Quat(quat[3], quat[0], quat[1], quat[2]),
                            // Caixa reprojetada (usada pelo NeuralNetHeadTracker pra saber
                            // onde recortar no PRÓXIMO frame) - faltava isso, ficava sempre
                            // zerada e quebrava o rastreamento a partir do 2º frame.
                            BoxX = patchCx + half * boxOut[0],
                            BoxY = patchCy + half * boxOut[1],
                            BoxW = half * (boxOut[2] - boxOut[0]),
                            BoxH = half * (boxOut[3] - boxOut[1]),
                        };

                        face.CenterSizeCovTril[0, 0] = half * posSizeScales[0];
                        face.CenterSizeCovTril[1, 1] = half * posSizeScales[1];
                        face.CenterSizeCovTril[2, 2] = half * posSizeScales[2];

                        // rotaxis_scales_tril vem como matriz 3x3 (row-major) já triangular inferior.
                        face.RotAxisCovTril[0, 0] = rotTril9[0];
                        face.RotAxisCovTril[1, 0] = rotTril9[3]; face.RotAxisCovTril[1, 1] = rotTril9[4];
                        face.RotAxisCovTril[2, 0] = rotTril9[6]; face.RotAxisCovTril[2, 1] = rotTril9[7]; face.RotAxisCovTril[2, 2] = rotTril9[8];

                        return face;
                    }
                }
            }
        }

        /// <summary>
        /// Porta de normalize_brightness do model_adapters.cpp: acha o nível de
        /// cinza no percentil 90 do histograma e escala o brilho pra ele cair perto
        /// de 0.5 (em vez de uma normalização fixa), depois desloca pra [-0.5, 0.5].
        /// É isso que dá robustez a ambiente muito claro/escuro/luz de lado - bem
        /// mais adaptativo que o EqualizeHist que usamos no motor PFLD.
        /// </summary>
        private static void NormalizeBrightness(byte[] pixels, Span<float> outSpan)
        {
            Span<int> hist = stackalloc int[256];
            foreach (byte p in pixels) hist[p]++;

            int quantile = (int)(pixels.Length * 0.9f);
            int accum = 0, brightness = 0;
            for (int i = 0; i < 256; i++)
            {
                accum += hist[i];
                if (accum > quantile) { brightness = i; break; }
            }

            double alpha = brightness < 127 ? (90.0 / 100.0 * 0.5 / Math.Max(5, brightness)) : (1.0 / 255.0);
            const double beta = -0.5;

            for (int i = 0; i < pixels.Length; i++)
            {
                outSpan[i] = (float)(pixels[i] * alpha + beta);
            }
        }

        private static float[] GetOutput(IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results, string name, int expectedCount)
        {
            var match = results.FirstOrDefault(r => r.Name == name);
            if (match == null) throw new InvalidOperationException($"Saída '{name}' não encontrada no modelo de pose.");
            float[] flat = match.AsTensor<float>().ToArray();
            if (flat.Length < expectedCount)
                throw new InvalidOperationException($"Saída '{name}' tem {flat.Length} valores, esperava {expectedCount}.");
            return flat;
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);

        public void Dispose() => _session.Dispose();
    }
}
