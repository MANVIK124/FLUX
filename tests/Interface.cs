using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Flux;

class InterfaceChecks
{
    static MainWindow window;

    static T Get<T>(string id) where T : FrameworkElement
    {
        return (T)window.FindName(id);
    }

    static void Click(string id)
    {
        Click(Get<ButtonBase>(id));
    }

    static void Click(ButtonBase b)
    {
        if (!b.IsEnabled || !b.IsVisible) throw new Exception(b.Name + " unavailable");
        b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    static void Select(string id, int index)
    {
        var button = (RadioButton)Get<UniformGrid>(id).Children[index];
        button.IsChecked = true;
        Click(button);
    }

    static async Task Wait(Func<bool> check, string step)
    {
        for (int i = 0; i < 100; i++) {
            if (check()) { Console.WriteLine("PASS " + step); return; }
            await Task.Delay(100);
        }
        throw new Exception(step + " timed out: " + Get<TextBlock>("Message").Text);
    }

    static async Task Run(Preferences settings)
    {
        await Wait(() => Get<TextBlock>("PrimaryText").Text == "Connect Phone" && Get<Button>("Primary").IsEnabled, "home with multiple devices");
        Click("Settings");
        await Wait(() => Get<Button>("Recheck").IsEnabled && Get<TextBlock>("AdbDetails").Text.Contains("37.0.1"),
            "settings show installed tool versions");
        var advanced = Get<StackPanel>("Advanced");
        var apply = (Button)advanced.Children[advanced.Children.Count - 1];
        Get<TextBox>("RateInput").Text = "241";
        Click(apply);
        await Wait(() => advanced.IsVisible && Get<TextBlock>("Message").Text.Contains("whole numbers") &&
            settings.Fps == 60, "invalid settings leave saved limits unchanged");
        Get<TextBox>("RateInput").Text = "72";
        Click(apply);
        await Wait(() => Get<Button>("Primary").IsEnabled && Get<TextBlock>("Limits").Text.Contains("72 fps") &&
            settings.Preset == -1, "custom video limits");
        Select("Qualities", 2);
        Select("Sounds", 1);
        await Wait(() => settings.Preset == 2 && settings.Audio == Sound.Scrcpy &&
            Get<TextBlock>("Limits").Text.Contains("90 fps"), "gaming and scrcpy audio selection");
        Click("Primary");
        await Wait(() => Get<Button>("PairButton").IsEnabled && Get<ItemsControl>("DeviceList").Items.Count == 3, "setup filters offline devices");
        Get<TextBox>("PairIP").Text = "192.0.2.10";
        Get<TextBox>("PairPort").Text = "40000";
        Get<PasswordBox>("Code").Password = "654321";
        Click("PairButton");
        await Wait(() => Get<Button>("PairButton").IsEnabled && Get<PasswordBox>("Code").Password.Length == 0 &&
            Get<TextBlock>("Message").Text.Contains("Pairing failed") && !Get<TextBlock>("Message").Text.Contains("654321"),
            "wrong code cleared without echoing it");
        Get<PasswordBox>("Code").Password = "012345";
        Click("PairButton");
        await Wait(() => Get<Button>("ConnectButton").IsVisible && Get<Button>("ConnectButton").IsEnabled &&
            Get<PasswordBox>("Code").Password.Length == 0 && Get<TextBox>("ConnectPort").Text.Length == 0, "pair and clear code");
        Get<TextBox>("ConnectPort").Text = "40000";
        Click("ConnectButton");
        await Wait(() => Get<Button>("ConnectButton").IsEnabled && Get<TextBlock>("Message").Text.Contains("unreachable") &&
            settings.Address == "", "wrong port keeps the connection form open");
        Get<TextBox>("ConnectPort").Text = "40001";
        Click("ConnectButton");
        await Wait(() => Get<TextBlock>("PrimaryText").Text == "Start Sharing" && Get<Button>("Primary").IsEnabled &&
            settings.Address == "192.0.2.10:40001", "online after manual connection");
        Get<CheckBox>("Record").IsChecked = true;
        Click("Record");
        string output = settings.Folder;
        settings.Folder = Path.Combine(output, "missing");
        Click("Primary");
        await Wait(() => Get<TextBlock>("Message").Text.Contains("Cannot write") &&
            Get<Grid>("Options").IsEnabled, "invalid recording folder allows retry");
        settings.Folder = output;
        Click("Primary");
        await Wait(() => Get<TextBlock>("RecTime").Text.Contains("REC") && !Get<Grid>("Options").IsEnabled, "recording locks session options");
        Click("Primary");
        await Wait(() => Get<Button>("Reveal").IsVisible && Get<TextBlock>("Message").Text.Contains("Saved"), "clean stop reports saved recording");
        Click("AudioOnly");
        await Wait(() => Get<TextBlock>("StateLabel").Text=="Listening", "standalone listening");
        Click("AudioOnly");
        await Wait(() => Get<TextBlock>("PrimaryText").Text=="Start Sharing", "stop listening");
        Click("Primary");
        await Wait(() => Get<TextBlock>("RecTime").Text.Contains("REC"), "second recording");
        window.Close();
        await Wait(() => !window.IsVisible, "window waits for scrcpy to finish");
    }

    [STAThread]
    static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string clips = Directory.CreateDirectory(Path.Combine(dir, Guid.NewGuid().ToString())).FullName;
        var settings = new Preferences { Tools = dir, Folder = clips };
        window = new MainWindow(settings, delegate {}) {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, ShowInTaskbar = false
        };
        window.Loaded += async delegate {
            try {
                await Run(settings);
                var files = Directory.GetFiles(clips, "*.mkv");
                if (files.Length != 2) throw new Exception("Expected two finalized files");
                foreach (string path in files) {
                    if (File.ReadAllText(path) != "Finalized") throw new Exception("Missing trailer");
                    File.Delete(path);
                }
                Directory.Delete(clips);
                app.Shutdown(0);
            } catch (Exception e) {
                Console.Error.WriteLine(e);
                app.Shutdown(1);
            }
        };
        return app.Run(window);
    }
}
