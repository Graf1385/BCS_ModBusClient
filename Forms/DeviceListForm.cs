using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BCS_ModBusClient.Models;

namespace BCS_ModBusClient.Views
{
    /// <summary>
    /// Немодальное окно со списком устройств и кнопками CRUD.
    /// При закрытии пользователем — скрывается, не уничтожается.
    /// </summary>
    public class DeviceListForm : Form
    {
        // ── События → MainForm проксирует их в Controller ─────────────────────
        public event EventHandler AddClicked;
        public event EventHandler EditClicked;
        public event EventHandler RemoveClicked;

        /// <summary>Выбор строки изменился (для синхронизации с TabControl).</summary>
        public event EventHandler SelectedIndexChanged;

        /// <summary>Индекс выбранного устройства (-1 если ничего не выбрано).</summary>
        public int SelectedIndex =>
            _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Index : -1;

        private ListView _list;
        private ToolStripButton _btnEdit;
        private ToolStripButton _btnRemove;

        public DeviceListForm()
        {
            Text            = "Устройства";
            Size            = new Size(460, 300);
            MinimumSize     = new Size(320, 200);
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar   = false;
            StartPosition   = FormStartPosition.Manual;

            BuildControls();
        }

        // ── Построение UI ─────────────────────────────────────────────────────

        private void BuildControls()
        {
            var toolStrip  = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
            var btnAdd     = new ToolStripButton("Добавить") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            _btnEdit       = new ToolStripButton("Изменить") { DisplayStyle = ToolStripItemDisplayStyle.Text, Enabled = false };
            _btnRemove     = new ToolStripButton("Удалить")  { DisplayStyle = ToolStripItemDisplayStyle.Text, Enabled = false };

            btnAdd.Click     += (s, e) => AddClicked?.Invoke(this, EventArgs.Empty);
            _btnEdit.Click   += (s, e) => EditClicked?.Invoke(this, EventArgs.Empty);
            _btnRemove.Click += (s, e) => RemoveClicked?.Invoke(this, EventArgs.Empty);

            toolStrip.Items.AddRange(new ToolStripItem[]
            {
                btnAdd, new ToolStripSeparator(), _btnEdit, _btnRemove
            });

            _list = new ListView
            {
                Dock          = DockStyle.Fill,
                View          = System.Windows.Forms.View.Details,
                FullRowSelect = true,
                MultiSelect   = false,
                GridLines     = true,
                HideSelection = false
            };
            _list.Columns.Add("Устройство",  180);
            _list.Columns.Add("Slave ID",     65);
            _list.Columns.Add("Регистров",    75);
            _list.Columns.Add("Нач. адрес",   75);

            _list.SelectedIndexChanged += OnSelectionChanged;
            _list.DoubleClick          += (s, e) => { if (SelectedIndex >= 0) EditClicked?.Invoke(this, EventArgs.Empty); };

            // Удаление по клавише Delete
            _list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && SelectedIndex >= 0)
                    RemoveClicked?.Invoke(this, EventArgs.Empty);
            };

            Controls.Add(_list);
            Controls.Add(toolStrip);
        }

        // ── Публичное API ─────────────────────────────────────────────────────

        /// <summary>Заполняет список устройств (полная перерисовка).</summary>
        public void Populate(IReadOnlyList<DeviceConfig> devices)
        {
            int prevSel = SelectedIndex;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var d in devices)
            {
                var item = new ListViewItem(d.Name);
                item.SubItems.Add(d.SlaveId.ToString());
                item.SubItems.Add(d.RegisterCount.ToString());
                item.SubItems.Add(d.StartAddress.ToString());
                _list.Items.Add(item);
            }
            _list.EndUpdate();

            // Восстанавливаем выделение
            if (prevSel >= 0 && prevSel < _list.Items.Count)
                _list.Items[prevSel].Selected = true;
        }

        /// <summary>Программно выбирает строку (без рекурсии через SelectedIndexChanged).</summary>
        public void SelectItem(int index)
        {
            if (index < 0 || index >= _list.Items.Count) return;
            _list.SelectedItems.Clear();
            _list.Items[index].Selected = true;
            _list.EnsureVisible(index);
        }

        // ── Внутренние обработчики ────────────────────────────────────────────

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection  = SelectedIndex >= 0;
            _btnEdit.Enabled   = hasSelection;
            _btnRemove.Enabled = hasSelection;
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            else
            {
                base.OnFormClosing(e);
            }
        }
    }
}
