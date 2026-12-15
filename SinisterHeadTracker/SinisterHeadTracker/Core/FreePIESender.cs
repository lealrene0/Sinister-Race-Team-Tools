using System;
using System.Net;
using System.Net.Sockets;

namespace SinisterHeadTracker.Core
{
    public class FreePIESender
    {
        private readonly UdpClient _udpClient;
        private readonly IPEndPoint _endPoint;

        public FreePIESender(string ipAddress = "127.0.0.1", int port = 5555)
        {
            _udpClient = new UdpClient();
            _endPoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
        }

        public void SendHeadData(float yaw, float pitch, float roll)
        {
            try
            {
                byte[] data = new byte[24];
                Buffer.BlockCopy(BitConverter.GetBytes((double)yaw), 0, data, 0, 8);
                Buffer.BlockCopy(BitConverter.GetBytes((double)pitch), 0, data, 8, 8);
                Buffer.BlockCopy(BitConverter.GetBytes((double)roll), 0, data, 16, 8);
                _udpClient.Send(data, data.Length, _endPoint);
            }
            catch
            {
                // Ignora falhas rápidas de rede
            }
        }

        public void Close()
        {
            _udpClient?.Close();
        }
    }
}