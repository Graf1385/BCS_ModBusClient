using System;
using System.Collections.Generic;
using BCS_ModBusClient.Communication;
using BCS_ModBusClient.Models;
using BCS_ModBusClient.Views;

namespace BCS_ModBusClient.Controllers
{
    /// <summary>
    /// Посредник между Model (ModBusPollingService + данные) и View (IMainView).
    /// Не содержит никакого UI-кода и не зависит от WinForms.
    /// </summary>
    public class MainController
    {
        private readonly IMainView _view;
        private readonly ModBusPollingService _service;
        private readonly List<DeviceConfig> _devices = new List<DeviceConfig>();

        private int _pollCount;
        private int _errorCount;

        public MainController(IMainView view, ModBusPollingService service)
        {
            _view    = view;
            _service = service;

            // View → Controller
            _view.ConnectClicked        += OnConnectClicked;
            _view.DevicesButtonClicked  += OnDevicesButtonClicked;
            _view.AddDeviceClicked      += OnAddDeviceClicked;
            _view.EditDeviceClicked     += OnEditDeviceClicked;
            _view.RemoveDeviceClicked   += OnRemoveDeviceClicked;

            // Model → Controller → View
            _service.DataReceived  += OnDataReceived;
            _service.StatusChanged += OnStatusChanged;
            _service.ErrorOccurred += OnErrorOccurred;
        }

        /// <summary>Загружает начальный набор устройств и наполняет View.</summary>
        public void Initialize()
        {
            LoadDemoDevices();
        }

        // ── Начальные данные ─────────────────────────────────────────────────

        private void LoadDemoDevices()
        {
            var demo = new[]
            {
                new DeviceConfig
                {
                    Name          = "Датчик темп./влаж.",
                    SlaveId       = 1,
                    StartAddress  = 0,
                    RegisterCount = 2,
                    RegisterNames = new[] { "T, °C", "Влажность, %" },
                    Scale         = 0.1
                },
                new DeviceConfig
                {
                    Name          = "Счётчик электроэнергии",
                    SlaveId       = 2,
                    StartAddress  = 0,
                    RegisterCount = 3,
                    RegisterNames = new[] { "Напряжение, В", "Ток, А", "Мощность, Вт" },
                    Scale         = 1.0
                }
            };

            foreach (var d in demo)
            {
                _devices.Add(d);
                _view.AddDeviceTab(d);
            }
            _service.SetDevices(_devices);
        }

        // ── Обработчики событий View ─────────────────────────────────────────

        private void OnDevicesButtonClicked(object sender, EventArgs e)
        {
            _view.OpenDeviceListWindow(_devices);
        }

        private void OnConnectClicked(object sender, EventArgs e)
        {
            if (_service.IsConnected)
            {
                _service.Disconnect();
                _view.ConnectButtonText = "Подключить";
                return;
            }

            if (!_view.ShowConnectionDialog(
                    _service.CurrentConfig, _view.PollIntervalMs,
                    out var config, out int pollMs))
                return;

            try
            {
                _service.SetPollInterval(pollMs);
                _view.PollIntervalMs    = pollMs;
                _service.Connect(config);
                _view.ConnectButtonText = "Отключить";
            }
            catch (Exception ex)
            {
                _view.ShowError("Ошибка подключения", $"Не удалось открыть порт:\n{ex.Message}");
            }
        }

        private void OnAddDeviceClicked(object sender, EventArgs e)
        {
            var dev = _view.ShowAddDeviceDialog();
            if (dev == null) return;

            _devices.Add(dev);
            _view.AddDeviceTab(dev);
            _service.SetDevices(_devices);
            _view.RefreshDeviceList(_devices);
        }

        private void OnEditDeviceClicked(object sender, EventArgs e)
        {
            int idx = _view.SelectedTabIndex;
            if (idx < 0 || idx >= _devices.Count) return;

            var updated = _view.ShowEditDeviceDialog(_devices[idx]);
            if (updated == null) return;

            _devices[idx] = updated;
            _view.RenameDeviceTab(idx, updated.Name);
            _service.SetDevices(_devices);
            _view.RefreshDeviceList(_devices);
        }

        private void OnRemoveDeviceClicked(object sender, EventArgs e)
        {
            int idx = _view.SelectedTabIndex;
            if (idx < 0 || idx >= _devices.Count) return;

            if (!_view.Confirm($"Удалить устройство «{_devices[idx].Name}»?")) return;

            _devices.RemoveAt(idx);
            _view.RemoveDeviceTab(idx);
            _service.SetDevices(_devices);
            _view.RefreshDeviceList(_devices);
        }

        // ── Обработчики событий Model ────────────────────────────────────────

        private void OnDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (e.Reading.IsError)
            {
                _errorCount++;
                _view.StatusText = $"Ошибка slave {e.Reading.SlaveId}: {e.Reading.ErrorMessage}";
            }
            else
            {
                _pollCount++;
                for (int i = 0; i < e.Reading.Values.Length; i++)
                    _view.AppendPoint(
                        e.Reading.SlaveId,
                        e.Reading.Timestamp,
                        i,
                        e.Reading.Values[i] * e.Device.Scale);

                _view.StatusText = $"OK  slave {e.Reading.SlaveId} @ {e.Reading.Timestamp:HH:mm:ss}";
            }

            _view.PollStatsText = $"Опросов: {_pollCount}  Ошибок: {_errorCount}";
        }

        private void OnStatusChanged(object sender, string msg)
        {
            _view.StatusText = msg;
        }

        private void OnErrorOccurred(object sender, string msg)
        {
            _view.StatusText = "Ошибка: " + msg;
        }
    }
}
