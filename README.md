# Radar Dźwięków 360

**Wirtualne 7.1 na zwykłych słuchawkach stereo.** Ktoś nadchodzi z prawej strony czy z tyłu po prawej? Radar Dźwięków 360 pokazuje tę różnicę na ekranie, nawet gdy grasz na słuchawkach z dwoma kanałami.

Gdy gra wysyła dźwięk 7.1 przez VB-CABLE, radar analizuje każdy kanał osobno i pokazuje kierunki wokół Twojej postaci. Po włączeniu odsłuchu przestrzennego program emuluje układ głośników 7.1 w słuchawkach. Wskazania na ekranie działają również przy wyłączonym odsłuchu.

[Jak skonfigurować 7.1 na słuchawkach](docs/INSTRUKCJA.md#kabel) · [Jak sprawdzić, czy gra wysyła dźwięk z tyłu](docs/INSTRUKCJA.md#pomiar)

Radar Dźwięków 360 to polska nakładka dla Windows 10 i 11 (x64), stworzona z myślą o osobach niesłyszących i słabosłyszących oraz graczach, którym trudno rozpoznać kierunek dźwięku.

[Pobierz program dla Windows x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip) · [Instrukcja krok po kroku](docs/INSTRUKCJA.md) · [Wszystkie wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases)

Radar jest częścią większego projektu realizowanego w ramach platformy **[Piraaci.pl](https://piraaci.pl/)**. Platforma pomaga osobom z niepełnosprawnościami pokonywać bariery w dostępie do rozrywki i wspólnej gry.

## W czym może pomóc?

Gdy gra podpowiada kierunek wyłącznie dźwiękiem, kolorowe sektory na ekranie pomagają zdecydować, w którą stronę spojrzeć. Możesz poszukać towarzysza po odgłosie kroków, obrócić się w stronę wołania o pomoc albo zauważyć nadjeżdżający pojazd i zejść mu z drogi.

| Gra wysyła stereo | Gra wysyła 7.1 przez VB-CABLE |
|:---:|:---:|
| ![Radar stereo pokazuje dźwięk i dopasowanie próbki po lewej stronie.](docs/obrazy/stereo.png) | ![Radar 7.1 pokazuje kilka kierunków, z najsilniejszym sygnałem i dopasowaniem próbki po prawej.](docs/obrazy/radar-71.png) |
| Widać różnicę między lewą i prawą stroną. | Widać także przód, boki i tył, jeśli gra przesyła osobne kanały. |

Dłuższy sektor oznacza silniejszy sygnał. Różowy znacznik pojawia się po rozpoznaniu dźwięku podobnego do wczytanej próbki WAV lub MP3. Radar nie rozróżnia członków drużyny i przeciwników ani nie ustala odległości od postaci.

## Pierwsze uruchomienie

1. Pobierz **Radar-Dzwiekow-360-win-x64.zip** z [najnowszego wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest). Archiwa „Source code” zawierają kod dla programistów.
2. Kliknij ZIP prawym przyciskiem, wybierz **Wyodrębnij wszystkie** i otwórz rozpakowany folder. Uruchom **`AudioDirectionRadar.exe`**. Paczka zawiera środowisko .NET.
3. Uruchom grę. W panelu **Źródło dźwięku** wybierz te same słuchawki lub głośniki, na które gra wysyła dźwięk. Na początek pozostaw wyłączony dodatkowy odsłuch.
4. Jeśli nasłuch jest zatrzymany, kliknij **Uruchom**. Obróć postać w pobliżu stałego źródła dźwięku. Obserwuj, jak zmieniają się sektory.

### Jak włączyć wirtualne 7.1 na słuchawkach

1. [Zainstaluj VB-CABLE](docs/INSTRUKCJA.md#kabel) i [ustaw 7.1 w Windows oraz w grze](docs/INSTRUKCJA.md#kanaly).
2. Skieruj dźwięk gry na **CABLE Input** i wybierz **CABLE Input** jako **Źródło dźwięku** w radarze.
3. W sekcji **Wyjście słuchawkowe** wybierz fizyczne słuchawki i włącz **Odsłuch przestrzenny na słuchawkach**, jeśli chcesz również słyszeć grę.
4. Kliknij **Sprawdź kanały** podczas testu głośników lub w scenie z dźwiękami po bokach i z tyłu.

Dokładność wskazań zależy od sygnału z gry. Jeśli gra wysyła wyłącznie stereo, radar rozróżnia lewą i prawą stronę. Samo ustawienie 7.1 w Windows nie odtworzy brakujących kanałów tylnych.

## Instrukcja dla graczy

- [Jak zmienić wyjście w Windows 11 lub 10, także dla jednej gry](docs/INSTRUKCJA.md#windows)
- [Jak zainstalować VB-CABLE i odróżnić CABLE Input od CABLE Output](docs/INSTRUKCJA.md#kabel)
- [Jak ustawić 7.1, słuchawki i sprawdzić kanały wzrokowo](docs/INSTRUKCJA.md#kanaly)
- [Jak ustawić radar i wykrywać wybrany odgłos](docs/INSTRUKCJA.md#nakladka)
- [Jak przywrócić dźwięk i mikrofon po grze](docs/INSTRUKCJA.md#powrot)
- [Co zrobić, jeśli radar milczy, słychać echo albo brakuje tylnych kanałów](docs/INSTRUKCJA.md#pomoc)

## Zanim zagrasz online

Radar analizuje lokalnie dźwięk z wybranego wyjścia Windows przez WASAPI. Na tym samym wyjściu mogą być też słyszalne rozmowy, muzyka i powiadomienia. Aby oddzielić je od gry, skieruj tylko grę na wirtualny kabel. Program nie odczytuje pamięci gry. Przed rozgrywką sprawdź, czy zasady gry, serwera lub turnieju dopuszczają takie nakładki.

## Dla programistów

Do kompilacji na Windows x64 potrzebny jest [.NET 10 SDK](https://dotnet.microsoft.com/pl-pl/download/dotnet/10). Interfejs wykorzystuje WPF i SkiaSharp, a do obsługi audio służy NAudio. W PowerShell w katalogu repozytorium wykonaj kolejno poniższe polecenia.

```powershell
dotnet restore AudioDirectionRadar.slnx
dotnet build AudioDirectionRadar.slnx -c Release
dotnet run --project AudioDirectionRadar -c Release --no-build
```

Aby uruchomić testy xUnit, użyj `dotnet test AudioDirectionRadar.slnx -c Release`. Testy obejmują m.in. mapowanie kanałów, filtrację, dopasowanie próbek, odsłuch i przywracanie urządzeń na symulowanych sesjach. Plik `taunt.mp3` jest próbką testową.

[Zgłoś problem na GitHubie](https://github.com/michalmaciak89/radar-dzwiekow-360/issues). Podaj wersję programu i Windows, format z nagłówka panelu oraz kroki prowadzące do problemu. Pomiń prywatne nagrania, ścieżki do plików i dane konta.
