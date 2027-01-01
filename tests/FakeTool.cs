using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// Compiled under two names in a test-only folder. Never launches a real tool.
class FakeTool
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 0) return 1;
        switch (args[0]) {
            case "version": Console.WriteLine("Version 37.0.1-test"); return 0;
            case "--version": Console.WriteLine("scrcpy 5.0.1"); return 0;
            case "devices":
                Console.WriteLine("List of devices attached\nUSB123 device model:USB_Test");
                Console.WriteLine("192.0.2.10:40001 device model:Test_Phone transport_id:3");
                Console.WriteLine("adb-phone._adb-tls-connect._tcp device model:Discovery");
                Console.WriteLine("old offline\nother unauthorized");
                return 0;
            case "pair":
                if (args.Length != 2 || args[1] != "192.0.2.10:40000") return 1;
                string line = Console.ReadLine();
                Console.WriteLine(line == "012345" ? "Successfully paired" : "bad code " + line);
                return 0;
            case "connect":
                Console.WriteLine(args[1].EndsWith(":40001") ? "connected to " + args[1] : "failed to connect");
                return 0;
            case "disconnect": Console.WriteLine("disconnected " + args[1]); return 0;
            case "--serial=lost": return 2;
            case "--serial=error": Console.Error.WriteLine("ERROR: Recorder error"); return 1;
        }
        // Fail if a second scrcpy process tries to capture the same phone audio.
        if (args.Contains("--no-audio")) return Stream(args);
        try {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "audio.lock");
            using (new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                return Stream(args);
        } catch (IOException) {
            Console.Error.WriteLine("ERROR: Audio capture already in use");
            return 1;
        }
    }

    static int Stream(string[] args)
    {
        if (args.Contains("--no-window")) {
            Console.WriteLine("[server] INFO: Device: test");
            System.Threading.Thread.Sleep(12000);
            return 0;
        }
        string record = args.SingleOrDefault(s => s.StartsWith("--record="));
        string path = record == null ? null : record.Substring(9);
        using (var form = new Form { StartPosition = FormStartPosition.Manual, Left = -4000, Text = "Test mirror" }) {
            var timeout = new Timer { Interval = 12000 };
            timeout.Tick += delegate { Environment.Exit(1); };
            timeout.Start();
            form.Shown += delegate {
                Console.Error.WriteLine("INFO: Texture: 1080x1920");
                if (path != null) Console.WriteLine("INFO: Recording started to mkv file: " + path);
            };
            form.FormClosing += delegate {
                if (path == null) return;
                File.WriteAllText(path, "Finalized");
                Console.WriteLine("INFO: Recording complete to mkv file: " + path);
            };
            Application.Run(form);
        }
        return 0;
    }
}
