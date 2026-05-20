using System.IO.Ports;
using NModbus.IO;

namespace BCS_ModBusClient.Communication
{
    /// <summary>
    /// Оборачивает System.IO.Ports.SerialPort в IStreamResource для NModbus 3.x.
    /// </summary>
    public class SerialPortAdapter : IStreamResource
    {
        private readonly SerialPort _port;

        public SerialPortAdapter(SerialPort port) => _port = port;

        public int InfiniteTimeout => SerialPort.InfiniteTimeout;

        public int ReadTimeout
        {
            get => _port.ReadTimeout;
            set => _port.ReadTimeout = value;
        }

        public int WriteTimeout
        {
            get => _port.WriteTimeout;
            set => _port.WriteTimeout = value;
        }

        public void DiscardInBuffer() => _port.DiscardInBuffer();

        public int Read(byte[] buffer, int offset, int count) =>
            _port.Read(buffer, offset, count);

        public void Write(byte[] buffer, int offset, int count) =>
            _port.Write(buffer, offset, count);

        public void Dispose() { /* SerialPort lifecycle managed by ModBusPollingService */ }
    }
}
