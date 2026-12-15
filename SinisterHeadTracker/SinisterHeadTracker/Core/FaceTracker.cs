using System;
using System.Drawing;
using System.Windows.Forms;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Dnn;
using Emgu.CV.Structure;
using Emgu.CV.Util;

namespace SinisterHeadTracker.Core
{
    public class FaceTracker
    {
        private Net? _faceNet;
        private LandmarkDetector? _landmarkDetector;
        private readonly HeadPoseEstimator _poseEstimator = new HeadPoseEstimator();

        // Um filtro por eixo. Beta baixo = reage rápido em movimento brusco sem perder a suavização parado.
        private readonly OneEuroFilter _yawFilter = new OneEuroFilter(minCutoff: 0.9, beta: 0.03);
        private readonly OneEuroFilter _pitchFilter = new OneEuroFilter(minCutoff: 0.9, beta: 0.03);
        private readonly OneEuroFilter _rollFilter = new OneEuroFilter(minCutoff: 0.9, beta: 0.03);

        // Estabiliza a CAIXA de detecção em si (posição/tamanho), antes de virar
        // recorte pros landmarks.
        private readonly OneEuroFilter _boxXFilter = new OneEuroFilter(minCutoff: 0.8, beta: 0.015);
        private readonly OneEuroFilter _boxYFilter = new OneEuroFilter(minCutoff: 0.8, beta: 0.015);
        private readonly OneEuroFilter _boxWFilter = new OneEuroFilter(minCutoff: 0.8, beta: 0.015);
        private readonly OneEuroFilter _boxHFilter = new OneEuroFilter(minCutoff: 0.8, beta: 0.015);

        // Mapeamento dos 16 pontos-chave (mesma ordem que HeadPoseEstimator.Pt*)
        // pros ÍNDICES correspondentes nos 106 pontos que o PFLD devolve numa
        // detecção fresca. Verificados empiricamente (visualização numerada
        // sobre foto de teste real).
        private static readonly int[] KeyIndices106 =
        {
            86, // NoseTip
            0,  // Chin
            35, // EyeImgLeft
            93, // EyeImgRight
            52, // MouthImgLeft
            61, // MouthImgRight
            38, // PupilImgLeft
            88, // PupilImgRight
            72, // BrowMid
            74, // NoseBridgeLow
            39, // EyeInnerLeft
            89, // EyeInnerRight
            49, // BrowArchLeft
            104,// BrowArchRight
            71, // MouthTop
            53, // MouthBottom
        };

        // --- Estado do rastreamento por OPTICAL FLOW ---
        // Em vez de rodar o PFLD (rede neural) do zero a cada frame - o que gera
        // um "chute" independente e sem memória a cada vez, mesmo com a cabeça
        // 100% parada - rastreamos os MESMOS pontos de um frame pro outro com
        // Lucas-Kanade (o mesmo princípio de qualquer software de tracking sério).
        // Isso ataca o ruído na ORIGEM (nos pontos), não só filtra o resultado
        // final. A cada N frames (ou se o rastreamento degradar), roda o PFLD de
        // novo pra corrigir qualquer deriva acumulada.
        private const int RedetectInterval = 15;
        private const int MinGoodTrackedPoints = 13; // de 16 (~80%, mesma proporção de antes)
        private PointF[]? _trackedPoints;
        private Image<Gray, byte>? _prevGray;
        private int _framesSinceRedetect = 0;

        // Aproximação prática de "confiança da medição deste frame" - inspirada
        // na incerteza que o NeuralNet Tracker do opentrack extrai de uma rede
        // treinada especificamente pra isso (não temos isso com o PFLD), então
        // aproximamos combinando o erro de rastreamento do optical flow com a
        // fração de inliers do RANSAC (ver HeadPoseEstimator.TryEstimate).
        private float _opticalFlowConfidence = 1f;

        // Quando a redetecção periódica acha uma posição diferente de onde o
        // optical flow estava, em vez de SALTAR direto pro novo valor (o que dá
        // um soluço visível se acontecer no meio de uma virada), aproxima
        // suavemente ao longo de alguns frames.
        private const int BlendDuration = 6;
        private PointF[]? _blendTarget;
        private int _blendFramesRemaining;

        /// <summary>Pra debug visual: o que aconteceu no ÚLTIMO frame processado.</summary>
        public enum TrackingMode { None, OpticalFlow, FreshDetect, Blending }
        public TrackingMode LastMode { get; private set; } = TrackingMode.None;

