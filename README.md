# DuoCasques

**[Download DuoCasques.exe for Windows x64](https://github.com/RomainEude/DuoCasques/raw/refs/heads/main/downloads/v0.2.0/DuoCasques.exe)** · v0.2.0 · 20.5 KiB

Open the downloaded file on Windows 11 x64 with .NET Framework 4.8. No installer or compiler is needed. [Set up both headphones](#watch-together) once the app opens.

This executable is unsigned. Windows Smart App Control may block it. Keep Windows security protections enabled.

<details>
<summary>Verify the download (SHA-256)</summary>

`d1056cc3cbcacedd686f18f2527183699ed5b8c91633f1bcfbdd89345a8417e2`

</details>

Watch a movie on one Windows laptop with two pairs of Bluetooth headphones. DuoCasques plays a copy of the default output through a second playback device. It uses Windows WASAPI loopback, runs offline and needs no virtual audio driver.

I made the first version for a flight with a friend. Both pairs could connect, but we had to choose which one would play the movie. That prototype knew the names of our headphones. This version lets you choose the second output.

![DuoCasques showing the two playback outputs and delay control](preview.png)

*Windows build preview with sample headphone names.*

## Stable mode in v0.2.0

Stable mode starts automatically when you click **Start sharing**. Choose any compatible second output. You can use different headphone brands. Both outputs must support **48 kHz stereo**.

The app targets 70 ms of buffered audio on the second output. If that buffer empties, it refills before restarting and raises the target in 20 ms steps up to 120 ms, subject to device capacity. This can reduce dropouts at the cost of extra delay. The actual queue can exceed the target. Bluetooth interference can still interrupt playback.

The counters reset each time you start sharing.

| Counter | What it measures |
| --- | --- |
| Source gaps | Discontinuities reported by Windows on the first output |
| Refills | Times the second output ran out of queued audio and had to refill |
| Resyncs | Times the app dropped excess queued audio to catch up |

Zero counts cannot rule out wireless dropouts after Windows sends the audio to the headphones. If playback stutters, try each pair alone, then swap the default output and reconnect. If possible, try 5 GHz Wi-Fi instead of 2.4 GHz.

## Build from source (optional)

You need Windows 11 x64, the .NET Framework 4.8 runtime and the 64-bit .NET Framework C# compiler. There are no NuGet dependencies.

1. Choose **Code → Download ZIP** on GitHub and extract the archive.
2. Open the extracted folder, review `build.cmd` and run it. You can also run the command below in Command Prompt from that folder.
3. Open `DuoCasques.exe` in the same folder. This is your local build. Its file hash may differ from the published executable.

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:DuoCasques.exe DuoCasques.cs
```

## Watch together

1. Connect both pairs in Windows and set each to a comfortable volume. The volume controls are independent.
2. In **Settings → System → Sound**, choose the first pair as the default output. Both outputs need **two channels at 48,000 Hz**. Leave the player on the Windows default.
3. Open DuoCasques, select the other pair under **Also play through** and click **Start sharing**. Check the names carefully. Windows may also list speakers and monitors.
4. Choose **Test both headphones**. Compare the three beeps with one earbud from each pair. The meter shows the audio sent by the app. Only the listeners can confirm playback.
5. Keep the app open or minimized. **Stop sharing** or closing the window ends the copy.

**Privacy** — Anything played on the default output can be heard on the second device, including notifications and calls. The app does not open a microphone, write audio to disk or use the network.

## Getting the timing right

Start at 0 ms. If the second pair plays **early**, increase its extra delay in 5 ms steps. If it plays **late**, stop sharing, swap the Windows default, click **Refresh** and select the other output. The adjustment adds up to 400 ms to the second device only.

The displayed buffer is a software queue estimate. Bluetooth transmission, headphone processing and video playback each affect lip sync. If the two pairs agree but both lag behind the picture, adjust the player's audio offset.

## Known limits

- This is an early build. Your adapter and drivers must sustain two simultaneous audio streams. Reconnect both pairs and use **Refresh** if a device changes.
- The Windows shared mix must be stereo, 48 kHz, 32-bit floating point internally. A 16-bit stereo device setting can still meet this condition. No sample-rate conversion is included.
- Calls can switch Bluetooth headsets into hands-free mode. Close voice apps or choose a separate microphone if the sound changes.
- Exclusive-mode playback or protected content may bypass loopback. A specific app routed to another output will not be mirrored.

If reporting a problem, include your Windows version, both headphone models and which pair plays first. Omit serial numbers and personal device names.

Built with help from ChatGPT. Source is published for inspection. No license has been selected.
