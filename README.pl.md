# Sound Radar 360 · Radar Dźwięków 360

[English guide](README.en.md) · [Strona projektu](README.md#polski) · [Pełna instrukcja po polsku](docs/INSTRUKCJA.md) · [Zgłoś problem](https://github.com/michalmaciak89/radar-dzwiekow-360/issues/new/choose)

**Kroki z prawej strony czy za plecami?** Radar pokazuje na ekranie, skąd dochodzą dźwięki w grze. Powstał z myślą o graczach niesłyszących i słabosłyszących. Kierunki możesz sprawdzić wzrokowo już podczas konfiguracji, a potem grać z samym obrazem lub z wirtualnym dźwiękiem 7.1 na zwykłych słuchawkach.

**[Pobierz program dla Windows 10 i 11 x64](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest/download/Radar-Dzwiekow-360-win-x64.zip)** · [Wydania i sumy kontrolne](https://github.com/michalmaciak89/radar-dzwiekow-360/releases)

<p align="center">
  <img src="docs/obrazy/radar-71.png" width="320" alt="Radar 7.1. Najsilniejszy sygnał i różowy znacznik są po prawej. Słabsze sygnały widać z przodu po lewej i z tyłu po prawej.">
</p>

Na ilustracji najsilniejszy sygnał dochodzi z prawej. Słabsze widać z przodu po lewej i z tyłu po prawej. Różowy punkt oznacza podobieństwo do wybranej próbki dźwięku.

## Wybierz sposób korzystania

| Chcę… | Od czego zacząć |
| --- | --- |
| Zobaczyć lewą i prawą stronę | Wybierz **Pomiń**, a w **Źródle dźwięku** ustaw to samo wyjście stereo, z którego korzysta gra. Kliknij **Uruchom**, jeśli nasłuch jest zatrzymany. Dodatkowy sterownik jest zbędny. |
| Odróżnić przód, boki i tył | Gra musi wysyłać osobne kanały. Wybierz swoje wyjście wielokanałowe lub przejdź przez [kreator 7.1](#pierwsze-uruchomienie). Samo stereo nie pozwala wiarygodnie odróżnić przodu od tyłu. |
| Grać bez odsłuchu | W kroku 4 wybierz **Dalej bez odsłuchu**. Pozostaw włączone efekty w grze, żeby radar miał sygnał do analizy. |
| Przywrócić dźwięk po zmianie urządzenia | Wybierz **Przywróć urządzenia**. Jeśli wyjście gry zmieniono ręcznie, [cofnij też przypisanie w Windows lub w grze](docs/INSTRUKCJA.md#powrot). |

## Jak działa 7.1 na zwykłych słuchawkach?

Gra wysyła osiem kanałów dźwięku do wirtualnego urządzenia **VB-CABLE**. Radar analizuje je, zanim trafią do słuchawek. Dzięki temu na ekranie widać różnicę między odgłosem dochodzącym z przodu, z boku i z tyłu. Kilka kierunków może pojawić się jednocześnie.

Po włączeniu odsłuchu program emuluje układ głośników 7.1 na zwykłych słuchawkach. Możesz też wyłączyć odsłuch i korzystać wyłącznie ze wskazań wizualnych. Pozostaw wtedy włączone efekty dźwiękowe w grze, żeby radar odbierał sygnał.

**Gra musi przesyłać osobne kanały przestrzenne.** Sam wybór 7.1 w Windows nie wystarczy, jeśli gra łączy wszystkie odgłosy w dwa kanały. Wbudowany pomiar pozwala sprawdzić to wzrokowo.

## Pierwsze uruchomienie

1. Pobierz **Radar-Dzwiekow-360-win-x64.zip** i wybierz **Wyodrębnij wszystkie**. W paczce 0.2.2 znajdziesz środowisko .NET oraz dwie instrukcje działające bez internetu, polską **INSTRUKCJA.html** i angielską **GUIDE.html**.
2. Otwórz rozpakowany folder i uruchom **`AudioDirectionRadar.exe`**. Zostaw pozostałe pliki w folderze programu.
3. Na ekranie powitalnym wybierz **Skonfiguruj 7.1**. Jeśli wybierzesz **Pomiń**, wrócisz do konfiguracji przez **Kreator konfiguracji 7.1** w panelu głównym.

### Pięć kroków w kreatorze

| Krok | Co zrobić |
| --- | --- |
| 1. [VB-CABLE](docs/INSTRUKCJA.md#kabel) | Pobierz sterownik ze strony VB-Audio i zainstaluj go zgodnie ze wskazówkami. Wybierz **Wznów po restarcie**, uruchom ponownie Windows i otwórz radar. Jeśli kabel jest już dostępny, kreator pominie instalację. |
| 2. [Windows](docs/INSTRUKCJA.md#kanaly) | Jeśli kabel udostępnia już 7.1, kliknij **Dalej**. W przeciwnym razie w panelu dźwięku wybierz **Odtwarzanie → CABLE Input → Konfiguruj → 7.1**. Wróć i kliknij **Sprawdź ponownie**. |
| 3. [Gra](docs/INSTRUKCJA.md#trasa) | Włącz 7.1 w grze. Skieruj na kabel tylko grę lub tymczasowo przełącz domyślne wyjścia Windows. Pierwszy wariant pozwala oddzielić rozmowy i powiadomienia od gry. |
| 4. [Słuchawki](docs/INSTRUKCJA.md#odsluch) | Wybierz swoje słuchawki i zaznacz **Włącz odsłuch na słuchawkach** lub wybierz **Dalej bez odsłuchu**. |
| 5. [Kierunki](docs/INSTRUKCJA.md#pomiar) | Uruchom test głośników w Windows i kliknij **Sprawdź kanały**. Powtórz pomiar w grze. Po zakończeniu wybierz **Przejdź do radaru**. |

## Jak czytać radar podczas gry?

Góra koła odpowiada przodowi, dół wskazuje tył. Im dłuższy sektor, tym silniejszy dźwięk z danej strony. Siła sygnału nie określa odległości od postaci.

Wczytaj krótki plik WAV lub MP3, aby wyróżnić np. odgłos alarmu. **Różowy znacznik** wskazuje kierunek sygnału podobnego do próbki. Wartość procentowa opisuje podobieństwo. Radar nie rozpoznaje tożsamości gracza ani przynależności do drużyny.

- [Dostosuj wielkość, położenie i czułość radaru](docs/INSTRUKCJA.md#nakladka)
- [Wyróżnij konkretny odgłos](docs/INSTRUKCJA.md#probka)
- [Zmień urządzenie wyjściowe w Windows 10 lub 11](docs/INSTRUKCJA.md#windows)
- [Przywróć dźwięk i mikrofon po grze](docs/INSTRUKCJA.md#powrot)
- [Rozwiąż problemy z brakiem dźwięku, echem lub tylnymi kanałami](docs/INSTRUKCJA.md#pomoc)

## Zanim zagrasz online

Radar analizuje lokalnie dźwięk z wybranego wyjścia Windows przez WASAPI. Program nie odczytuje pamięci gry. Przed rozgrywką sprawdź, czy zasady gry, serwera lub turnieju dopuszczają takie nakładki.

## Dla programistów

Do kompilacji na Windows x64 potrzebny jest [.NET 10 SDK](https://dotnet.microsoft.com/pl-pl/download/dotnet/10). Interfejs wykorzystuje WPF i SkiaSharp, a do obsługi audio służy NAudio. W PowerShell w katalogu repozytorium wykonaj kolejno poniższe polecenia.

```powershell
dotnet restore AudioDirectionRadar.slnx
dotnet build AudioDirectionRadar.slnx -c Release
dotnet run --project AudioDirectionRadar -c Release --no-build
```

Aby uruchomić testy xUnit, użyj `dotnet test AudioDirectionRadar.slnx -c Release`. Testy obejmują m.in. mapowanie kanałów, filtrację, dopasowanie próbek, odsłuch, wznawianie kreatora, rozpoznawanie 7.1 i przywracanie urządzeń na symulowanych sesjach. Do sprawdzania obsługi MP3 służy [syntetyczny sygnał o zmiennej częstotliwości](AudioDirectionRadar.Tests/Fixtures/README.md).

[Zgłoś problem na GitHubie](https://github.com/michalmaciak89/radar-dzwiekow-360/issues). Podaj wersję programu i Windows, format z nagłówka panelu oraz kroki prowadzące do problemu. Pomiń prywatne nagrania, ścieżki do plików i dane konta.

## O projekcie

Radar jest częścią [pirAACi](https://piraaci.pl/). W ramach tej samej inicjatywy powstaje [HeadMouse](https://github.com/michalmaciak89/mysz-zyroskopowa), mysz Bluetooth sterowana ruchami głowy.

## Autor i licencja

Autorem oryginału jest **Michał Maciak** ([@michalmaciak89](https://github.com/michalmaciak89)). Copyright © 2026 Michał Maciak (pirAACi).

Własne materiały projektu w tej wersji są dostępne na [licencji GNU GPL w wersji 3](LICENSE) (`GPL-3.0-only`). Możesz korzystać z programu, zmieniać go i sprzedawać. Gdy przekazujesz innym zmienioną wersję, zachowaj informacje o autorstwie, oznacz zmiany i ich datę oraz udostępnij program objęty GPL na tych samych warunkach. Odbiorcom gotowego programu zapewnij dostęp do odpowiadających mu źródeł zgodnie z licencją. [Biblioteki i sterowniki mają własne warunki](docs/DEPENDENCIES.md).

Jeśli poprawisz działanie Radaru lub instrukcję, proszę, [prześlij mi poprawkę](CONTRIBUTING.md). Dzięki temu będę mógł uwzględnić ją w kolejnym wydaniu. Przesłanie zmian do tego repozytorium jest dobrowolne.
