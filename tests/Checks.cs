using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Flux;

class Checks
{
    static int count;
    static void Assert(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
        Console.WriteLine("PASS " + detail);
        count++;
    }

    static async Task Check()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        foreach (string invalid in new[] {"01.0.0.1","256.1.2.3","1.2.3","1.2.3.4 -s", "127.0.0.1"}) {
            try { AndroidTools.Endpoint(invalid,"123"); throw new Exception("Invalid IP accepted"); }
            catch (ArgumentException) { }
        }
        foreach (string port in new[] {"0","65536","1:2","5 -s", ""}) {
            try { AndroidTools.Endpoint("192.0.2.1", port); throw new Exception("Invalid port accepted"); }
            catch (ArgumentException) { }
        }
        Assert(AndroidTools.Endpoint("192.0.2.10", "65535")=="192.0.2.10:65535", "IPv4 and port limits");
        var tools = new AndroidTools();
        var token = CancellationToken.None;
        await tools.Check(Path.Combine(dir, "missing"), token);
        Assert(!tools.CanShare && !tools.CanConnect, "missing tools");
        await tools.Check(dir, token);
        Assert(tools.CanShare && tools.CanConnect, "tool versions in path with spaces");
        using (var cancelled = new CancellationTokenSource()) {
            cancelled.Cancel();
            try { await tools.List(cancelled.Token); throw new Exception("Cancelled command started"); }
            catch (OperationCanceledException) { Assert(true, "cancelled device check"); }
        }
        var devices = await tools.List(token);
        Assert(devices.Count == 5 && devices[0].Wireless && devices[1].Wireless && !devices[2].Wireless &&
            devices[3].State == "offline" && devices[4].State == "unauthorized", "wireless, mDNS, USB and offline states");
        await tools.Pair("192.0.2.10","40000","012345",token);
        try { await tools.Pair("192.0.2.10","40000","12 345",token); throw new Exception("Invalid pairing format accepted"); }
        catch (ArgumentException) { Assert(true, "pairing needs six digits"); }
        try { await tools.Pair("192.0.2.10","40000","654321",token); throw new Exception("Wrong code accepted"); }
        catch (IOException e) { Assert(!e.Message.Contains("654321"),"pairing via stdin and no secret in errors"); }
        try { await tools.Connect("192.0.2.10","40000",token); throw new Exception("Wrong port accepted"); }
        catch (IOException) { Assert(true,"failed connect with exit code zero"); }
        string serial = await tools.Connect("192.0.2.10","40001",token);
        Assert(serial == devices[0].Serial, "manual connect and online verification");
        await tools.Disconnect(devices[0], token);
        try { await tools.Disconnect(devices[2], token); throw new Exception("USB sent to adb disconnect"); }
        catch (InvalidOperationException) { Assert(true, "wireless disconnect excludes USB"); }
        try { Session.RecordingPath(Path.Combine(dir, "missing")); throw new Exception("Invalid path accepted"); }
        catch (IOException) { Assert(true, "invalid recording location"); }

        var prefs = new Preferences { Fullscreen = true };
        Assert(Preferences.Valid(320,1,1) && Preferences.Valid(4096,240,100) &&
            !Preferences.Valid(319,60,4) && !Preferences.Valid(1080,241,4) &&
            !Preferences.Valid(1600,60,101), "advanced video limits");
        try { Session.Arguments("device --record=other.mkv",prefs,false,null); throw new Exception("Bad serial accepted"); }
        catch (ArgumentException) { Assert(true, "extra arguments rejected in device ID"); }
        for (int i = 0; i < 4; i++) {
            prefs.Select(i);
            var a = Session.Arguments(serial, prefs, false, null);
            Assert(prefs.Preset == i && a.Contains("--fullscreen") && a.Contains("--video-buffer=0") &&
                a.Contains("--max-size=" + prefs.Size) && a.Contains("--max-fps=" + prefs.Fps) &&
                a.Contains("--video-bit-rate=" + prefs.Mbps + "M") && a.Contains("--render-fit=letterbox") &&
                a.Contains("--no-audio") && !a.Contains("--record"),"preset " + i + " with phone audio only");
        }
        prefs.Audio = Sound.Scrcpy;
        Assert(Session.Arguments(serial,prefs,false,null).Contains("--require-audio --audio-codec=opus"),"Opus");
        prefs.Audio = Sound.Bridge;
        string path = Session.RecordingPath(dir);
        Assert(!File.Exists(path) && path != Session.RecordingPath(dir), "unique recording names and no leftover probe file");
        var audioOnly = Session.Arguments(serial, prefs, true, null);
        Assert(audioOnly.Contains("--no-window") && audioOnly.Contains("--no-video") && audioOnly.Contains("--audio-buffer=200") &&
            !audioOnly.Contains("--fullscreen") && !audioOnly.Contains("--record"), "audio-only ignores mirror options");
        var videoOnly = Session.Arguments(serial, prefs, false, null, Sound.Phone);
        Assert(videoOnly.Contains("--no-audio") && !videoOnly.Contains("--require-audio") && prefs.Audio == Sound.Bridge,
            "sharing alongside a listener preserves audio preferences");
        Assert(Session.Arguments(serial,prefs,false,path).Contains("--require-audio --audio-codec=raw --audio-buffer=200"),"bridge settings");
        var session = new Session(tools,serial,prefs,false,path);
        for (int i = 0; i < 50 && !session.Recording; i++) await Task.Delay(100);
        Assert(session.Recording && !session.Complete, "recording indication while running");
        Assert(await session.Stop() && await session.Completion == 0 && session.Complete &&
            File.ReadAllText(path) == "Finalized", "WM_CLOSE finalizes file with spaces");
        File.Delete(path);
        session = new Session(tools,serial,prefs,true,null);
        for (int i = 0; i < 50 && !session.Ready; i++) await Task.Delay(100);
        Assert(session.Ready && await session.Stop(), "audio only start and stop");
        session = new Session(tools,"lost",prefs,false,null);
        Assert(await session.Completion == 2, "stream disconnected");
        session = new Session(tools,"error",prefs,false,path);
        Assert(await session.Completion == 1 && session.WriteFailed && !session.Complete,"recording failure");
        Console.WriteLine(count + " checks passed");
    }
    static int Main()
    {
        try { Check().GetAwaiter().GetResult(); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