        private float _calibYaw, _calibPitch, _calibRoll;
        private bool _isCalibrated = false;
        private int _framesSinceFaceLost = 0;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }

        /// <summary>Aviso pra mostrar na UI (ex: câmera enquadrada muito perto). Null = tudo ok.</summary>
        public string? Warning { get; private set; }

        /// <summary>True se o modelo de landmarks carregou. Se false, o tracker ainda funciona
        /// (cai pro modo antigo baseado em caixa), mas sem separar rotação de translação.</summary>
        public bool LandmarksLoaded => _landmarkDetector?.IsLoaded == true;

        public FaceTracker()
        {
            try
            {
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                string prototxt = System.IO.Path.Combine(basePath, "deploy.prototxt");
                string model = System.IO.Path.Combine(basePath, "res10_300x300_ssd_iter_140000.caffemodel");
                string landmarkModel = System.IO.Path.Combine(basePath, "pfld_v3.onnx");

                if (!System.IO.File.Exists(prototxt) || !System.IO.File.Exists(model))
                {
                    MessageBox.Show($"Arquivos não encontrados em:\n{basePath}", "Erro de Arquivo", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _faceNet = null;
                    return;
                }

                _faceNet = DnnInvoke.ReadNetFromCaffe(prototxt, model);

                if (System.IO.File.Exists(landmarkModel))
                {
                    _landmarkDetector = new LandmarkDetector(landmarkModel);
                }
                else
                {
                    MessageBox.Show(
                        $"pfld_v3.onnx não encontrado em:\n{basePath}\n\nO tracker vai funcionar no modo antigo (centro da caixa), sem separar rotação de translação.",
                        "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro inicial: {ex.Message}", "Alerta", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _faceNet = null;
            }
        }

        public Bitmap? ProcessFrame(Bitmap? originalBitmap, float sensitivity, float deadzoneDeg, float smoothingValue, bool invertYaw, bool invertPitch, bool lockPitch, bool lockRoll, bool equalizeLighting)
        {
            if (originalBitmap == null) return null;
            if (_faceNet == null) return originalBitmap;

            int origWidth = originalBitmap.Width;
            int origHeight = originalBitmap.Height;

            try
            {
                Image<Bgr, byte> rawFrame;
                using (originalBitmap)
                {
                    rawFrame = originalBitmap.ToImage<Bgr, byte>();
                }

                using (rawFrame)
                using (Image<Bgr, byte> currentFrame = equalizeLighting ? NormalizeLighting(rawFrame) : rawFrame.Clone())
                {
                    int frameHeight = currentFrame.Height;
                    int frameWidth = currentFrame.Width;

                    Rectangle bestFace = DetectFace(currentFrame, frameWidth, frameHeight);

                    if (!bestFace.IsEmpty)
                    {
                        _framesSinceFaceLost = 0;

                        double tBox = Environment.TickCount64 / 1000.0;
                        int sx = (int)_boxXFilter.Filter(bestFace.X, tBox);
                        int sy = (int)_boxYFilter.Filter(bestFace.Y, tBox);
                        int sw = (int)_boxWFilter.Filter(bestFace.Width, tBox);
                        int sh = (int)_boxHFilter.Filter(bestFace.Height, tBox);
                        sx = Math.Clamp(sx, 0, frameWidth - 1);
                        sy = Math.Clamp(sy, 0, frameHeight - 1);
                        sw = Math.Clamp(sw, 1, frameWidth - sx);
                        sh = Math.Clamp(sh, 1, frameHeight - sy);
                        bestFace = new Rectangle(sx, sy, sw, sh);

                        bool frameTooTight = false;
                        PointF[]? tenPoints = TrackOrDetectPoints(currentFrame, bestFace, out frameTooTight);

                        Warning = frameTooTight
                            ? "Rosto muito perto/colado na borda de baixo da câmera - afaste ou incline a câmera pra sobrar espaço abaixo do queixo (precisão do Pitch/Roll cai até ajustar)"
                            : null;

                        bool poseOk = false;
                        float rawYaw = 0, rawPitch = 0, rawRoll = 0;
                        float ransacConfidence = 1f;

                        if (tenPoints != null)
                        {
                            poseOk = _poseEstimator.TryEstimate(tenPoints, frameWidth, frameHeight, out rawYaw, out rawPitch, out rawRoll, out ransacConfidence);
                        }

                        if (poseOk)
                        {
                            if (!_isCalibrated) Calibrate(rawYaw, rawPitch, rawRoll);

                            float relYaw = ApplyDeadzoneAndGain(rawYaw - _calibYaw, deadzoneDeg, sensitivity);
                            float relPitch = ApplyDeadzoneAndGain(rawPitch - _calibPitch, deadzoneDeg, sensitivity);
                            float relRoll = rawRoll - _calibRoll;

                            if (invertYaw) relYaw = -relYaw;
                            if (invertPitch) relPitch = -relPitch;

                            double t = Environment.TickCount64 / 1000.0;
                            double minCutoff = MapSmoothingToMinCutoff(smoothingValue);

                            // Combina os dois sinais de confiança deste frame (erro do
                            // optical flow + fração de inliers do RANSAC) e usa pra
                            // reduzir o cutoff (suavizar mais) especificamente nos frames
                            // onde a medição parece ruidosa - em vez de suavizar sempre
                            // igual, não importa a qualidade da medição atual. É a mesma
                            // ideia central do filtro do opentrack, só que aproximada com
                            // os sinais que já temos disponíveis, sem a matemática de
                            // covariância/UKF deles.
                            float confidence = Math.Clamp(_opticalFlowConfidence * ransacConfidence, 0.15f, 1f);
                            minCutoff *= confidence;

                            _yawFilter.SetParameters(minCutoff, 0.03);
                            _pitchFilter.SetParameters(minCutoff, 0.03);
                            _rollFilter.SetParameters(minCutoff, 0.03);

                            Yaw = (float)_yawFilter.Filter(relYaw, t);
                            Pitch = lockPitch ? 0 : (float)_pitchFilter.Filter(relPitch, t);
                            Roll = lockRoll ? 0 : (float)_rollFilter.Filter(relRoll, t);

                            DrawDebugOverlay(currentFrame, tenPoints!, bestFace, frameWidth, frameHeight);
                        }
                        else
                        {
                            currentFrame.Draw(bestFace, new Bgr(60, 60, 60), 1);
                        }
                    }
                    else
                    {
                        Warning = null;
                        _framesSinceFaceLost++;
                        if (_framesSinceFaceLost == 1)
                        {
                            _boxXFilter.Reset(); _boxYFilter.Reset();
                            _boxWFilter.Reset(); _boxHFilter.Reset();
                            // Rosto sumiu - descarta o rastreamento óptico, senão ele
                            // "acha" que os pontos antigos ainda são válidos quando o
                            // rosto reaparecer (podem estar bem longe da posição real).
                            _trackedPoints = null;
                            _prevGray?.Dispose();
                            _prevGray = null;
                            _framesSinceRedetect = 0;
                        }
                        if (_framesSinceFaceLost > 45)
                        {
                            double t = Environment.TickCount64 / 1000.0;
                            Yaw = (float)_yawFilter.Filter(0, t);
                            if (!lockPitch) Pitch = (float)_pitchFilter.Filter(0, t);
                        }
                    }

                    return currentFrame.ToBitmap();
                }
            }
            catch (Exception ex)
            {
                Bitmap errorBmp = new Bitmap(Math.Max(1, origWidth), Math.Max(1, origHeight));
                using (Graphics g = Graphics.FromImage(errorBmp))
                {
                    g.Clear(Color.Black);
                    g.DrawString($"CRASH NA IA: {ex.Message}", new Font("Arial", 12, FontStyle.Bold), Brushes.Yellow, new PointF(10, 30));
                }
                return errorBmp;
            }
        }

        private PointF[]? TrackOrDetectPoints(Image<Bgr, byte> currentFrame, Rectangle faceBox, out bool frameTooTight)
        {
            frameTooTight = false;
            bool needFreshDetect = _trackedPoints == null || _prevGray == null || _framesSinceRedetect >= RedetectInterval;

            using (Image<Gray, byte> currGray = currentFrame.Convert<Gray, byte>())
            {
                if (!needFreshDetect)
                {
                    try
                    {
                        CvInvoke.CalcOpticalFlowPyrLK(
                            _prevGray!, currGray, _trackedPoints!,
                            new Size(21, 21), 3, new MCvTermCriteria(20, 0.03),
                            out PointF[] newPts, out byte[] status, out float[] trackError);

                        int goodCount = 0;
                        float errSum = 0f;
                        for (int i = 0; i < status.Length; i++)
                        {
                            if (status[i] != 0) { goodCount++; errSum += trackError[i]; }
                        }

                        if (goodCount >= MinGoodTrackedPoints)
                        {
                            _trackedPoints = newPts;
                            _framesSinceRedetect++;
                            LastMode = TrackingMode.OpticalFlow;

                            // Erro médio de rastreamento baixo = os pontos "grudaram" bem
                            // no frame novo = alta confiança nesta medição. Erro alto =
                            // pontos meio perdidos = baixa confiança. A escala (12f) é uma
                            // estimativa inicial - pode precisar de ajuste fino depois de
                            // testar de verdade, igual outras constantes desta sessão.
                            float meanErr = errSum / goodCount;
                            _opticalFlowConfidence = (float)Math.Exp(-meanErr / 12f);
                        }
                        else
                        {
                            // Rastreamento degradou (oclusão, movimento brusco demais) -
                            // força uma detecção fresca pra corrigir.
                            needFreshDetect = true;
                        }
                    }
                    catch
                    {
                        needFreshDetect = true;
                    }
                }

                if (needFreshDetect && _landmarkDetector != null)
                {
                    PointF[]? landmarks106 = _landmarkDetector.DetectLandmarks(currentFrame, faceBox, out frameTooTight);
                    if (landmarks106 != null && landmarks106.Length >= 106)
                    {
                        var fresh = new PointF[HeadPoseEstimator.PointCount];
                        for (int i = 0; i < HeadPoseEstimator.PointCount; i++)
                        {
                            fresh[i] = landmarks106[KeyIndices106[i]];
                        }

                        if (_trackedPoints != null)
                        {
                            // Já tínhamos rastreamento rodando - em vez de saltar direto
                            // pro resultado da detecção fresca (o que dá um soluço visível
                            // se acontecer no meio de uma virada), programa uma aproximação
                            // suave ao longo dos próximos frames.
                            _blendTarget = fresh;
                            _blendFramesRemaining = BlendDuration;
                        }
                        else
                        {
                            _trackedPoints = fresh;
                        }
                        _framesSinceRedetect = 0;
                        LastMode = TrackingMode.FreshDetect;
                        // Não rodamos optical flow neste frame, então não temos erro de
                        // rastreamento pra medir - deixa o RANSAC carregar o sinal de
                        // confiança sozinho aqui.
                        _opticalFlowConfidence = 1f;
                    }
                    else if (_trackedPoints == null)
                    {
                        // Nem detecção fresca nem rastreamento anterior disponível.
                        return null;
                    }
                    // Se já tínhamos pontos rastreados e só a detecção fresca falhou
                    // (ex: caixa temporariamente inválida), segue com os últimos
                    // pontos rastreados em vez de descartar tudo.
                }

                // Aproxima gradualmente rumo à última detecção fresca, se houver uma
                // pendente - é isso que elimina o "pulo" da correção periódica em vez
                // de só filtrar o sintoma depois.
                if (_blendFramesRemaining > 0 && _blendTarget != null && _trackedPoints != null)
                {
                    float t = 1f / _blendFramesRemaining;
                    for (int i = 0; i < _trackedPoints.Length; i++)
                    {
                        _trackedPoints[i] = new PointF(
                            _trackedPoints[i].X + (_blendTarget[i].X - _trackedPoints[i].X) * t,
                            _trackedPoints[i].Y + (_blendTarget[i].Y - _trackedPoints[i].Y) * t);
                    }
                    _blendFramesRemaining--;
                    if (_blendFramesRemaining <= 0) _blendTarget = null;
                    LastMode = TrackingMode.Blending;
                }

                // Guarda o frame atual em cinza pro optical flow do PRÓXIMO frame.
                // Precisa dispor o antigo primeiro - senão vaza handle nativo do
                // OpenCV a cada frame, mesmo problema que já corrigimos antes com
                // o GDI+ do Bitmap, agora com o Mat do Emgu.CV.
                _prevGray?.Dispose();
                _prevGray = currGray.Clone();
            }

            return _trackedPoints;
        }

        private Rectangle DetectFace(Image<Bgr, byte> currentFrame, int frameWidth, int frameHeight)
        {
            Rectangle bestFace = Rectangle.Empty;

            using (Mat blob = DnnInvoke.BlobFromImage(currentFrame, 1.0, new Size(300, 300), new MCvScalar(104, 177, 123), false, false))
            {
                _faceNet!.SetInput(blob);

                using (Mat detection = _faceNet.Forward())
                {
                    float[,,,] data = (float[,,,])detection.GetData();
                    float maxConfidence = 0;

                    for (int i = 0; i < data.GetLength(2); i++)
                    {
                        float confidence = data[0, 0, i, 2];

                        if (confidence > 0.75f && confidence > maxConfidence)
                        {
                            maxConfidence = confidence;
                            int x1 = Math.Max(0, (int)(data[0, 0, i, 3] * frameWidth));
                            int y1 = Math.Max(0, (int)(data[0, 0, i, 4] * frameHeight));
                            int x2 = Math.Min(frameWidth, (int)(data[0, 0, i, 5] * frameWidth));
                            int y2 = Math.Min(frameHeight, (int)(data[0, 0, i, 6] * frameHeight));

                            if (x2 > x1 && y2 > y1)
                                bestFace = new Rectangle(x1, y1, x2 - x1, y2 - y1);
                        }
                    }
                }
            }

            return bestFace;
        }

        private Image<Bgr, byte> NormalizeLighting(Image<Bgr, byte> src)
        {
            try
            {
                using (Mat lab = new Mat())
                using (VectorOfMat channels = new VectorOfMat())
                using (Mat result = new Mat())
                {
                    CvInvoke.CvtColor(src, lab, ColorConversion.Bgr2Lab);
                    CvInvoke.Split(lab, channels);

                    Mat lChannel = channels[0];
                    CvInvoke.EqualizeHist(lChannel, lChannel);

                    CvInvoke.Merge(channels, lab);
                    CvInvoke.CvtColor(lab, result, ColorConversion.Lab2Bgr);
                    return result.ToImage<Bgr, byte>();
                }
            }
            catch
            {
                return src.Clone();
            }
        }

        private static float ApplyDeadzoneAndGain(float valueDeg, float deadzoneDeg, float sensitivitySlider)
        {
            float absV = Math.Abs(valueDeg);
            float sign = Math.Sign(valueDeg);

            float band = Math.Max(0.5f, deadzoneDeg * 0.5f);
            float lower = Math.Max(0f, deadzoneDeg - band);
            float upper = deadzoneDeg + band;

            float factor;
            if (absV <= lower) factor = 0f;
            else if (absV >= upper) factor = 1f;
            else
            {
                float t = (absV - lower) / (upper - lower);
                factor = t * t * (3f - 2f * t);
            }

            float gain = 0.6f + (sensitivitySlider / 20f) * 1.9f;
            return sign * absV * factor * gain;
        }

        private static double MapSmoothingToMinCutoff(float smoothingSlider)
        {
            float t = Math.Clamp((smoothingSlider - 5f) / 45f, 0f, 1f);
            return 0.3 + t * 2.7;
        }

        private void DrawDebugOverlay(Image<Bgr, byte> frame, PointF[] tenPoints, Rectangle faceBox, int frameWidth, int frameHeight)
        {
            frame.Draw(faceBox, new Bgr(60, 60, 60), 1);

            // Cor dos pontos indica o que aconteceu ESTE frame - útil pra ver se um
            // "soluço" na virada coincide com uma detecção fresca (amarelo):
            // verde = optical flow (normal), amarelo = detecção fresca (correção
            // periódica), laranja = aproximando suavemente pra correção anterior.
            Bgr dotColor = LastMode switch
            {
                TrackingMode.FreshDetect => new Bgr(0, 255, 255),
                TrackingMode.Blending => new Bgr(0, 165, 255),
                _ => new Bgr(0, 255, 0),
            };

            foreach (PointF p in tenPoints)
            {
                frame.Draw(new CircleF(p, 3), dotColor, -1);
            }

            if (_poseEstimator.TryProjectAxes(frameWidth, frameHeight, 80f,
                out PointF origin, out PointF xEnd, out PointF yEnd, out PointF zEnd))
            {
                Point o = Point.Round(origin);
                frame.Draw(new LineSegment2D(o, Point.Round(zEnd)), new Bgr(255, 80, 0), 2);
                frame.Draw(new LineSegment2D(o, Point.Round(yEnd)), new Bgr(0, 220, 0), 2);
                frame.Draw(new LineSegment2D(o, Point.Round(xEnd)), new Bgr(0, 0, 255), 2);
            }
        }

        public void Calibrate(float? yaw = null, float? pitch = null, float? roll = null)
        {
            if (yaw.HasValue) _calibYaw = yaw.Value;
            if (pitch.HasValue) _calibPitch = pitch.Value;
            if (roll.HasValue) _calibRoll = roll.Value;
            _isCalibrated = true;
            Yaw = 0; Pitch = 0; Roll = 0;
            _yawFilter.Reset(); _pitchFilter.Reset(); _rollFilter.Reset();
        }

        public void ResetCalibration()
        {
            _isCalibrated = false;
            _poseEstimator.Reset();
        }
    }
}
