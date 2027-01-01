# FLUX

See your Android screen on your Windows PC over Wi-Fi. Play a game on your phone, watch it on a bigger screen, or record it. Listen through your PC headphones with or without screen sharing.

[First-time setup](#first-time-setup) · [Connect again](#connect-again) · [Record a video](#record-a-video) · [Fix a problem](#fix-a-problem)

![FLUX with a phone connected over Wi-Fi. Start Sharing is on the left. Video, recording and sound controls are below.](docs/images/flux.png)

## First-time setup

You need a **64-bit Windows 10 or 11 PC** and a **phone with Android 11 or newer**. FLUX has been tested on Android 16. Connect both devices to the same Wi-Fi network. Use a network you trust, such as your home Wi-Fi.

### 1. Open FLUX on your PC

If FLUX is already open, go to step 2.

1. On the [FLUX GitHub page](https://github.com/MANVIK124/FLUX), click the green **Code** button, then **Download ZIP**.
2. Open **Downloads**. Right-click the FLUX ZIP file and choose **Extract All**.
3. Open the new folder. Inside it, find **Open-FLUX.cmd** and double-click it. Windows may show the name as **Open-FLUX**.
4. Wait for the FLUX window to open. The first time, Windows prepares the app. If you see a message about .NET, follow [these steps](#fix-a-problem).

### 2. Check the tools on your PC

If you see **ADB & scrcpy ready**, go to step 3.

If you see **Set Up Tools**, FLUX needs two small tools to connect to your phone and show its screen. They come in one download.

1. Open the [official scrcpy page for Windows](https://github.com/Genymobile/scrcpy/blob/master/doc/windows.md). Click the **64-bit** ZIP file. Its name starts with `scrcpy-win64-`.
2. Right-click the ZIP file and choose **Extract All**. Keep all the files together.
3. In FLUX, click **Set Up Tools** → **Choose tools folder**.
4. Select the folder that contains both **adb.exe** and **scrcpy.exe**. Click **OK**, then **Save settings**.

### 3. Turn on wireless debugging on your phone

This setting lets your phone connect to FLUX without a cable.

1. Open **Settings** → **About phone**. Find **Build number**. On Samsung phones, look under **Software information**.
2. Tap **Build number** seven times. Enter your phone PIN if asked.
3. Go back to **Settings** and search for **Developer options**.
4. Open **Developer options**. Turn on **Wireless debugging**, then tap its name to open it.

### 4. Pair your phone with your PC

Pairing tells your phone to trust this PC. You usually only need to do this once.

1. **On your PC**, click **Connect Phone** → **Pair new phone**. If another phone is already connected, click **Devices** first.
2. **On your phone**, tap **Pair device with pairing code**. Keep this box open.
3. **On your PC**, enter the address, port and six-digit code shown on your phone. Click **Pair phone**.

> **How to read the numbers**
>
> If your phone shows `192.0.2.10:40000`, enter `192.0.2.10` in **Pairing IP address** and `40000` in **Pairing port**. The colon separates the two parts. Use the numbers on your own phone.

![Pair new phone in FLUX with an example address, pairing port and hidden six-digit code.](docs/images/pair.png)

### 5. Start sharing

If your phone appears under **Available devices**, click its name. If you already see **Start Sharing**, you’re ready.

If your phone is missing, go back to the main **Wireless debugging** screen on your phone. Find **IP address & port**. In FLUX, choose **Already paired**, enter those numbers and click **Connect**.

**The port can change.** In this example, the pairing box showed `40000`, but the main screen shows `40001`. Use the port from the main screen to connect.

![Already paired in FLUX with the same example address and a different connection port.](docs/images/connect.png)

Click **Start Sharing**. Your screen opens in a separate window. Keep using your phone to play or tap. If you want to save a video, [turn on recording](#record-a-video) before you start.

## Connect again

1. Join the same Wi-Fi network and turn on **Wireless debugging** on your phone.
2. Open the **bin** folder inside FLUX and double-click **FLUX.exe**.
3. If you see your phone’s name, click **Start Sharing**. To switch phones, click **Devices**.
4. If your phone is missing, click **Connect Phone** → **Already paired**. Check the saved address and port against the main **Wireless debugging** screen, then click **Connect**.

When you finish, click **Stop Sharing**. Click **Disconnect** to end the Wi-Fi connection. To keep the phone from connecting again automatically, turn off **Wireless debugging**.

## Record a video

1. Turn on **Record session** before sharing. Click **Change** to choose where to save the video.
2. Under **Phone audio**, choose **scrcpy** if you want game sound in the video. **Phone only makes a silent video.**
3. Click **Start Sharing**. Look for **REC** and the timer in FLUX.
4. Click **Stop Sharing**. Wait for the saved message, then click **Show file** to find your video.

FLUX saves videos as `.mkv` files. Recording is off each time you open the app. To start or stop recording while sharing, stop sharing first, change **Record session**, then start sharing again.

**Try a short recording first.** Play it back and check the picture and sound before recording a full game. Some apps block sound or video capture.

## Choose where to hear sound

| Phone audio | Where you hear it | Sound in the video |
| --- | --- | --- |
| **Phone only** | On your phone unless you click **Start listening** | No |
| **scrcpy** | PC speakers or headphones | Yes, if the app allows it |
| **Bridge** | PC speakers or headphones, with a small delay | Yes, if supported. Files are larger. |

To control the screen and sound separately, choose **Phone only**. Click **Start Sharing** and **Start listening** in either order. You can stop one and keep the other going. Click **Sound settings** to choose your headphones.

With **scrcpy** or **Bridge**, starting a share plays sound on the PC automatically. If you’re already listening, FLUX keeps that audio stream running separately unless you’re recording with sound. In that case, the recording takes over playback and **Stop Sharing** ends both.

If you use Audio Forwarder separately, close it first to avoid hearing sound twice.

## Adjust the picture

Start with **Balanced**. Try **Fast** if the picture falls behind, **Gaming** for smoother motion, or **High** for more detail. Your phone and Wi-Fi affect how smoothly the picture moves.

- Rotate your phone to switch between portrait and landscape.
- Resize the screen window to fit your desktop. Press **F11** in that window to enter or leave full screen.
- Press **Left Alt + W** to remove black borders.
- To change picture quality or the recording’s audio mode, stop sharing, choose your settings and start again.

## Fix a problem

| What you see | What to try |
| --- | --- |
| FLUX won’t open or asks for .NET | Install the [Microsoft .NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48). Choose **Developer Pack** on that page. Then double-click **Open-FLUX.cmd** again. |
| FLUX still says **Set Up Tools** | Open the folder you extracted. If there is another folder inside, open it. Select the folder with both **adb.exe** and **scrcpy.exe**. |
| You can’t find **Build number** | Check [Google’s guide for different phones](https://developer.android.com/studio/debug/dev-options#enable). |
| The code expired or pairing failed | Open **Pair device with pairing code** again. Use the new code and port. Keep the box open until pairing finishes. |
| The phone won’t connect or keeps disconnecting | Unlock the phone. Check that both devices use the same Wi-Fi. Click **Refresh**. Check the current connection port. Some guest networks and firewalls block connections between devices. |
| The picture is black | Try showing your phone’s home screen. If it appears, the app you were using may block screen sharing. |
| The video has no sound | Select **scrcpy** before starting a new recording. Keep the phone unlocked when you start. Try a different app if the video is still silent. |
| The video didn’t save | Click **Change** and choose your **Videos** folder. Check that your PC has free space. If the phone disconnected, the last video may be incomplete. |

<details>
<summary>Technical details and tests</summary>

FLUX is a Windows app built with C#, WPF and .NET Framework 4.8. The launcher uses MSBuild. It requires ADB and scrcpy 5 or newer. FLUX never downloads these tools automatically.

- **Tools** — FLUX checks the folder you choose in **Settings**. With **Use default search**, it checks `.tools` beside the app, the project’s `.tools` folder, the neighboring `audio-streaming-\.tools` folder, then PATH.
- **Privacy** — FLUX stores preferences and the last successful manual connection address in `%LOCALAPPDATA%\FLUX\settings.xml`. It never saves or logs pairing codes. Android manages paired PCs under **Wireless debugging**. Tap a PC and choose **Forget** to remove it.
- **Video** — **Settings** lets you change resolution, frame rate and bitrate. Gaming allows up to 90 frames per second. Actual performance varies.
- **Audio** — scrcpy mode uses Opus. Bridge uses raw PCM and a 200 ms playback buffer. See [scrcpy audio support](https://github.com/Genymobile/scrcpy/blob/master/doc/audio.md).
- **Tests** — Run the following command in PowerShell from the project folder. The tests use simulated devices and never capture your phone.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tests\Test.ps1
```

</details>

## License

FLUX uses the [MIT License](LICENSE). ADB and scrcpy have their own licenses.
