using System;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Motor "NeuralNet" - embute o localizador + rede de pose + filtro de zona
    /// morta adaptativa do opentrack (tracker-neuralnet, licença ISC - ver
    /// THIRD_PARTY_NOTICES.txt), com nossa própria interface/telemetria por cima.
    ///
    /// Tradução simplificada de ftnoir_tracker_neuralnet.cpp: removemos a
    /// pirâmide de imagens multi-resolução (era só uma otimização de performance
    /// pra hardware fraco - processamos sempre na resolução cheia) e a translação
    /// de posição (pescoço/offset), já que aqui a posição da cabeça no cockpit
    /// fica travada por decisão do projeto - só a rotação (olhar pros lados) move
    /// a câmera do jogo.
    /// </summary>
    public sealed class NeuralNetHeadTracker : IDisposable
    {
        private readonly NeuralNetLocalizer? _localizer;
        private readonly NeuralNetPoseEstimator? _poseEstimator;
        private readonly UnscentedDeadzoneFilter _filter = new UnscentedDeadzoneFilter();

        private RectangleF? _lastRoi;
        private RectangleF? _lastLocalizerRoi;

        public double FovDeg = PoseMath.DefaultFovDeg;
        public bool InternalFilterEnabled = true;

        /// <summary>Última caixa usada (pra desenhar no preview) - null se perdeu o rastreamento.</summary>
        public RectangleF? LastBox => _lastRoi;

        public bool IsLoaded => _localizer != null && _poseEstimator != null;

        /// <summary>Mensagem do erro real, se o carregamento falhou (null se carregou ok ou nem tentou).</summary>
        public string? LoadError { get; }

        public NeuralNetHeadTracker(string localizerPath, string poseNetPath)
        {
            try
            {
                _localizer = new NeuralNetLocalizer(localizerPath);
                _poseEstimator = new NeuralNetPoseEstimator(poseNetPath);
            }
            catch (Exception ex)
            {
                _localizer?.Dispose();
                _poseEstimator?.Dispose();
                _localizer = null;
                _poseEstimator = null;
                LoadError = ex.ToString();
            }
        }

        public void Reset()
        {
            _lastRoi = null;
            _lastLocalizerRoi = null;
            _filter.Reset();
        }

        /// <summary>
        /// Roda um frame. <paramref name="bgrFrame"/> é a imagem colorida (BGR) cheia
        /// da câmera - mesmo tipo já usado no resto do app. Devolve false se perdeu
        /// o rastreamento (nenhum rosto encontrado).
        /// </summary>
        public bool Track(Image<Bgr, byte> bgrFrame, out float yawDeg, out float pitchDeg, out float rollDeg)
        {
            yawDeg = pitchDeg = rollDeg = 0f;
            if (_localizer == null || _poseEstimator == null) return false;

            int w = bgrFrame.Width, h = bgrFrame.Height;

            using (Mat gray = new Mat())
            {
                CvInvoke.CvtColor(bgrFrame, gray, ColorConversion.Bgr2Gray);

                bool needLocalizer = _lastLocalizerRoi == null || _lastRoi == null
                    || Iou(_lastLocalizerRoi.Value, _lastRoi.Value) < 0.25f;

                if (needLocalizer)
                {
                    var (score, rect) = _localizer.Run(gray);
                    if (rect.Width < 16 && rect.Height < 16) score = 0f;

                    if (_lastRoi.HasValue && Iou(rect, _lastRoi.Value) >= 0.25f && score > 0.5f)
                    {
                        _lastLocalizerRoi = rect;
                    }
                    else if (score > 0.5f)
                    {
                        _lastLocalizerRoi = rect;
                        _lastRoi = rect;
                    }
                    else if (_lastRoi.HasValue)
                    {
                        // Localizador incerto - confia na rede de pose continuar de onde parou.
                        _lastLocalizerRoi = null;
                    }
                    else
                    {
                        _lastRoi = null;
                        _lastLocalizerRoi = null;
                    }
                }

                if (!_lastRoi.HasValue) return false;

                Face? face = _poseEstimator.Run(gray, _lastRoi.Value);
                if (face == null)
                {
                    _lastRoi = null;
                    return false;
                }

                _lastRoi = new RectangleF((float)face.BoxX, (float)face.BoxY, (float)face.BoxW, (float)face.BoxH);

                double aspect = (double)w / h;
                PoseMath.Intrinsics(aspect, FovDeg, out double focalW, out double focalH);

                (Quat rot, double[] pos) result;
                if (InternalFilterEnabled)
                {
                    result = _filter.Apply(face, (r, cx, cy, sz) =>
                    {
                        PoseMath.FaceToWorld(r, cx, cy, sz, w, h, focalW, focalH, out Quat wr, out double[] wp);
                        return (wr, wp);
                    });
                }
                else
                {
                    PoseMath.FaceToWorld(face.Rotation, face.CenterX, face.CenterY, face.Size, w, h, focalW, focalH, out Quat wr, out double[] wp);
                    result = (wr, wp);
                }

                PoseMath.ToYawPitchRoll(result.rot, out double yaw, out double pitch, out double roll);
                yawDeg = (float)yaw;
                pitchDeg = (float)pitch;
                rollDeg = (float)roll;
                return true;
            }
        }

        private static float Iou(RectangleF a, RectangleF b)
        {
            float ix = Math.Max(a.X, b.X);
            float iy = Math.Max(a.Y, b.Y);
            float iw = Math.Min(a.Right, b.Right) - ix;
            float ih = Math.Min(a.Bottom, b.Bottom) - iy;
            if (iw <= 0 || ih <= 0) return 0f;
            float inter = iw * ih;
            float union = a.Width * a.Height + b.Width * b.Height - inter;
            return union > 0 ? inter / union : 0f;
        }

        public void Dispose()
        {
            _localizer?.Dispose();
            _poseEstimator?.Dispose();
        }
    }
}
