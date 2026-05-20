using System.Windows.Forms;

namespace BCS_ModBusClient.Views
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private MenuStrip _menuStrip;
        private ToolStrip _toolStrip;
        private ToolStripButton _btnConnect;
        private ToolStripSeparator _toolSep1;
        private ToolStripLabel _lblInterval;
        private ToolStripTextBox _txtPollInterval;
        private TabControl _tabCharts;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _lblStatus;
        private ToolStripStatusLabel _lblPollStats;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            _menuStrip   = new MenuStrip();
            _toolStrip   = new ToolStrip();
            _tabCharts   = new TabControl();
            _statusStrip = new StatusStrip();

            _btnConnect      = new ToolStripButton();
            _toolSep1        = new ToolStripSeparator();
            _lblInterval     = new ToolStripLabel();
            _txtPollInterval = new ToolStripTextBox();

            _lblStatus    = new ToolStripStatusLabel();
            _lblPollStats = new ToolStripStatusLabel();

            // ── Menu ──────────────────────────────────────────────────────────
            var menuFile       = new ToolStripMenuItem("Файл");
            var menuDevices    = new ToolStripMenuItem("Устройства");
            var menuHelp       = new ToolStripMenuItem("Справка");
            var miExit         = new ToolStripMenuItem("Выход");
            var miAddDevice    = new ToolStripMenuItem("Добавить устройство...");
            var miEditDevice   = new ToolStripMenuItem("Редактировать текущее...");
            var miRemoveDevice = new ToolStripMenuItem("Удалить текущее");
            var miAbout        = new ToolStripMenuItem("О программе");

            miExit.Click         += (s, e) => Close();
            miAddDevice.Click    += (s, e) => AddDevice();
            miEditDevice.Click   += (s, e) => EditSelectedDevice();
            miRemoveDevice.Click += (s, e) => RemoveSelectedDevice();
            miAbout.Click        += (s, e) => ShowAbout();

            menuFile.DropDownItems.Add(miExit);
            menuDevices.DropDownItems.AddRange(new ToolStripItem[] { miAddDevice, miEditDevice, miRemoveDevice });
            menuHelp.DropDownItems.Add(miAbout);
            _menuStrip.Items.AddRange(new ToolStripItem[] { menuFile, menuDevices, menuHelp });

            // ── ToolStrip ─────────────────────────────────────────────────────
            _btnConnect.Text   = "Подключить";
            _btnConnect.Click += (s, e) => ToggleConnection();

            _lblInterval.Text      = "  Опрос (мс):";
            _txtPollInterval.Text  = "1000";
            _txtPollInterval.Width = 55;
            _txtPollInterval.KeyPress += OnPollIntervalKeyPress;

            _toolStrip.Items.AddRange(new ToolStripItem[]
            {
                _btnConnect, _toolSep1, _lblInterval, _txtPollInterval
            });

            // ── TabControl — на всё окно ──────────────────────────────────────
            _tabCharts.Dock = DockStyle.Fill;

            // ── StatusStrip ───────────────────────────────────────────────────
            _lblStatus.Text      = "Ожидание подключения...";
            _lblStatus.Spring    = true;
            _lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            _lblPollStats.Text   = "";
            _statusStrip.Items.AddRange(new ToolStripItem[] { _lblStatus, _lblPollStats });

            // ── Form ──────────────────────────────────────────────────────────
            Text          = "BCS ModBus Client";
            Size          = new System.Drawing.Size(1280, 760);
            MinimumSize   = new System.Drawing.Size(800, 500);
            MainMenuStrip = _menuStrip;

            // Fill-контрол добавляется первым — до Top/Bottom полос
            Controls.Add(_tabCharts);
            Controls.Add(_toolStrip);
            Controls.Add(_menuStrip);
            Controls.Add(_statusStrip);
        }
    }
}
