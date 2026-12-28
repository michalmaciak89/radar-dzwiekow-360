# Sound Radar 360 · Radar Dźwięków 360

[English guide](README.en.md) · [Po polsku](#polski) · [Instrukcja po polsku](docs/INSTRUKCJA.md)

**Footsteps to your right or behind you?** Sound Radar 360 shows deaf and hard-of-hearing players where game sounds come from. Watch the circle as you turn in the game. You can set up the display using visual meters and play without listening through headphones.

**[Download for Windows 10 and 11 x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip)** · [Release notes](https://github.com/michalmaciak89/radar-dzwiekow-360/releases)

<p align="center">
  <img src="docs/obrazy/radar-71.png" width="300" alt="The strongest sound is on the right, with weaker sounds in front on the left and behind on the right. Najsilniejszy dźwięk jest z prawej. Słabsze widać z przodu po lewej i z tyłu po prawej.">
</p>

Read the circle like a clock. The top is ahead, the bottom is behind. A longer sector means a stronger signal. A pink dot marks a sound similar to a sample you selected.

## Start playing

1. Extract the ZIP and open **AudioDirectionRadar.exe**. The app is in Polish. The [English instructions](README.en.md#first-run) show the button names you'll see. From version 0.2.2, open **GUIDE.html** in the extracted folder for the offline English guide.
2. **For stereo**, choose **Pomiń** (Skip) and select the game's output in **Źródło dźwięku** (Audio source). You'll see left and right.
3. **For front, side and rear cues**, the game must send separate surround channels. Use a multichannel output or choose **Skonfiguruj 7.1** (Set up 7.1). The [wizard](README.en.md#set-up-71-with-the-polish-wizard) can route audio through VB-CABLE to ordinary headphones. Playback is optional.

Keep sound effects enabled in the game, even for visual-only use. Radar analyses the selected Windows audio output locally. Check the rules for overlays before playing online.

[Restore normal audio](README.en.md#restore-normal-audio) · [Build from source](README.en.md#for-developers) · [Report a problem](https://github.com/michalmaciak89/radar-dzwiekow-360/issues/new/choose) · [Share a change](CONTRIBUTING.md#english)

---

## Polski

**Kroki z prawej strony czy za plecami?** Radar Dźwięków 360 pokazuje niesłyszącym i słabosłyszącym graczom, skąd dochodzą dźwięki. Gdy obracasz się w grze, wskazania na kole zmieniają się razem z kierunkiem dźwięku. Możesz skonfigurować program wzrokowo i grać bez odsłuchu.

**[Pobierz dla Windows 10 i 11 x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip)** · [Szybki start](README.pl.md) · [Pełna instrukcja ze zdjęciami ekranu](docs/INSTRUKCJA.md)

Góra koła oznacza przód, a dół oznacza tył. Im dłuższy sektor, tym silniejszy dźwięk. Różowy punkt wskazuje dźwięk podobny do wybranej przez Ciebie próbki.

### Pierwsze uruchomienie

1. Rozpakuj ZIP i otwórz **AudioDirectionRadar.exe**. W tym samym folderze znajdziesz polską instrukcję **INSTRUKCJA.html** i od wersji 0.2.2 angielski poradnik **GUIDE.html**. Oba działają bez internetu.
2. **Jeśli korzystasz ze stereo**, wybierz **Pomiń**. W polu **Źródło dźwięku** wskaż wyjście, którego używa gra. Zobaczysz lewą i prawą stronę.
3. **Jeśli chcesz odróżnić przód, boki i tył**, gra musi wysyłać osobne kanały. Wybierz wyjście wielokanałowe lub **Skonfiguruj 7.1**. [Kreator](docs/INSTRUKCJA.md#start) pomoże skierować dźwięk przez VB-CABLE na zwykłe słuchawki. Odsłuch możesz pominąć.

Zostaw włączone efekty dźwiękowe w grze, nawet jeśli korzystasz tylko z obrazu. Radar analizuje dźwięk na Twoim komputerze. Przed grą online sprawdź zasady korzystania z nakładek.

[Przywróć dźwięk po grze](docs/INSTRUKCJA.md#powrot) · [Dla programistów](README.pl.md#dla-programistów) · [Zgłoś problem](https://github.com/michalmaciak89/radar-dzwiekow-360/issues/new/choose) · [Prześlij poprawkę](CONTRIBUTING.md#po-polsku)

## Author and license · Autor i licencja

Original author / Autor oryginału — **[Michał Maciak](https://github.com/michalmaciak89)** · [pirAACi](https://piraaci.pl/)  
Copyright © 2026 Michał Maciak (pirAACi) · [GNU GPL v3 only / wyłącznie wersja 3](LICENSE) (`GPL-3.0-only`) · [Dependencies / Składniki](docs/DEPENDENCIES.md)

If you improve Radar, please [share your changes](CONTRIBUTING.md#english) so other players can benefit. This is voluntary.  
Jeśli ulepszysz Radar, proszę, [prześlij mi poprawki](CONTRIBUTING.md#po-polsku), żeby mogli z nich skorzystać inni gracze. To dobrowolne.

**Also from pirAACi / Zobacz też** · [HeadMouse · Mysz żyroskopowa](https://github.com/michalmaciak89/mysz-zyroskopowa)
