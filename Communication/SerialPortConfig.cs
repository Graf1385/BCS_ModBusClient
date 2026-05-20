using System.IO.Ports;

namespace BCS_ModBusClient.Communication
{
    public class SerialPortConfig
    {
        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 9600;
        public Parity Parity { get; set; } = Parity.None;
        public int DataBits { get; set; } = 8;
        public StopBits StopBits { get; set; } = StopBits.One;

        /// <summary>Таймаут ответа от slave-устройства в мс.</summary>
        public int ReadTimeout { get; set; } = 1000;
        public int WriteTimeout { get; set; } = 1000;

        public override string ToString() =>
            $"{PortName} {BaudRate} {DataBits}{Parity.ToString()[0]}{(StopBits == StopBits.One ? 1 : 2)}";
    }
}
