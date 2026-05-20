using System;
using System.Collections.Generic;
using System.Windows.Forms;
using BCS_ModBusClient.Communication;
using BCS_ModBusClient.Models;
using BCS_ModBusClient.Views;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.WindowsForms;

namespace BCS_ModBusClient.Views
{
    /// <summary>
    /// Главное окно. Реализует IMainView — содержит только UI-код:
    /// рендеринг графиков, создание диалогов, проброс событий в Controller.
    /// Никакой бизнес-логики здесь нет.
    /// </summary>
    public partial class MainForm : Form, IMainView
    {
        // ── IMainView: события ────────────────────────────────────────────────
        public event EventHandler ConnectClicked;
        public event EventHandler DevicesButtonClicked;
        public event EventHandler AddDeviceClicked;
        public event EventHandler EditDeviceClicked;
        public event EventHandler RemoveDeviceClicked;

        // ── IMainView: свойства ───────────────────────────────────────────────

        public string StatusText
        {
            set
            {
                if (InvokeRequired) BeginInvoke(new Action(() => _lblStatus.Text = value));
                else _lblStatus.Text = value;
            }
        }

        public string PollStatsText
        {
            set
            {
                if (InvokeRequired) BeginInvoke(new Action(() => _lblPollStats.Text = value));
                else _lblPollStats.Text = value;
            }
        }

        public string ConnectButtonText
        {
            set
            {
                if (InvokeRequired) BeginInvoke(new Action(() => _btnConnect.Text = value));
                else _btnConnect.Text = value;
            }
        }

        public int PollIntervalMs
        {
            get => int.TryParse(_txtPollInterval.Text, out int v) ? v : 1000;
            set => _txtPollInterval.Text = value.ToString();
        }

        public int SelectedTabIndex => _tabCharts.SelectedIndex;

        // ── Внутреннее состояние View ─────────────────────────────────────────

        private DeviceListForm _deviceListForm;
        private readonly Dictionary<byte, ChartEntry> _charts = new Dictionary<byte, ChartEntry>();
        private readonly System.Windows.Forms.Timer _refreshTimer;
        private const int MaxPoints = 300;

        private static readonly OxyColor[] LineColors =
        {
            OxyColors.SteelBlue, OxyColors.Tomato,   OxyColors.SeaGreen,
            OxyColors.DarkOrange, OxyColors.MediumPurple, OxyColors.Teal,
            OxyColors.Brown,      OxyColors.HotPink
        };

        private class ChartEntry
        {
            public PlotModel       Model  { get; set; }
            public List<LineSeries> Series { get; set; } = new List<LineSeries>();
        }

        // ── Конструктор ───────────────────────────────────────────────────────

        public MainForm()
        {
            InitializeComponent();

            _refreshTimer         = new System.Windows.Forms.Timer { Interval = 500 };
            _refreshTimer.Tick   += (s, e) => RefreshAllCharts();
            _refreshTimer.Start();

            // Синхронизация: вкладка → строка в DeviceListForm
            _tabCharts.SelectedIndexChanged += (s, e) =>
            {
                if (_deviceListForm != null && !_deviceListForm.IsDisposed && _deviceListForm.Visible)
                    _deviceListForm.SelectItem(_tabCharts.SelectedIndex);
            };
        }

        // ── IMainView: операции с вкладками / графиками ───────────────────────

        public void AddDeviceTab(DeviceConfig dev)
        {
            var model = new PlotModel
            {
                Title              = dev.Name,
                Background         = OxyColors.White,
                PlotAreaBackground = OxyColor.FromRgb(248, 248, 248)
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position           = AxisPosition.Bottom,
                StringFormat       = "HH:mm:ss",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(210, 210, 210),
                MinorGridlineStyle = LineStyle.Dot,
                Title              = "Время"
            });
            model.Axes.Add(new LinearAxis
            {
                Position           = AxisPosition.Left,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(210, 210, 210),
                Title              = "Значение"
            });

            var entry = new ChartEntry { Model = model };
            for (int i = 0; i < dev.RegisterCount; i++)
            {
                var label = i < dev.RegisterNames.Length
                    ? dev.RegisterNames[i]
                    : $"Reg {dev.StartAddress + i}";

                var series = new LineSeries
                {
                    Title           = label,
                    Color           = LineColors[i % LineColors.Length],
                    StrokeThickness = 1.5,
                    MarkerType      = MarkerType.None
                };
                model.Series.Add(series);
                entry.Series.Add(series);
            }

            var plotView = new PlotView { Dock = DockStyle.Fill, Model = model };
            var tab      = new TabPage(dev.Name) { Tag = dev.SlaveId };
            tab.Controls.Add(plotView);

            _tabCharts.TabPages.Add(tab);
            _charts[dev.SlaveId] = entry;
        }

        public void RemoveDeviceTab(int index)
        {
            var tab = _tabCharts.TabPages[index];
            if (tab.Tag is byte slaveId)
                _charts.Remove(slaveId);
            _tabCharts.TabPages.RemoveAt(index);
        }

