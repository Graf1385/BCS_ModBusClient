using System;

namespace BCS_ModBusClient.Models
{
    /// <summary>
    /// Конфигурация одного ModBus RTU устройства (slave).
    /// </summary>
    public class DeviceConfig
    {
        public string Name { get; set; } = "Устройство";

        /// <summary>Адрес slave-устройства на шине RS485 (1–247).</summary>
        public byte SlaveId { get; set; } = 1;

        /// <summary>Начальный адрес регистров для чтения (Holding Registers).</summary>
        public ushort StartAddress { get; set; } = 0;

        /// <summary>Количество регистров для чтения за один запрос.</summary>
        public ushort RegisterCount { get; set; } = 4;

        /// <summary>Имена регистров для подписей на графике и в таблице.</summary>
        public string[] RegisterNames { get; set; } = Array.Empty<string>();

        /// <summary>Масштабирующий коэффициент: отображаемое_значение = сырое_значение * Scale.</summary>
        public double Scale { get; set; } = 1.0;

        public bool IsEnabled { get; set; } = true;
    }
}
