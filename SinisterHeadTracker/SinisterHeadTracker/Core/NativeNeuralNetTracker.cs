using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Ponte P/Invoke pra SinisterTrackerNative.dll - o motor NeuralNet do
    /// opentrack compilado como DLL nativa (ver pasta SinisterTrackerNative/
    /// no projeto irmão da solução), em vez de reimplementado em C#. Um
    /// processo só, um .exe só - a DLL fica do lado da nossa interface.
    /// </summary>
    public sealed class NativeNeuralNetTracker : IDisposable
    {
        [DllImport("SinisterTrackerNative.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr Sinister_CreateTracker(
            string localizerPath, string posenetPath, float fovDeg,
            byte[] errorBuf, int errorBufSize);

        [DllImport("SinisterTrackerNative.dll")]
        private static extern void Sinister_DestroyTracker(IntPtr handle);

        [DllImport("SinisterTrackerNative.dll")]
        private static extern void Sinister_ResetTracker(IntPtr handle);

        [DllImport("SinisterTrackerNative.dll")]
        private static extern int Sinister_Track(
            IntPtr handle,
            IntPtr bgrData, int width, int height, int stepBytes,
            out float yawDeg, out float pitchDeg, out float rollDeg,
            out float boxX, out float boxY, out float boxW, out float boxH);

        private IntPtr _handle = IntPtr.Zero;

        /// <summary>Mensagem de erro se o carregamento falhou (null se carregou ok).</summary>
        public string? LoadError { get; }

        public bool IsLoaded => _handle != IntPtr.Zero;

        public RectangleF? LastBox { get; private set; }

        public NativeNeuralNetTracker(string localizerPath, string posenetPath, float fovDeg = 56f)
        {
            var errorBuf = new byte[512];
            try
            {
                _handle = Sinister_CreateTracker(localizerPath, posenetPath, fovDeg, errorBuf, errorBuf.Length);
                if (_handle == IntPtr.Zero)
                {
                    int len = Array.IndexOf(errorBuf, (byte)0);
                    LoadError = System.Text.Encoding.UTF8.GetString(errorBuf, 0, len < 0 ? errorBuf.Length : len);
                }
            }
            catch (Exception ex)
            {
                // DllNotFoundException (SinisterTrackerNative.dll não existe/não
                // achou uma dependência dela) cai aqui.
                LoadError = ex.ToString();
                _handle = IntPtr.Zero;
            }
        }

        public void Reset()
        {
            if (_handle != IntPtr.Zero) Sinister_ResetTracker(_handle);
        }

        /// <summary>Roda o rastreamento sobre um frame. False se não achou o rosto.</summary>
        public bool Track(Bitmap bitmap, out float yawDeg, out float pitchDeg, out float rollDeg)
        {
            yawDeg = pitchDeg = rollDeg = 0f;
            LastBox = null;
            if (_handle == IntPtr.Zero) return false;

            // Bitmap.ToMat() garante buffer contíguo e nos dá o Step (stride)
            // real, em vez de presumir que não tem padding de linha.
            using (Mat mat = bitmap.ToMat())
            {
                IntPtr dataPtr = mat.DataPointer;
                int step = mat.Step;

                int found = Sinister_Track(_handle, dataPtr, mat.Width, mat.Height, step,
                    out yawDeg, out pitchDeg, out rollDeg,
                    out float bx, out float by, out float bw, out float bh);

                if (found == 1)
                {
                    LastBox = new RectangleF(bx, by, bw, bh);
                    return true;
                }
                return false;
            }
        }

        public void Dispose()
        {
            if (_handle != IntPtr.Zero)
            {
                Sinister_DestroyTracker(_handle);
                _handle = IntPtr.Zero;
            }
        }
    }
}