        public void RenameDeviceTab(int index, string name)
        {
            _tabCharts.TabPages[index].Text = name;
        }

        /// <summary>Добавляет точку данных. Потокобезопасен — вызывается из фонового потока.</summary>
        public void AppendPoint(byte slaveId, DateTime timestamp, int seriesIndex, double value)
        {
            if (!_charts.TryGetValue(slaveId, out var entry)) return;
            if (seriesIndex >= entry.Series.Count) return;

            double timeVal = DateTimeAxis.ToDouble(timestamp);
            lock (entry.Model.SyncRoot)
            {
                var points = entry.Series[seriesIndex].Points;
                points.Add(new DataPoint(timeVal, value));
                if (points.Count > MaxPoints)
                    points.RemoveAt(0);
            }
        }

        // ── IMainView: окно списка устройств ─────────────────────────────────

        public void OpenDeviceListWindow(IReadOnlyList<DeviceConfig> devices)
        {
            EnsureDeviceListForm();
            _deviceListForm.Populate(devices);
            if (!_deviceListForm.Visible)
            {
                // Позиционируем рядом с правым краем главного окна
                _deviceListForm.Location = new System.Drawing.Point(
                    Right + 4, Top);
                _deviceListForm.Show(this);
            }
            _deviceListForm.BringToFront();
        }

        public void RefreshDeviceList(IReadOnlyList<DeviceConfig> devices)
        {
            if (_deviceListForm != null && !_deviceListForm.IsDisposed && _deviceListForm.Visible)
                _deviceListForm.Populate(devices);
        }

        private void EnsureDeviceListForm()
        {
            if (_deviceListForm != null && !_deviceListForm.IsDisposed) return;

            _deviceListForm = new DeviceListForm();

            // Синхронизация: строка → вкладка
            _deviceListForm.SelectedIndexChanged += (s, e) =>
            {
                int idx = _deviceListForm.SelectedIndex;
                if (idx >= 0 && idx < _tabCharts.TabPages.Count)
                    _tabCharts.SelectedIndex = idx;
            };

            // Проксируем CRUD-события в Controller
            _deviceListForm.AddClicked    += (s, e) => AddDeviceClicked?.Invoke(this, EventArgs.Empty);
            _deviceListForm.EditClicked   += (s, e) => EditDeviceClicked?.Invoke(this, EventArgs.Empty);
            _deviceListForm.RemoveClicked += (s, e) => RemoveDeviceClicked?.Invoke(this, EventArgs.Empty);
        }

        // ── IMainView: диалоги ────────────────────────────────────────────────

        public bool ShowConnectionDialog(SerialPortConfig current, int currentPollMs,
            out SerialPortConfig config, out int newPollMs)
        {
            using (var dlg = new ConnectionSettingsForm(current, currentPollMs))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    config    = dlg.Config;
                    newPollMs = dlg.PollIntervalMs;
                    return true;
                }
                config    = null;
                newPollMs = currentPollMs;
                return false;
            }
        }

        public DeviceConfig ShowAddDeviceDialog()
        {
            using (var dlg = new DeviceEditForm())
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Result : null;
        }

        public DeviceConfig ShowEditDeviceDialog(DeviceConfig existing)
        {
            using (var dlg = new DeviceEditForm(existing))
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Result : null;
        }

        public bool Confirm(string message) =>
            MessageBox.Show(message, "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        public void ShowError(string title, string message) =>
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

        // ── Проброс событий UI → IMainView ────────────────────────────────────

        private void ToggleConnection()     => ConnectClicked?.Invoke(this, EventArgs.Empty);
        private void AddDevice()            => AddDeviceClicked?.Invoke(this, EventArgs.Empty);
        private void EditSelectedDevice()   => EditDeviceClicked?.Invoke(this, EventArgs.Empty);
        private void RemoveSelectedDevice() => RemoveDeviceClicked?.Invoke(this, EventArgs.Empty);

        private void OnPollIntervalKeyPress(object sender, KeyPressEventArgs e)
        {
            // Поле PollIntervalMs читается Controller'ом при следующем подключении
        }

        private void ShowAbout() =>
            MessageBox.Show(
                "BCS ModBus Client v1.0\n\n" +
                "Сбор данных с устройств ModBus RTU (RS485)\n" +
                "и отображение в реальном времени.\n\n" +
                "Стек: .NET Framework 4.8 · NModbus · OxyPlot",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);

        // ── Внутренний таймер обновления графиков ─────────────────────────────

        private void RefreshAllCharts()
        {
            foreach (var entry in _charts.Values)
                lock (entry.Model.SyncRoot)
                    entry.Model.InvalidatePlot(false);
        }

        // ── Жизненный цикл формы ──────────────────────────────────────────────

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _refreshTimer.Dispose();
            base.OnFormClosing(e);
        }
    }
}
