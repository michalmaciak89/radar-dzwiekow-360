# Radar Dźwięków 360

**Zobacz, z której strony dochodzi dźwięk w grze.** Radar Dźwięków 360 to polska nakładka dla Windows 10 i 11 (x64), stworzona z myślą o osobach niesłyszących i słabosłyszących oraz graczach, którym trudno rozpoznać kierunek dźwięku.

[Pobierz program dla Windows x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip) · [Instrukcja krok po kroku](docs/INSTRUKCJA.md) · [Wszystkie wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases)

Radar jest częścią większego projektu realizowanego w ramach platformy **[Piraaci.pl](https://piraaci.pl/)**. Platforma pomaga osobom z niepełnosprawnościami pokonywać bariery w dostępie do rozrywki i wspólnej gry.

## W czym może pomóc?

Gdy gra podpowiada kierunek wyłącznie dźwiękiem, kolorowe sektory na ekranie pomagają zdecydować, w którą stronę spojrzeć. Możesz poszukać towarzysza po odgłosie kroków, obrócić się w stronę wołania o pomoc albo zauważyć nadjeżdżający pojazd i zejść mu z drogi.

| Stereo na słuchawkach | Dźwięk wielokanałowy 7.1 |
|:---:|:---:|
| ![Radar stereo pokazuje dźwięk i dopasowanie próbki po lewej stronie.](docs/obrazy/stereo.png) | ![Radar 7.1 pokazuje kilka kierunków, z najsilniejszym sygnałem i dopasowaniem próbki po prawej.](docs/obrazy/radar-71.png) |
| Widać różnicę między lewą i prawą stroną. | Widać także przód, boki i tył, jeśli gra przesyła osobne kanały. |

Dłuższy sektor oznacza silniejszy sygnał. Różowy znacznik pojawia się po rozpoznaniu dźwięku podobnego do wczytanej próbki WAV lub MP3. Radar nie rozróżnia członków drużyny i przeciwników ani nie ustala odległości od postaci.

## Pierwsze uruchomienie

1. Pobierz **Radar-Dzwiekow-360-win-x64.zip** z [najnowszego wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest). Archiwa „Source code” zawierają kod dla programistów.
2. Kliknij ZIP prawym przyciskiem, wybierz **Wyodrębnij wszystkie** i otwórz rozpakowany folder. Uruchom **`AudioDirectionRadar.exe`**. Paczka zawiera środowisko .NET.
3. Uruchom grę. W panelu **Źródło dźwięku** wybierz te same słuchawki lub głośniki, na które gra wysyła dźwięk. Na początek pozostaw wyłączony dodatkowy odsłuch.
4. Jeśli nasłuch jest zatrzymany, kliknij **Uruchom**. Obróć postać w pobliżu stałego źródła dźwięku. Obserwuj, jak zmieniają się sektory.

**Do pracy w stereo wystarczą zwykłe słuchawki lub głośniki.** Jeśli gra obsługuje 7.1, a słuchawki udostępniają tylko stereo, możesz użyć opcjonalnego sterownika VB-CABLE. Wirtualny kabel sam nie odtwarza dźwięku w słuchawkach. Instrukcja pokazuje, jak włączyć odsłuch i wrócić do wcześniejszych ustawień.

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
