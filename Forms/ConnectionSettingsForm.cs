using System;
using System.IO.Ports;
using System.Windows.Forms;
using BCS_ModBusClient.Communication;

namespace BCS_ModBusClient.Views
{
    /// <summary>
    /// Диалог выбора COM-порта и параметров RS485.
    /// </summary>
    public class ConnectionSettingsForm : Form
    {
        public SerialPortConfig Config { get; private set; }

        private ComboBox _cmbPort;
        private ComboBox _cmbBaud;
        private ComboBox _cmbParity;
        private ComboBox _cmbStopBits;
        private NumericUpDown _numReadTimeout;
        private NumericUpDown _numPollInterval;
        private Button _btnOk;
        private Button _btnCancel;

        // Возвращает желаемый интервал опроса в мс
        public int PollIntervalMs => (int)_numPollInterval.Value;

        public ConnectionSettingsForm(SerialPortConfig existing = null, int pollIntervalMs = 1000)
        {
            Text = "Настройки подключения";
            Size = new System.Drawing.Size(340, 290);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            BuildControls();

            // Заполняем COM-порты
            _cmbPort.Items.AddRange(SerialPort.GetPortNames());
            if (_cmbPort.Items.Count > 0) _cmbPort.SelectedIndex = 0;

            _cmbBaud.Items.AddRange(new object[] { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 });
            _cmbParity.Items.AddRange(new object[] { "None (нет)", "Even (чётная)", "Odd (нечётная)" });
            _cmbStopBits.Items.AddRange(new object[] { "1", "2" });

            // Defaults
            if (existing != null)
                ApplyConfig(existing, pollIntervalMs);
            else
            {
                _cmbBaud.SelectedItem = 9600;
                _cmbParity.SelectedIndex = 0;
                _cmbStopBits.SelectedIndex = 0;
                _numReadTimeout.Value = 1000;
                _numPollInterval.Value = 1000;
            }
        }

        private void ApplyConfig(SerialPortConfig cfg, int pollMs)
        {
            var idx = _cmbPort.Items.IndexOf(cfg.PortName);
            if (idx >= 0) _cmbPort.SelectedIndex = idx;
            _cmbBaud.SelectedItem = cfg.BaudRate;
            _cmbParity.SelectedIndex = (int)cfg.Parity;
            _cmbStopBits.SelectedIndex = cfg.StopBits == StopBits.Two ? 1 : 0;
            _numReadTimeout.Value = cfg.ReadTimeout;
            _numPollInterval.Value = pollMs;
        }

        private void BuildControls()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(12, 8, 12, 8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            _cmbPort      = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cmbBaud      = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cmbParity    = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cmbStopBits  = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _numReadTimeout  = new NumericUpDown { Minimum = 200, Maximum = 10000, Increment = 100, Dock = DockStyle.Fill };
            _numPollInterval = new NumericUpDown { Minimum = 200, Maximum = 60000, Increment = 100, Dock = DockStyle.Fill };

            int row = 0;
            AddRow(layout, row++, "COM-порт:",        _cmbPort);
            AddRow(layout, row++, "Скорость (baud):", _cmbBaud);
            AddRow(layout, row++, "Чётность:",        _cmbParity);
            AddRow(layout, row++, "Стоп-биты:",       _cmbStopBits);
            AddRow(layout, row++, "Таймаут ответа, мс:", _numReadTimeout);
            AddRow(layout, row++, "Интервал опроса, мс:", _numPollInterval);

            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };
            _btnCancel = new Button { Text = "Отмена",     DialogResult = DialogResult.Cancel, Width = 90 };
            _btnOk     = new Button { Text = "Подключить", DialogResult = DialogResult.OK,     Width = 110 };
            _btnOk.Click += (s, e) => BuildConfig();
            btnPanel.Controls.AddRange(new Control[] { _btnCancel, _btnOk });

            layout.Controls.Add(btnPanel, 0, row);
            layout.SetColumnSpan(btnPanel, 2);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
        }

        private void AddRow(TableLayoutPanel layout, int row, string label, Control ctrl)
        {
            layout.Controls.Add(new Label
            {
                Text = label,
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                Dock = DockStyle.Fill
            }, 0, row);
            layout.Controls.Add(ctrl, 1, row);
        }

        private void BuildConfig()
        {
            var parity = _cmbParity.SelectedIndex switch
            {
                1 => Parity.Even,
                2 => Parity.Odd,
                _ => Parity.None
            };
            int timeout = (int)_numReadTimeout.Value;

            Config = new SerialPortConfig
            {
                PortName     = _cmbPort.SelectedItem?.ToString() ?? "COM1",
                BaudRate     = (int)(_cmbBaud.SelectedItem ?? 9600),
                Parity       = parity,
                StopBits     = _cmbStopBits.SelectedIndex == 1 ? StopBits.Two : StopBits.One,
                ReadTimeout  = timeout,
                WriteTimeout = timeout
            };
        }
    }
}
