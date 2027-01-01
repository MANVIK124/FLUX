using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Flux
{
    // Each session owns one scrcpy process. Only one process should capture audio.
    public sealed class Session
    {
        readonly Process child;
        readonly Stopwatch uptime = Stopwatch.StartNew();
        readonly Stopwatch recording = new Stopwatch();
        public readonly bool Listening;
        public readonly Sound Audio;
        public readonly string FileName;
        public readonly Task<int> Completion;
        public bool Ready, Complete, WriteFailed, AudioFailed, Stopping;
        public bool Recording { get { return recording.IsRunning; } }
        public string Elapsed { get { return recording.Elapsed.ToString(@"hh\:mm\:ss"); } }
        public bool SlowStart { get { return !Ready && uptime.Elapsed.TotalSeconds > 20; } }

        public static string Arguments(string serial, Preferences p, bool listen, string file, Sound? audio = null)
        {
            if (!Regex.IsMatch(serial, @"\A[a-zA-Z0-9_.:-]+\z")) throw new ArgumentException("Invalid device ID.");
            string args = "--serial=" + serial + " --no-control";
            if (listen) args += " --no-window --no-video";
            else {
                if (!Preferences.Valid(p.Size, p.Fps, p.Mbps)) throw new ArgumentException("Invalid video limits.");
                args += " --video-buffer=0 --render-fit=letterbox --max-size=" + p.Size +
                    " --max-fps=" + p.Fps + " --video-bit-rate=" + p.Mbps + "M";
                args += p.Fullscreen ? " --fullscreen" : "";
                args += " --window-title=\"FLUX  |  Android" + (file != null ? "  |  REC" : "") + "\"";
                if (file != null) {
                    if (file.Contains("\"") || !file.EndsWith(".mkv")) throw new ArgumentException("Invalid recording path.");
                    args += " --record=\"" + file + "\"";
                }
            }
            if (listen || (audio ?? p.Audio) == Sound.Bridge)
                return args + " --require-audio --audio-codec=raw --audio-buffer=200";
            return args + ((audio ?? p.Audio) == Sound.Scrcpy ? " --require-audio --audio-codec=opus" : " --no-audio");
        }

        public static string RecordingPath(string folder)
        {
            try {
                if (!Directory.Exists(folder) || !Path.IsPathRooted(folder)) throw new IOException();
                string file = Path.Combine(folder, "FLUX " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss")
                    + " " + Guid.NewGuid().ToString("N").Substring(0,6) + ".mkv");
                using (new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    4096, FileOptions.DeleteOnClose)) { }
                return file;
            } catch (Exception e) {
                throw new IOException("Cannot write a recording here. Choose an existing writable folder with enough space.", e);
            }
        }

        public Session(AndroidTools tools, string serial, Preferences p, bool listen, string file, Sound? audio = null)
        {
            Listening = listen;
            Audio = listen ? Sound.Bridge : audio ?? p.Audio;
            FileName = file;
            var info = AndroidTools.StartInfo(tools.Scrcpy, Arguments(serial, p, listen, file, Audio));
            info.EnvironmentVariables["ADB"] = tools.Adb;
            info.EnvironmentVariables.Remove("SCRCPY_SERVER_PATH");
            child = Process.Start(info);
            child.StandardInput.Close();
            Completion = Observe();
        }

        async Task Read(StreamReader stream)
        {
            string line;
            while ((line = await stream.ReadLineAsync()) != null) {
                if (line.Contains("Texture:") || (Listening && line.Contains("[server] INFO: Device:"))) Ready = true;
                if (line.Contains("Recording started to")) recording.Start();
                if (line.Contains("Recording complete to")) Complete = true;
                if (line.Contains("Recording failed") || line.Contains("Recorder error") ||
                    line.Contains("Could not record") || line.Contains("Could not open output")) WriteFailed = true;
                if ((line.Contains("ERROR") && line.ToLowerInvariant().Contains("audio")) ||
                    line.Contains("Audio stream recording disabled")) AudioFailed = true;
            }
        }

        async Task<int> Observe()
        {
            var streams = Task.WhenAll(Read(child.StandardOutput), Read(child.StandardError));
            try {
                while (!child.HasExited) {
                    if (!Listening && !Ready && child.MainWindowHandle != IntPtr.Zero) Ready = true;
                    child.Refresh();
                    await Task.Delay(150);
                }
                await streams;
                return child.ExitCode;
            } finally {
                recording.Stop();
                child.Dispose();
            }
        }

        public async Task<bool> Stop()
        {
            Stopping = true;
            // SDL handles WM_CLOSE and flushes the Matroska trailer. A window may
            // not exist yet during startup. Audio-only never owns a recording.
            try {
                if (Listening) ForceStop();
                else {
                    for (int i = 0; i < 40 && !Completion.IsCompleted; i++) {
                        child.Refresh();
                        if (child.HasExited || child.CloseMainWindow()) break;
                        await Task.Delay(125);
                    }
                }
                await Task.WhenAny(Completion, Task.Delay(6000));
            } catch (InvalidOperationException) { }
            return Completion.IsCompleted;
        }

        public void ForceStop()
        {
            if (!Completion.IsCompleted && !child.HasExited) child.Kill();
        }
    }
}
