using System;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;

namespace SinisterHeadTracker.Core
{
    public class CameraManager
    {
        private VideoCapture? _capture;
        public event Action<Bitmap>? OnFrameCaptured;

        public bool IsRunning { get; private set; }

        /// <param name="lockExposure">
        /// Trava a exposição automática da câmera. Isso ataca direto o "respirar"
        /// de brilho que a maioria das webcams faz sozinha (auto-exposure hunting) -
        /// cada vez que o brilho pisca, o detector de rosto e os landmarks tremem
        /// junto, mesmo com a luz ambiente constante.
        /// </param>
        /// <param name="manualExposure">
        /// Valor manual de exposição (escala log2 típica de driver DirectShow no
        /// Windows: algo entre -3 e -10, mais negativo = mais escuro/mais rápido).
        /// O valor certo depende da sua câmera - ajuste no slider até a imagem
        /// ficar nítida sem estourar em ambiente claro.
        /// </param>
        /// <param name="lockFocus">
        /// Trava o autofoco. Webcams com autofoco contínuo (comum em Logitech)
        /// ficam "respirando" nitidez o tempo todo procurando foco - isso também
        /// alimenta tremor na caixa de detecção, igual a exposição automática.
        /// </param>
        /// <param name="manualFocus">
        /// Valor manual de foco (0-255 tipicamente, escala varia por câmera/driver).
        /// Ajuste no slider até a imagem ficar nítida com você na distância normal
        /// de uso, aí deixa fixo.
        /// </param>
        public void Start(int cameraIndex = 0, int width = 640, int height = 480, int fps = 30,
            bool lockExposure = false, double manualExposure = -6,
            bool lockFocus = false, double manualFocus = 30)
        {
            if (IsRunning) return;

            _capture = new VideoCapture(cameraIndex);

            // Configura resolução e FPS solicitados na interface
            _capture.Set(CapProp.FrameWidth, width);
            _capture.Set(CapProp.FrameHeight, height);
            _capture.Set(CapProp.Fps, fps);

            try
            {
                if (lockExposure)
                {
                    // Quirk conhecido do backend DirectShow no OpenCV/Emgu.CV no Windows:
                    // 0.25 = modo manual, 0.75 = automático (não é 0/1 como seria intuitivo).
                    // Se sua câmera/driver não respeitar isso, ela ignora silenciosamente -
                    // comportamento normal do driver, não é bug do app.
                    _capture.Set(CapProp.AutoExposure, 0.25);
                    _capture.Set(CapProp.Exposure, manualExposure);
                }
                else
                {
                    _capture.Set(CapProp.AutoExposure, 0.75);
                }
            }
            catch
            {
                // Câmera não suporta controle manual de exposição via essa API - segue com auto.
            }

            try
            {
                if (lockFocus)
                {
                    _capture.Set(CapProp.Autofocus, 0);
                    _capture.Set(CapProp.Focus, manualFocus);
                }
                else
                {
                    _capture.Set(CapProp.Autofocus, 1);
                }
            }
            catch
            {
                // Câmera/driver não expõe controle de foco via essa API - segue com auto.
            }

            _capture.ImageGrabbed += ProcessFrame;
            _capture.Start();
            IsRunning = true;
        }

        private void ProcessFrame(object? sender, EventArgs e)
        {
            try
            {
                if (_capture != null && _capture.Ptr != IntPtr.Zero)
                {
                    using (Mat mat = new Mat())
                    {
                        _capture.Retrieve(mat);
                        if (!mat.IsEmpty)
                        {
                            Bitmap bitmap = mat.ToBitmap();
                            OnFrameCaptured?.Invoke(bitmap);
                        }
                    }
                }
            }
            catch
            {
                // Um frame ruim pontual não pode matar a captura inteira silenciosamente -
                // melhor perder um frame e continuar do que travar tudo sem aviso nenhum.
            }
        }

        public void Stop()
        {
            if (!IsRunning) return;

            if (_capture != null)
            {
                _capture.ImageGrabbed -= ProcessFrame;
                _capture.Stop();
                _capture.Dispose();
                _capture = null;
            }
            IsRunning = false;
        }
    }
}