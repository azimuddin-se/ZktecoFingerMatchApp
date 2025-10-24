using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZKTecoService.IService;
using Microsoft.Extensions.DependencyInjection;
using ZKTecoService.Service;

namespace ZKTecoApp
{
    internal static class Program
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        [STAThread]
        public static void Main()
        {
            // Setup DI
            var services = new ServiceCollection();

            services.AddTransient<DataAccessManager>();
            services.AddTransient<IZKTecoRepo, ZKTecoRepo>();

            // Register Form1 with DI (so it receives injected services)
            services.AddTransient<frmFingerMatch>();

            ServiceProvider = services.BuildServiceProvider();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var mainForm = ServiceProvider.GetRequiredService<frmFingerMatch>();
            Application.Run(mainForm);
        }
    }
}
