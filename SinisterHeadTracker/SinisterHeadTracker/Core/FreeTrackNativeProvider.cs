using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Escreve a pose na memória compartilhada FreeTrack ("FT_SharedMem"), que é
    /// o que a DLL cliente carregada pelo jogo (iRacing) lê.
    ///
    /// Corrigido conferindo o código-fonte do opentrack 2026.1.0
    /// (freetrackclient/fttypes.h e proto-ft/ftnoir_protocol_ft.cpp):
    ///  - ÂNGULOS EM RADIANOS (antes mandávamos graus: 1° virava ~57° no jogo,
    ///    o que transformava qualquer tremidinha em chacoalhão).
    ///  - Tamanho da memória = sizeof(FTHeap) = 116 bytes (antes 100). O jogo e o
    ///    opentrack mapeiam 116; se nós criássemos com 100 primeiro, o
    ///    mapeamento deles podia falhar.
    ///  - Mutex oficial se chama "FT_Mutext" (com o "t" a mais mesmo - é assim
    ///    no código deles e na DLL do jogo).
    ///  - Ordem dos campos Raw*: RawYaw/RawPitch/RawRoll vêm ANTES de RawX/Y/Z.
    ///  - Só abre a memória na primeira escrita (lazy): no modo OpenTrack quem
    ///    escreve é o opentrack, e nós não devemos nem criar o arquivo.
    /// O sentido dos eixos foi mantido igual ao que já usávamos (só mudou a
    /// unidade) - se algum eixo ficar invertido no jogo, use o "Inverter".
    /// </summary>
    public class FreeTrackNativeProvider
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct FreeTrackData
        {
            public uint DataID;
            public int CamWidth;
            public int CamHeight;
            public float Yaw;    // radianos, positivo = olhar pra esquerda
            public float Pitch;  // radianos, positivo = olhar pra cima
            public float Roll;   // radianos, positivo = inclinar pra esquerda
            public float X, Y, Z; // translação - sempre 0 (posição travada)
            public float RawYaw, RawPitch, RawRoll;
            public float RawX, RawY, RawZ;
            public float X1, Y1, X2, Y2, X3, Y3, X4, Y4;
        }

        private const string HeapName = "FT_SharedMem";
        private const string MutexName = "FT_Mutext";
        // sizeof(FTHeap): FTData (100 bytes) + GameID (4) + table (8) + GameID2 (4).
        private const int HeapSize = 116;
        private const float DegToRad = (float)(Math.PI / 180.0);

        private MemoryMappedFile? _memoryMappedFile;
        private MemoryMappedViewAccessor? _accessor;
        private Mutex? _mutex;
        private uint _dataId = 0;
        private bool _isDisposed = false;
        private bool _openFailed = false;

        private bool EnsureOpen()
        {
            if (_accessor != null) return true;
            if (_openFailed || _isDisposed) return false;

            try
            {
                _memoryMappedFile = MemoryMappedFile.CreateOrOpen(HeapName, HeapSize);
                _accessor = _memoryMappedFile.CreateViewAccessor(0, HeapSize);
                _mutex = new Mutex(false, MutexName);
                return true;
            }
            catch (Exception ex)
            {
                _openFailed = true;
                Console.WriteLine("Erro ao abrir memória FreeTrack: " + ex.Message);
                return false;
            }
        }

        /// <summary>Recebe os ângulos em GRAUS (como o resto do app calcula) e grava em radianos.</summary>
        public void SendData(float yawDeg, float pitchDeg, float rollDeg, int camWidth = 640, int camHeight = 480)
        {
            if (!EnsureOpen()) return;

            float yaw = yawDeg * DegToRad;
            float pitch = pitchDeg * DegToRad;
            float roll = rollDeg * DegToRad;

            var data = new FreeTrackData
            {
                DataID = unchecked(++_dataId),
                CamWidth = camWidth,
                CamHeight = camHeight,
                Yaw = yaw,
                Pitch = pitch,
                Roll = roll,
                RawYaw = yaw,
                RawPitch = pitch,
                RawRoll = roll,
            };

            bool locked = false;
            try
            {
                locked = _mutex!.WaitOne(5);
                if (locked)
                    _accessor!.Write(0, ref data);
            }
            catch
            {
                // nunca derrubar o app por causa de um frame
            }
            finally
            {
                if (locked)
                {
                    try { _mutex!.ReleaseMutex(); } catch { }
                }
            }
        }

        public void Close()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            try
            {
                _accessor?.Dispose();
                _memoryMappedFile?.Dispose();
                _mutex?.Dispose();
            }
            catch { }
        }
    }
}
