using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;
using BCS_ModBusClient.Models;
using NModbus;

namespace BCS_ModBusClient.Communication
{
    public class DataReceivedEventArgs : EventArgs
    {
        public DeviceReading Reading { get; }
        public DeviceConfig Device { get; }

        public DataReceivedEventArgs(DeviceReading reading, DeviceConfig device)
        {
            Reading = reading;
            Device = device;
        }
    }

    /// <summary>
    /// Циклически опрашивает список ModBus RTU slave-устройств в фоновом потоке.
    /// Потокобезопасен: события поднимаются из фонового потока — используйте BeginInvoke в UI.
    /// </summary>
    public class ModBusPollingService : IDisposable
    {
        private SerialPort _serialPort;
        private IModbusMaster _master;
        private Thread _pollThread;
        private volatile bool _running;

        private readonly List<DeviceConfig> _devices = new List<DeviceConfig>();
        private readonly object _devicesLock = new object();

        private int _pollIntervalMs = 1000;

        public event EventHandler<DataReceivedEventArgs> DataReceived;
        public event EventHandler<string> StatusChanged;
        public event EventHandler<string> ErrorOccurred;

        public bool IsConnected => _serialPort != null && _serialPort.IsOpen;
        public SerialPortConfig CurrentConfig { get; private set; }

        // ──────────────────────────────────────────────────────────────────────
        // Конфигурация
        // ──────────────────────────────────────────────────────────────────────

        public void SetDevices(IEnumerable<DeviceConfig> devices)
        {
            lock (_devicesLock)
            {
                _devices.Clear();
                _devices.AddRange(devices);
            }
        }

        public void SetPollInterval(int ms)
        {
            _pollIntervalMs = Math.Max(100, ms);
        }

        // ──────────────────────────────────────────────────────────────────────
        // Подключение / отключение
        // ──────────────────────────────────────────────────────────────────────

        public void Connect(SerialPortConfig config)
        {
            Disconnect();

            _serialPort = new SerialPort(
                config.PortName, config.BaudRate,
                config.Parity, config.DataBits, config.StopBits)
            {
                ReadTimeout = config.ReadTimeout,
                WriteTimeout = config.WriteTimeout
            };
            _serialPort.Open();

            var factory = new ModbusFactory();
            _master = factory.CreateRtuMaster(new SerialPortAdapter(_serialPort));

            CurrentConfig = config;
            _running = true;
            _pollThread = new Thread(PollLoop)
            {
                IsBackground = true,
                Name = "ModBus-Poll"
            };
            _pollThread.Start();

            StatusChanged?.Invoke(this, $"Подключено: {config}");
        }

        public void Disconnect()
        {
            if (!IsConnected) return;

            _running = false;
            _pollThread?.Join(3000);

            _master?.Dispose();
            _master = null;

            _serialPort?.Close();
            _serialPort?.Dispose();
            _serialPort = null;

            StatusChanged?.Invoke(this, "Отключено");
        }

        // ──────────────────────────────────────────────────────────────────────
        // Цикл опроса (фоновый поток)
        // ──────────────────────────────────────────────────────────────────────

        private void PollLoop()
        {
            while (_running)
            {
                List<DeviceConfig> snapshot;
                lock (_devicesLock)
                    snapshot = new List<DeviceConfig>(_devices);

                foreach (var device in snapshot)
                {
                    if (!_running) break;
                    if (!device.IsEnabled) continue;

                    var reading = new DeviceReading
                    {
                        Timestamp = DateTime.Now,
                        SlaveId = device.SlaveId
                    };

                    try
                    {
                        reading.Values = _master.ReadHoldingRegisters(
                            device.SlaveId,
                            device.StartAddress,
                            device.RegisterCount);
                    }
                    catch (Exception ex)
                    {
                        reading.IsError = true;
                        reading.ErrorMessage = ex.Message;
                        ErrorOccurred?.Invoke(this,
                            $"Slave {device.SlaveId} ({device.Name}): {ex.Message}");
                    }

                    DataReceived?.Invoke(this, new DataReceivedEventArgs(reading, device));
                }

                // Ждём до следующего цикла, с возможностью досрочного выхода
                var deadline = DateTime.Now.AddMilliseconds(_pollIntervalMs);
                while (_running && DateTime.Now < deadline)
                    Thread.Sleep(50);
            }
        }

        public void Dispose() => Disconnect();
    }
}
