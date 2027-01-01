using System.Threading;
using System.Windows;

namespace Flux
{
    public partial class App : Application
    {
        Mutex instance;
        protected override void OnStartup(StartupEventArgs e)
        {
            bool first;
            instance = new Mutex(false, @"Local\FLUX-Android-Mirror", out first);
            if (!first) {
                MessageBox.Show("FLUX is already open. Use the existing window to manage audio and sharing.", "FLUX");
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (instance != null) instance.Dispose();
            base.OnExit(e);
        }
    }
}
