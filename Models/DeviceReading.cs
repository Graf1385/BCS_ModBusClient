using System;

namespace BCS_ModBusClient.Models
{
    /// <summary>
    /// Одно считывание данных с устройства.
    /// </summary>
    public class DeviceReading
    {
        public DateTime Timestamp { get; set; }
        public byte SlaveId { get; set; }

        /// <summary>Сырые значения регистров (ushort[]).</summary>
        public ushort[] Values { get; set; } = Array.Empty<ushort>();

        public bool IsError { get; set; }
        public string ErrorMessage { get; set; }
    }
}
