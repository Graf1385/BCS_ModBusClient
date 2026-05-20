using System;
using System.Windows.Forms;
using BCS_ModBusClient.Models;

namespace BCS_ModBusClient.Views
{
    /// <summary>
    /// Диалог добавления / редактирования ModBus устройства.
    /// </summary>
    public class DeviceEditForm : Form
    {
        public DeviceConfig Result { get; private set; }

        private TextBox _txtName;
        private NumericUpDown _numSlaveId;
        private NumericUpDown _numStartAddr;
        private NumericUpDown _numRegCount;
        private TextBox _txtRegNames;
        private NumericUpDown _numScale;
        private CheckBox _chkEnabled;
        private Button _btnOk;
        private Button _btnCancel;

        public DeviceEditForm(DeviceConfig existing = null)
        {
            Text = existing == null ? "Добавить устройство" : "Редактировать устройство";
            Size = new System.Drawing.Size(380, 330);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            BuildControls();

            if (existing != null)
            {
                _txtName.Text     = existing.Name;
                _numSlaveId.Value = existing.SlaveId;
                _numStartAddr.Value = existing.StartAddress;
                _numRegCount.Value  = existing.RegisterCount;
                _txtRegNames.Text   = string.Join(", ", existing.RegisterNames);
                _numScale.Value     = (decimal)existing.Scale;
                _chkEnabled.Checked = existing.IsEnabled;
            }
        }

        private void BuildControls()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(12, 8, 12, 8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            _txtName     = new TextBox { Dock = DockStyle.Fill };
            _numSlaveId  = new NumericUpDown { Minimum = 1, Maximum = 247, Dock = DockStyle.Fill };
            _numStartAddr = new NumericUpDown { Minimum = 0, Maximum = 65535, Dock = DockStyle.Fill };
            _numRegCount  = new NumericUpDown { Minimum = 1, Maximum = 125, Value = 4, Dock = DockStyle.Fill };
            _txtRegNames  = new TextBox { Dock = DockStyle.Fill };
            _numScale     = new NumericUpDown
            {
                Minimum = (decimal)0.001, Maximum = 10000,
                DecimalPlaces = 3, Increment = (decimal)0.1, Value = 1,
                Dock = DockStyle.Fill
            };
            _chkEnabled = new CheckBox { Text = "Включено", Checked = true, Dock = DockStyle.Fill };

            int row = 0;
            AddRow(layout, row++, "Название:",              _txtName);
            AddRow(layout, row++, "Slave ID (1–247):",      _numSlaveId);
            AddRow(layout, row++, "Нач. адрес регистра:",   _numStartAddr);
            AddRow(layout, row++, "Кол-во регистров:",      _numRegCount);
            AddRow(layout, row++, "Имена (через запятую):", _txtRegNames);
            AddRow(layout, row++, "Масштаб (Scale):",       _numScale);
            layout.Controls.Add(_chkEnabled, 0, row);
            layout.SetColumnSpan(_chkEnabled, 2);
            row++;

            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };
            _btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 80 };
            _btnOk     = new Button { Text = "OK",     DialogResult = DialogResult.OK,     Width = 80 };
            _btnOk.Click += (s, e) => SaveResult();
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
                Text      = label,
                Dock      = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            }, 0, row);
            layout.Controls.Add(ctrl, 1, row);
        }

        private void SaveResult()
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text))
            {
                MessageBox.Show("Введите название устройства.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            var names = _txtRegNames.Text.Split(
                new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < names.Length; i++)
                names[i] = names[i].Trim();

            Result = new DeviceConfig
            {
                Name          = _txtName.Text.Trim(),
                SlaveId       = (byte)_numSlaveId.Value,
                StartAddress  = (ushort)_numStartAddr.Value,
                RegisterCount = (ushort)_numRegCount.Value,
                RegisterNames = names,
                Scale         = (double)_numScale.Value,
                IsEnabled     = _chkEnabled.Checked
            };
        }
    }
}
