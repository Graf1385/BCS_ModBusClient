using System;
using BCS_ModBusClient.Communication;
using BCS_ModBusClient.Models;

namespace BCS_ModBusClient.Views
{
    /// <summary>
    /// Контракт главного окна. Controller знает только этот интерфейс — не конкретный Form.
    /// Все setter-свойства и AppendPoint безопасны для вызова из фонового потока.
    /// </summary>
    public interface IMainView
    {
        // ── События: действия пользователя → Controller ──────────────────────
        event EventHandler ConnectClicked;
        event EventHandler AddDeviceClicked;
        event EventHandler EditDeviceClicked;
        event EventHandler RemoveDeviceClicked;

        // ── Свойства ─────────────────────────────────────────────────────────
        string StatusText      { set; }
        string PollStatsText   { set; }
        string ConnectButtonText { set; }

        /// <summary>Интервал опроса, отображаемый в тулбаре.</summary>
        int PollIntervalMs { get; set; }

        /// <summary>Индекс активной вкладки (выбранное устройство).</summary>
        int SelectedTabIndex { get; }

        // ── Операции с вкладками / графиками ─────────────────────────────────
        void AddDeviceTab(DeviceConfig device);
        void RemoveDeviceTab(int index);
        void RenameDeviceTab(int index, string name);

        /// <summary>
        /// Добавляет точку на график устройства. Потокобезопасен.
        /// </summary>
        void AppendPoint(byte slaveId, DateTime timestamp, int seriesIndex, double value);

        // ── Диалоги (View владеет презентацией) ──────────────────────────────
        bool ShowConnectionDialog(
            SerialPortConfig current, int currentPollMs,
            out SerialPortConfig config, out int newPollMs);

        DeviceConfig ShowAddDeviceDialog();
        DeviceConfig ShowEditDeviceDialog(DeviceConfig existing);
        bool Confirm(string message);
        void ShowError(string title, string message);
    }
}
