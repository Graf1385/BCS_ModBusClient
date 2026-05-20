using System;
using System.Windows.Forms;
using BCS_ModBusClient.Communication;
using BCS_ModBusClient.Controllers;
using BCS_ModBusClient.Views;

namespace BCS_ModBusClient
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Сборка MVC: Model → Controller ← View
            var service    = new ModBusPollingService();
            var view       = new MainForm();
            var controller = new MainController(view, service);

            controller.Initialize();

            // Controller освобождает service при закрытии формы
            view.FormClosed += (s, e) => service.Dispose();

            Application.Run(view);
        }
    }
}
