using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Flux
{
    public partial class MainWindow : Window
    {
        readonly Preferences prefs;
        readonly Action savePreferences;
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        AndroidTools tools = new AndroidTools(), candidate;
        Device selected;
        Session mirror, listener;
        bool Running { get { return mirror != null || listener != null; } }
        string lastFile, chosenFolder, progress;
        bool busy, polling, stopping, closing, allowClose;
        int generation, ticks;

        public MainWindow() : this(Preferences.Load(), null) { }

        public MainWindow(Preferences settings, Action save)
        {
            prefs = settings;
            savePreferences = save ?? prefs.Save;
            InitializeComponent();
            Height = Math.Min(Height, SystemParameters.WorkArea.Height);
            StateChanged += delegate {
                bool max = WindowState == WindowState.Maximized;
                Shell.Margin = new Thickness(max ? 8 : 0);
                MaxButton.Content = max ? "\uE923" : "\uE922";
            };
            Full.IsChecked = prefs.Fullscreen;
            string[] address = prefs.Address.Split(':');
            if (address.Length == 2) { ConnectIP.Text = address[0]; ConnectPort.Text = address[1]; }
            ShowOptions();
            Update();
            Loaded += async delegate {
                await Work("Checking Android tools…", async delegate {
                    await tools.Check(prefs.Tools, lifetime.Token);
                    if (tools.CanConnect) await Scan();
                    if (!tools.CanShare) Notify("Open Settings to locate ADB and scrcpy before sharing.", true);
                });
                if (!closing) timer.Start();
            };
            timer.Tick += Tick;
            Closing += OnClosing;
        }

        static Visibility VisibleIf(bool yes) { return yes ? Visibility.Visible : Visibility.Collapsed; }
        void Minimize(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; }
        void Maximize(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        void Quit(object sender, RoutedEventArgs e) { Close(); }
        void Dismiss(object sender, RoutedEventArgs e) { Notice.Visibility = Visibility.Collapsed; }
        void Notify(string message, bool error = false, string file = null)
        {
            Message.Text = message;
            Message.Foreground = error ? Brushes.LightSalmon : Brushes.White;
            Notice.Visibility = Visibility.Visible;
            Reveal.Visibility = VisibleIf(file != null);
            lastFile = file;
        }

        void Save()
        {
            prefs.Fullscreen = Full.IsChecked == true;
            try { savePreferences(); }
            catch (Exception) { Notify("Windows could not save preferences in Local AppData.", true); }
        }

        void ShowOptions()
        {
            for (int i = 0; i < Qualities.Children.Count; i++)
                ((RadioButton)Qualities.Children[i]).IsChecked = prefs.Preset == i;
            ((RadioButton)Sounds.Children[(int)prefs.Audio]).IsChecked = true;
            Limits.Text = (prefs.Preset < 0 ? "Custom   ·   " : "") + prefs.Size + " px long edge   ·   " +
                prefs.Fps + " fps limit   ·   " + prefs.Mbps + " Mbps";
            Location.Text = prefs.Folder;
            Location.ToolTip = prefs.Folder;
            SessionHint.Text = Record.IsChecked == true
                ? "Recording starts with sharing. Stop sharing to finish the MKV file. Restart to change recording."
                : "To change recording or quality during a session, stop sharing and start again.";
        }

        void Update()
        {
            bool running = Running, connected = selected != null;
            bool sharing = mirror != null;
            bool embedded = sharing && mirror.Audio != Sound.Phone;
            Session audio = embedded ? mirror : listener;
            bool listening = audio != null && !audio.AudioFailed;
            bool idle = !busy && !running && !stopping;
            bool main = Home.Visibility == Visibility.Visible;
            Settings.IsEnabled = main && idle;
            Setup.IsEnabled = Advanced.IsEnabled = !busy;
            Options.IsEnabled = !sharing && !stopping;
            Options.Opacity = Options.IsEnabled ? 1 : 0.65;
            ToolStatus.Content = tools.CanShare ? "✓   ADB & scrcpy ready" : "Check Android tools  →";
            ToolStatus.IsEnabled = idle;
            DevicesButton.Visibility = VisibleIf(connected && !running);
            Disconnect.Visibility = VisibleIf(connected && !running && selected.Wireless);
            DevicesButton.IsEnabled = Disconnect.IsEnabled = idle;
            Primary.IsEnabled = !busy && !stopping && !closing;
            PrimaryText.Text = sharing ? (mirror.Stopping ? "Stopping…" : "Stop Sharing") :
                !tools.CanShare ? "Set Up Tools" : connected ? "Start Sharing" : "Connect Phone";
            PrimaryIcon.Text = sharing ? "\uE71A" : connected ? "\uE768" : "\uE701";
            bool starting = (sharing && !mirror.Ready) || (listener != null && !listener.Ready);
            StateLabel.Text = busy ? progress : stopping ? "Stopping" : starting ? "Starting…" :
                sharing ? (listening ? "Sharing + listening" : "Sharing") : listener != null ? "Listening" :
                connected ? (selected.Wireless ? "Wi-Fi connected" : "USB connected") : "Disconnected";
            StateLabel.Foreground = Dot.Fill = connected ? (Brush)FindResource("Mint") : (Brush)FindResource("Muted");
            TitleText.Text = connected ? selected.Model : "Wireless mirroring";
            Subtitle.Text = starting ? "Waiting for Android. Keep your phone unlocked." :
                sharing ? "Mirror open in a separate window. Press F11 there to toggle fullscreen." :
                listener != null ? "Listening on this PC. You can start sharing your screen at any time." :
                connected ? "Ready to share in a separate window. Choose your session settings below." :
                "Connect your Android phone over Wi-Fi to mirror its screen and record gameplay on this PC.";
            if (Graphic.Connected != connected || Graphic.Live != running) {
                Graphic.Connected = connected;
                Graphic.Live = running;
                Graphic.InvalidateVisual();
            }
            AudioOnly.Content = embedded ? "Audio with sharing" : listener != null ? "Stop listening" : "Start listening";
            AudioOnly.IsEnabled = main && !busy && !stopping && !closing && !embedded && connected && tools.CanShare;
            AudioStatus.Text = audio == null ? "Listen on this PC with or without screen sharing" :
                audio.AudioFailed ? "Phone audio failed" :
                (audio.Audio == Sound.Bridge ? "Audio bridge" : "scrcpy audio") +
                    (audio.Ready ? " active   ·   Windows output" : " starting…");
            AudioHint.Text = AudioHintFor(sharing ? mirror.Audio : prefs.Audio);
            RecTime.Text = sharing && mirror.FileName != null ? (mirror.WriteFailed ? "Recording failed" :
                mirror.Recording ? "●  REC   " + mirror.Elapsed : "Preparing recording…") : "";
        }

        string AudioHintFor(Sound sound)
        {
            if (listener != null) {
                if (Record.IsChecked != true) return "Listening separately. You can stop sharing and keep listening.";
                return sound == Sound.Phone ? "Listening on this PC. The recording will be silent." :
                    "Sharing will take over playback and record sound. Stopping sharing will also stop playback.";
            }
            if (sound == Sound.Phone) return "Use Start listening for PC audio. Recordings are silent.";
            return sound == Sound.Bridge ? "Moves audio to PC. Raw MKV audio, 200 ms buffer." :
                "Moves audio to PC. Records Opus audio in MKV.";
        }

        async Task Work(string status, Func<Task> task)
        {
            if (busy || closing) return;
            generation++;
            busy = true;
            progress = status;
            Update();
            Notify(status);
            try {
                await task();
                if (Message.Text == status) Notice.Visibility = Visibility.Collapsed;
            } catch (OperationCanceledException) { }
            catch (Exception e) { Notify(e.Message, true); }
            finally { busy = false; Update(); }
        }

        async void Tick(object sender, EventArgs e)
        {
            if (Running) {
                Update();
                if (!stopping && ((mirror != null && mirror.SlowStart) || (listener != null && listener.SlowStart)))
                    Subtitle.Text = "Still waiting for Android. Unlock the screen or stop and check the Wi-Fi connection.";
                return;
            }
            if (++ticks % 14 != 0 || polling || busy || closing || !tools.CanConnect || Advanced.IsVisible) return;
            polling = true;
            int observed = generation;
            try { await Scan(); }
            catch (Exception) {
                if (observed == generation) {
                    selected = null;
                    DeviceList.ItemsSource = null;
                    Notify("ADB could not check devices. Check Wireless debugging and refresh.", true);
                    Update();
                }
            } finally { polling = false; }
        }

        async Task Scan(string preferred = null)
        {
            int observed = generation;
            var list = await tools.List(lifetime.Token);
            if (observed != generation || closing || Running) return;
            var online = list.Where(d => d.State == "device").ToList();
            var old = selected;
            string target = preferred ?? (old == null ? prefs.Address : old.Serial);
            selected = online.FirstOrDefault(d => d.Serial == target);
            if (old == null && selected == null && online.Count == 1 && preferred == null) selected = online[0];
            if (old != null && selected == null && preferred == null)
                Notify("Device disconnected. Check Wi-Fi and Wireless debugging, then reconnect.", true);
            if (preferred != null && selected == null) throw new IOException("Device disconnected. Check Wireless debugging.");
            var previous = DeviceList.ItemsSource as List<Device>;
            if (previous == null || !online.Select(d => d.ToString()).SequenceEqual(previous.Select(d => d.ToString())))
                DeviceList.ItemsSource = online;
            ListHint.Text = list.Any(d => d.State == "unauthorized") ? "Unlock the phone and authorize this PC, or pair again." :
                list.Any(d => d.State == "offline") ? "A device is offline. Check Wi-Fi and the connection port." :
                online.Count == 0 ? "No devices online yet. Pair or connect manually below." : "Select the device you want to share.";
            Update();
        }

        void Navigate(FrameworkElement page)
        {
            Code.Clear();
            Home.Visibility = VisibleIf(page == Home);
            Setup.Visibility = VisibleIf(page == Setup);
            Advanced.Visibility = VisibleIf(page == Advanced);
            Notice.Visibility = Visibility.Collapsed;
            Scroll.ScrollToTop();
            Update();
        }

        void Back(object sender, RoutedEventArgs e) { Navigate(Home); }
        void Tabs(bool pair)
        {
            PairTab.IsChecked = pair;
            ConnectTab.IsChecked = !pair;
            PairPanel.Visibility = VisibleIf(pair);
            ConnectPanel.Visibility = VisibleIf(!pair);
            Code.Clear();
        }
        void TabClick(object sender, RoutedEventArgs e) { Tabs(sender == PairTab); }
        void OpenDevices(object sender, RoutedEventArgs e)
        {
            Tabs(String.IsNullOrEmpty(ConnectIP.Text) && selected == null);
            Navigate(Setup);
            RefreshClick(sender, e);
        }
        async void RefreshClick(object sender, RoutedEventArgs e)
        {
            await Work("Checking devices…", () => Scan());
        }
        void Pick(object sender, RoutedEventArgs e)
        {
            generation++;
            selected = (Device)((Button)sender).DataContext;
            Navigate(Home);
        }
        async void PairClick(object sender, RoutedEventArgs e)
        {
            string code = Code.Password;
            Code.Clear();
            await Work("Pairing with Android…", async delegate {
                await tools.Pair(PairIP.Text, PairPort.Text, code, lifetime.Token);
                ConnectIP.Text = PairIP.Text.Trim();
                ConnectPort.Clear();
                PairPort.Clear();
                Tabs(false);
                Notify("Paired. Select your phone above if it appears, or enter the connection port from Wireless debugging.");
                await Scan();
            });
            if (ConnectPanel.IsVisible) ConnectPort.Focus();
        }
        async void ConnectClick(object sender, RoutedEventArgs e)
        {
            await Work("Connecting to Android…", async delegate {
                string address = await tools.Connect(ConnectIP.Text, ConnectPort.Text, lifetime.Token);
                await Scan(address);
                prefs.Address = address;
                Navigate(Home);
                Save();
            });
        }
        async void DisconnectClick(object sender, RoutedEventArgs e)
        {
            await Work("Disconnecting…", async delegate {
                await tools.Disconnect(selected, lifetime.Token);
                selected = null;
                await Scan();
                Notify("Disconnected from ADB. If Android reconnects automatically, turn off Wireless debugging.");
            });
        }

        void QualityClick(object sender, RoutedEventArgs e)
        {
            prefs.Select(Qualities.Children.IndexOf((RadioButton)sender));
            ShowOptions();
        }
        void AudioClick(object sender, RoutedEventArgs e)
        {
            prefs.Audio = (Sound)Sounds.Children.IndexOf((RadioButton)sender);
            ShowOptions();
            Update();
        }
        void RecordingClick(object sender, RoutedEventArgs e) { ShowOptions(); Update(); }

        async void OpenSettings(object sender, RoutedEventArgs e)
        {
            SizeInput.Text = prefs.Size.ToString();
            RateInput.Text = prefs.Fps.ToString();
            BitInput.Text = prefs.Mbps.ToString();
            chosenFolder = prefs.Tools;
            Navigate(Advanced);
            await CheckCandidate();
        }
        async Task CheckCandidate()
        {
            await Work("Checking tools…", async delegate {
                candidate = new AndroidTools();
                await candidate.Check(chosenFolder, lifetime.Token);
                SearchLocation.Text = String.IsNullOrEmpty(chosenFolder) ? "Searching local .tools, Audio Forwarder and PATH" : chosenFolder;
                AdbDetails.Text = "ADB   ·   " + candidate.AdbStatus + "   " + candidate.Adb;
                ScrcpyDetails.Text = "scrcpy   ·   " + candidate.ScrcpyStatus + "   " + candidate.Scrcpy;
            });
        }
        async void RecheckClick(object sender, RoutedEventArgs e) { await CheckCandidate(); }
        async void ResetTools(object sender, RoutedEventArgs e)
        {
            chosenFolder = "";
            await CheckCandidate();
        }
        async void Apply(object sender, RoutedEventArgs e)
        {
            int size, fps, bit;
            if (!int.TryParse(SizeInput.Text, out size) || !int.TryParse(RateInput.Text, out fps) ||
                !int.TryParse(BitInput.Text, out bit) || !Preferences.Valid(size, fps, bit)) {
                Notify("Enter whole numbers within the video limits shown.", true);
                return;
            }
            prefs.Size = size;
            prefs.Fps = fps;
            prefs.Mbps = bit;
            tools = candidate;
            prefs.Tools = chosenFolder;
            if (!tools.CanConnect) selected = null;
            ShowOptions();
            Navigate(Home);
            Save();
            if (tools.CanConnect) await Work("Checking devices…", () => Scan());
            if (!tools.CanShare) Notify("Android tools are incomplete. Check Settings for installation steps.", true);
        }

        string Browse(string current, string caption)
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = caption, SelectedPath = current }) {
                return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.SelectedPath : null;
            }
        }
        async void ChooseTools(object sender, RoutedEventArgs e)
        {
            string folder = Browse(chosenFolder, "Select a trusted folder containing adb.exe and scrcpy.exe. FLUX runs both to check versions.");
            if (folder == null) return;
            chosenFolder = folder;
            await CheckCandidate();
        }
        void ChooseFolder(object sender, RoutedEventArgs e)
        {
            string folder = Browse(prefs.Folder, "Save MKV recordings in this folder");
            if (folder == null) return;
            prefs.Folder = folder;
            ShowOptions();
        }
        void Launch(string target, string args = "")
        {
            try { Process.Start(new ProcessStartInfo(target, args) { UseShellExecute = true }); }
            catch (Exception e) { Notify(e.Message, true); }
        }
        void SoundSettings(object sender, RoutedEventArgs e) { Launch("ms-settings:sound"); }
        void Releases(object sender, RoutedEventArgs e) { Launch("https://github.com/Genymobile/scrcpy/releases"); }
        void ShowFile(object sender, RoutedEventArgs e)
        {
            Launch(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                "/select,\"" + lastFile + "\"");
        }

        async void PrimaryClick(object sender, RoutedEventArgs e)
        {
            if (mirror != null) await StopSession(mirror);
            else if (!tools.CanShare) OpenSettings(sender, e);
            else if (selected == null) OpenDevices(sender, e);
            else await StartSession(false);
        }
        async void ToggleListening(object sender, RoutedEventArgs e)
        {
            if (listener != null) await StopSession(listener);
            else await StartSession(true);
        }

        async Task StartSession(bool listen)
        {
            generation++;
            if (!listen || !Reveal.IsVisible) Notice.Visibility = Visibility.Collapsed;
            Save();
            try {
                string path = !listen && Record.IsChecked == true ? Session.RecordingPath(prefs.Folder) : null;
                // A recording with sound needs the mirror to own the audio stream.
                if (path != null && prefs.Audio != Sound.Phone && listener != null) {
                    if (!await StopSession(listener) || selected == null) return;
                    Notice.Visibility = Visibility.Collapsed;
                }
                var sound = listener != null && path == null ? Sound.Phone : prefs.Audio;
                var current = new Session(tools, selected.Serial, prefs, listen, path, sound);
                if (listen) listener = current;
                else mirror = current;
                Update();
                int exit = await current.Completion;
                if (exit == 2 && (listen ? mirror : listener) == null) selected = null;
                bool failed = exit != 0 && !(listen && current.Stopping);
                string result = exit == 2 ? "Device disconnected. Check Wi-Fi and Wireless debugging." :
                    failed ? "Could not stream. Check the device, unlock Android and try Phone only or Fast." :
                    listen ? "Listening stopped." : "Sharing stopped.";
                if (current.AudioFailed) result += " Audio failed. Check Android audio support.";
                if (path != null) {
                    bool exists = File.Exists(path) && new FileInfo(path).Length > 0;
                    bool saved = exists && current.Complete && !current.WriteFailed;
                    Notify(result + (saved ? " Saved " + Path.GetFileName(path) :
                        " Recording may be incomplete. Check the save folder and free space."),
                        !saved || failed || current.AudioFailed, exists ? path : null);
                } else if (!listen || failed || current.AudioFailed || !Reveal.IsVisible)
                    Notify(result, failed || current.AudioFailed);
            } catch (Exception e) { Notify(e.Message, true); }
            finally {
                if (listen) listener = null;
                else mirror = null;
                Update();
            }
        }

        async Task<bool> StopSession(Session current)
        {
            if (stopping) return false;
            stopping = true;
            Update();
            try {
                if (!await current.Stop()) {
                    if (MessageBox.Show(this, "scrcpy is still running. Forcing it to close may damage a recording. Force close?",
                        "FLUX", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                        return false;
                    current.ForceStop();
                    await current.Completion;
                }
                return true;
            } catch (Exception e) { Notify(e.Message, true); return false; }
            finally { stopping = false; Update(); }
        }

        async void OnClosing(object sender, CancelEventArgs e)
        {
            if (allowClose) return;
            e.Cancel = true;
            if (closing || stopping) return;
            closing = true;
            if ((mirror != null && !await StopSession(mirror)) ||
                (listener != null && !await StopSession(listener))) {
                closing = false;
                Update();
                return;
            }
            timer.Stop();
            lifetime.Cancel();
            Save();
            allowClose = true;
            await Dispatcher.InvokeAsync(Close);
        }
    }
}
