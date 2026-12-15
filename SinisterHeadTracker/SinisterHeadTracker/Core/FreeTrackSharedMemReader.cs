using System;
using System.IO.MemoryMappedFiles;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Lê (não escreve) a memória FreeTrack "FT_SharedMem" que o opentrack
    /// escreve - só pra mostrar a pose na NOSSA interface no modo OpenTrack.
    ///
    /// O opentrack grava em RADIANOS (proto-ft/ftnoir_protocol_ft.cpp), então
    /// convertemos pra graus aqui. Convenção FreeTrack: yaw positivo = olhar
    /// pra esquerda, pitch positivo = pra cima, roll positivo = pra esquerda.
    /// DataID é incrementado a cada quadro - serve pra saber se está "vivo".
    /// </summary>
    public sealed class FreeTrackSharedMemReader : IDisposable
    {
        private const double RadToDeg = 180.0 / Math.PI;

        private MemoryMappedFile? _mmf;
        private MemoryMappedViewAccessor? _accessor;

        public bool TryRead(out uint dataId, out float yawDeg, out float pitchDeg, out float rollDeg)
        {
            dataId = 0;
            yawDeg = pitchDeg = rollDeg = 0f;
            try
            {
                if (_accessor == null)
                {
                    // OpenExisting: nunca criamos a memória daqui - quem cria é o opentrack.
                    _mmf = MemoryMappedFile.OpenExisting("FT_SharedMem");
                    _accessor = _mmf.CreateViewAccessor();
                }

                dataId = _accessor.ReadUInt32(0);
                yawDeg = (float)(_accessor.ReadSingle(12) * RadToDeg);
                pitchDeg = (float)(_accessor.ReadSingle(16) * RadToDeg);
                rollDeg = (float)(_accessor.ReadSingle(20) * RadToDeg);
                return true;
            }
            catch
            {
                Release();
                return false;
            }
        }

        private void Release()
        {
            try { _accessor?.Dispose(); } catch { }
            try { _mmf?.Dispose(); } catch { }
            _accessor = null;
            _mmf = null;
        }

        public void Dispose() => Release();
    }
}
