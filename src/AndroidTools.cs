using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Flux
{
    public class Device
    {
        public string Serial, Model, State;
        public bool Wireless { get { return Serial.Contains(":") || Serial.Contains("._adb-tls-connect._tcp"); } }
        public override string ToString() { return Model + "  ·  " + (Wireless ? "Wi-Fi" : "USB") + "  ·  " + Serial; }

        public static IEnumerable<Device> Parse(string output)
        {
            foreach (string line in output.Split('\n')) {
                var m = Regex.Match(line, @"^([a-zA-Z0-9_.:-]+)\s+(device|offline|unauthorized)\b");
                if (!m.Success) continue;
                var model = Regex.Match(line, @"\bmodel:(\S+)");
                yield return new Device { Serial = m.Groups[1].Value, State = m.Groups[2].Value,
                    Model = model.Success ? model.Groups[1].Value.Replace('_',' ') : "Android" };
            }
        }
    }

    public class AndroidTools
    {
        public string Adb, Scrcpy, AdbStatus, ScrcpyStatus;
        public bool CanConnect, CanShare;

        static string Find(string name, string chosen)
        {
            var home = Path.GetDirectoryName(typeof(AndroidTools).Assembly.Location);
            var paths = new List<string>();
            if (!String.IsNullOrEmpty(chosen)) paths.Add(chosen);
            else {
                foreach (var root in new [] { home, Path.Combine(home, ".."),
                        Path.Combine(home, "..", "..", "audio-streaming-") }) {
                    var dir = Path.GetFullPath(Path.Combine(root, ".tools"));
                    paths.Add(dir);
                    if (Directory.Exists(dir)) paths.AddRange(Directory.GetDirectories(dir, "scrcpy-win*").OrderByDescending(s => s));
                }
                paths.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'));
            }
            foreach (var dir in paths) {
                try {
                    var path = dir.Trim().Trim('"');
                    if (!Path.IsPathRooted(path)) continue;
                    var file = Path.Combine(path, name);
                    if (File.Exists(file)) return Path.GetFullPath(file);
                } catch (ArgumentException) { }
            }
            return null;
        }

        public async Task Check(string folder, CancellationToken token)
        {
            CanConnect = CanShare = false;
            Adb = Find("adb.exe", folder);
            Scrcpy = Find("scrcpy.exe", folder);
            AdbStatus = ScrcpyStatus = "Missing";
            if (Adb != null) {
                try {
                    var version = Regex.Match(await Run(Adb, "version", token), @"Version (\d+)\.(\d+)\.(\d+)");
                    CanConnect = version.Success && Int32.Parse(version.Groups[1].Value) >= 30;
                    AdbStatus = CanConnect ? version.Value : "Update Platform Tools";
                } catch (Exception) { AdbStatus = "Could not start ADB"; }
            }
            if (Scrcpy != null) {
                try {
                    var version = Regex.Match(await Run(Scrcpy, "--version", token), @"scrcpy (\d+)\.[0-9.]+");
                    if (!version.Success || Int32.Parse(version.Groups[1].Value) < 5)
                        ScrcpyStatus = "Install scrcpy 5 or newer";
                    else if (!File.Exists(Path.Combine(Path.GetDirectoryName(Scrcpy), "scrcpy-server")))
                        ScrcpyStatus = "Missing scrcpy-server";
                    else {
                        CanShare = CanConnect;
                        ScrcpyStatus = version.Value;
                    }
                } catch (Exception) { ScrcpyStatus = "Check scrcpy and its DLLs"; }
            }
        }

        public static string Endpoint(string ip, string port)
        {
            var octets = ip.Trim().Split('.');
            if (octets.Length != 4 || octets.Any(o => !Regex.IsMatch(o, @"\A(0|[1-9][0-9]{0,2})\z") || int.Parse(o) > 255)
                || octets[0] == "0" || octets[0] == "127" || int.Parse(octets[0]) >= 224)
                throw new ArgumentException("Enter the phone’s four-part IPv4 address from Wireless debugging.");
            if (!Regex.IsMatch(port.Trim(), @"\A[0-9]{1,5}\z") || int.Parse(port) < 1 || int.Parse(port) > 65535)
                throw new ArgumentException("Enter a port between 1 and 65535.");
            return ip.Trim() + ":" + int.Parse(port);
        }

        public static ProcessStartInfo StartInfo(string file, string args)
        {
            return new ProcessStartInfo(file, args) {
                WorkingDirectory = Path.GetDirectoryName(file), UseShellExecute = false,
                CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                RedirectStandardInput = true
            };
        }

        static void CancelCommand(Process p)
        {
            try { if (!p.HasExited) p.Kill(); }
            catch (InvalidOperationException) { } // Already exited
            catch (System.ComponentModel.Win32Exception) { } // Lost the race with exit
        }

        static async Task<string> Run(string file, string args, CancellationToken token, string secret = null)
        {
            token.ThrowIfCancellationRequested();
            using (var p = Process.Start(StartInfo(file, args)))
            using (token.Register(() => CancelCommand(p))) {
                try {
                    var output = p.StandardOutput.ReadToEndAsync();
                    var error = p.StandardError.ReadToEndAsync();
                    if (secret != null) p.StandardInput.WriteLine(secret);
                    p.StandardInput.Close();
                    var clock = Stopwatch.StartNew();
                    while (!p.HasExited || !output.IsCompleted || !error.IsCompleted) {
                        if (clock.ElapsedMilliseconds > 15000)
                            throw new TimeoutException("Timed out. Check Wi-Fi, the current port and whether a firewall blocks ADB.");
                        await Task.Delay(60, token);
                    }
                    // Only the success flag may leave a pairing command.
                    string result = (await output) + "\n" + (await error);
                    if (secret != null) return p.ExitCode == 0 && result.Contains("Successfully paired") ? "OK" : "";
                    if (p.ExitCode != 0) throw new IOException("ADB command failed. Check Wireless debugging and refresh devices.");
                    return result;
                } finally {
                    CancelCommand(p);
                }
            }
        }

        public async Task<List<Device>> List(CancellationToken token)
        {
            return Device.Parse(await Run(Adb, "devices -l", token)).OrderByDescending(d => d.Wireless).ToList();
        }

        public async Task Pair(string ip, string port, string code, CancellationToken token)
        {
            string endpoint = Endpoint(ip, port);
            if (!Regex.IsMatch(code, @"\A[0-9]{6}\z")) throw new ArgumentException("Enter the six-digit pairing code.");
            if (await Run(Adb, "pair " + endpoint, token, code) != "OK")
                throw new IOException("Pairing failed. The code may have expired. Open a fresh pairing dialog, check its port and keep it open on the same Wi-Fi.");
        }

        public async Task<string> Connect(string ip, string port, CancellationToken token)
        {
            string endpoint = Endpoint(ip, port);
            string result = await Run(Adb, "connect " + endpoint, token);
            if (result.Contains("authenticate")) throw new IOException("Authentication failed. Pair this PC again with a new code.");
            if (!result.Contains("connected to " + endpoint))
                throw new IOException("Phone unreachable. Use the connection port, check Wi-Fi and allow ADB through your private network firewall.");
            for (int i = 0; i < 5; i++) {
                if ((await List(token)).Any(d => d.Serial == endpoint && d.State == "device")) return endpoint;
                await Task.Delay(350, token);
            }
            throw new IOException("The phone is offline or unauthorized. Unlock it, check Wireless debugging and pair again if needed.");
        }

        public async Task Disconnect(Device device, CancellationToken token)
        {
            if (!device.Wireless) throw new InvalidOperationException("Unplug the USB cable to disconnect this device.");
            string result = await Run(Adb, "disconnect " + device.Serial, token);
            if (!result.Contains("disconnected")) throw new IOException("Could not disconnect. Turn off Wireless debugging on the phone.");
        }
    }
}
