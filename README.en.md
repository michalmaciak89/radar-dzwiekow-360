# Sound Radar 360 · Radar Dźwięków 360

[Project overview](README.md) · [Po polsku](README.pl.md) · [Download for Windows 10 and 11 x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip) · [Releases and checksums](https://github.com/michalmaciak89/radar-dzwiekow-360/releases) · [Get help](https://github.com/michalmaciak89/radar-dzwiekow-360/issues/new/choose)

Footsteps on your right or behind you? Radar turns game audio into a circular display for deaf and hard-of-hearing players. You can set it up using visual meters alone. Headphone playback is optional.

<p align="center">
  <img src="docs/obrazy/radar-71.png" width="320" alt="The longest sector points right. Two shorter sectors point front left and rear right. A pink dot marks a reference sound match on the right.">
</p>

Read the circle like a clock. **12 o’clock** is ahead, **3** is right, **6** is behind and **9** is left. Longer sectors mean stronger signals. A loud engine far away may produce a longer sector than nearby footsteps. The radar cannot determine a player's identity or position on the map.

## Choose a setup

| Your audio setup | What the radar can show | Where to start |
| --- | --- | --- |
| Stereo speakers or headphones | Left and right. Front and rear can look identical. | Use the game's current output. No extra driver is needed. |
| A multichannel output | Directions carried by the separate channels in the game mix. | Select the same output in the game and in Radar. |
| Stereo headphones and a game that outputs 7.1 | Front, sides and rear when the game sends independent channels. | Use the 7.1 wizard and VB-CABLE. You can skip headphone playback. |

**Keep sound effects enabled in the game**, even when you only want the visual display. Selecting 7.1 in Windows cannot recreate channels already mixed down to stereo. The bass channel (LFE) has no direction.

## First run

1. Download **Radar-Dzwiekow-360-win-x64.zip** above. Use **Extract all** and open `AudioDirectionRadar.exe` in the extracted folder. Keep the files together. Version 0.2.2 includes the .NET runtime and two offline guides, **GUIDE.html** in English and **INSTRUKCJA.html** in Polish.
2. The interface is in Polish. Choose **Pomiń** (Skip) for your current output, or **Skonfiguruj 7.1** (Set up 7.1) for the wizard.
3. For an existing output, set **Źródło dźwięku** (Audio source) to the device the game is playing through. Select **Uruchom** (Start) if capture is stopped.
4. In a practice area, turn the camera near a steady sound. Watch the sectors move. If the circle is hidden, choose **Pokaż radar** (Show radar).

**Before playing online**, check the rules for the game, server and tournament. Radar reads the selected Windows audio output locally via WASAPI. It does not read game memory. Overlay policies vary.

## Set up 7.1 with the Polish wizard

You can reopen **Kreator konfiguracji 7.1** from the main panel. Note your current playback device and microphone before changing any routing.

1. **Virtual device.** If prompted, install [VB-CABLE from VB-Audio](https://vb-audio.com/Cable/), a separate Windows driver. **Wznów po restarcie** saves your place. Restart Windows and reopen Radar. [Installation screen](docs/obrazy/instalacja-vb-cable.png)
2. **Channels.** Press Win + R, enter `mmsys.cpl` and select **Playback → CABLE Input → Configure → 7.1** if needed. Return to the wizard and select **Sprawdź ponownie** (Check again), then **Dalej** (Next).
3. **Game.** Enable 7.1 in the game. Route just the game to **CABLE Input** in its audio settings or the Windows volume mixer. Select that playback device in Radar too. Leave your microphone and voice chat on their usual devices. The game may fall silent in your headphones until the next step. [Routing screen](docs/obrazy/polaczenie-71.png)
4. **Headphones.** Choose **Dalej bez odsłuchu** (Continue without playback) for visuals only. For binaural playback, choose your physical headphones and **Włącz odsłuch na słuchawkach**. Use only one monitoring route to prevent an echo.
5. **Direction check.** Start the Windows speaker test and select **Sprawdź kanały** (Check channels). Watch the meters. Repeat with the game running. Windows and the game can send different channel layouts. Choose **Przejdź do radaru** to show the overlay.

The wizard checks the audio reaching Radar. A 7.1 device name alone does not establish that the game is using its rear channels.

## Make the display easier to read

- [Settings screen](docs/obrazy/ustawienia.png) · Adjust size, placement and sensitivity. If the overlay disappears in full-screen mode, try a borderless window and **Zawsze na wierzchu** (Always on top).
- Load a short WAV or MP3 you have permission to use. A pink **Cel** marker highlights sounds similar to that sample. The percentage is a similarity score. Overlapping sounds can cause missed or false matches.
- If the circle is empty, check that the game and Radar use the same device. Clear **Pokazuj tylko cel** (Show target only) to see all sectors.

## Restore normal audio

Select **Przywróć urządzenia** (Restore devices) to undo routing changes made by Radar. **Zatrzymaj** (Stop) ends capture and monitoring. Hiding the circle keeps capture running.

If you changed the game output manually, restore it in the game or in the Windows volume mixer too. Check the default playback and recording devices in `mmsys.cpl`. If teammates hear game audio, select your physical microphone in Windows and in the chat app. [Illustrated Polish manual](docs/INSTRUKCJA.md#powrot)

## For developers

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows x64. From the repository root, run

```powershell
dotnet restore AudioDirectionRadar.slnx
dotnet build AudioDirectionRadar.slnx -c Release
dotnet run --project AudioDirectionRadar -c Release --no-build
```

[Audio](AudioDirectionRadar/Audio) captures and maps channels. [Analysis](AudioDirectionRadar/Analysis) estimates direction and compares reference sounds. The [overlay](AudioDirectionRadar/Overlay) draws the result using WPF and SkiaSharp. [Output](AudioDirectionRadar/Output) handles optional binaural playback. [Setup](AudioDirectionRadar/Setup) manages the wizard and device changes.

The [xUnit suite](AudioDirectionRadar.Tests) includes mapping, downmix detection, sample matching, playback and setup regressions. Use `dotnet test AudioDirectionRadar.slnx -c Release` to run it. The [MP3 fixture](AudioDirectionRadar.Tests/Fixtures/README.md) is a synthetic frequency sweep.

[Report a bug or accessibility barrier](https://github.com/michalmaciak89/radar-dzwiekow-360/issues/new/choose) in English or Polish. Include your app and Windows versions, the audio layout shown in the panel, and what you expected to see. Omit private recordings, settings files and personal details.

Radar is part of [pirAACi](https://piraaci.pl/). Another project in the same initiative is [HeadMouse](https://github.com/michalmaciak89/mysz-zyroskopowa), a Bluetooth mouse controlled by head movement.

## Author and license

**Michał Maciak** ([@michalmaciak89](https://github.com/michalmaciak89)) is the original author and maintainer. Copyright © 2026 Michał Maciak (pirAACi).

Original project materials in this revision are available under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`). When distributing modified versions, keep copyright and license notices, identify and date changes, and license the covered work under GPLv3. Provide the corresponding source for distributed binaries as required by the license. [Third-party components](docs/DEPENDENCIES.md) retain their own licenses.

Please [send improvements back to the project](CONTRIBUTING.md) so other players can benefit. Contributing upstream is voluntary.
