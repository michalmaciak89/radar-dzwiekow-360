# Radar Dźwięków 360 — instrukcja dla graczy

Radar pokazuje na ekranie, z której strony dochodzi dźwięk. Gdy w grze trudno Ci usłyszeć kroki, wołanie innej postaci lub zbliżający się pojazd, spójrz na podświetlone części koła. Możesz korzystać z programu bez słuchania sygnałów testowych.

Program dla Windows 10 i 11 x64 powstał w ramach większego projektu platformy [Piraaci.pl](https://piraaci.pl/), która pomaga usuwać bariery napotykane przez osoby z niepełnosprawnościami.

## Wybierz, od czego chcesz zacząć

- [1. Mam słuchawki lub głośniki i chcę szybko zacząć](#start)
- [2. Chcę zrozumieć wskazania radaru](#odczyt)
- [3. Chcę zmienić wyjście dźwięku w Windows 11 lub 10](#windows)
- [4. Chcę zainstalować VB-CABLE](#kabel)
- [5. Chcę przesłać na kabel samą grę albo dźwięk całego systemu](#trasa)
- [6. Chcę skonfigurować 5.1 lub 7.1 i odsłuch na słuchawkach](#kanaly)
- [7. Chcę wzrokowo sprawdzić, czy działają tylne kanały](#pomiar)
- [8. Chcę zmienić położenie, wygląd i czułość radaru](#nakladka)
- [9. Chcę wyróżnić konkretny odgłos z gry](#probka)
- [10. Chcę przywrócić głośniki i mikrofon po grze](#powrot)
- [11. Szukam rozwiązania problemu](#pomoc)

> **Jeśli po włączeniu kabla nagle zniknął dźwięk**, wybierz w radarze **Przywróć urządzenia** lub **Zatrzymaj**. Jeśli nadal jest cicho, [przywróć wcześniejsze wyjście w Windows i w grze](#powrot).

<a id="start" name="start"></a>

## 1. Pierwsze uruchomienie bez wirtualnego kabla

1. Wejdź na stronę [najnowszego wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest). W sekcji **Assets** pobierz **Radar-Dzwiekow-360-win-x64.zip**. Pliki „Source code” są dla programistów.
2. Kliknij archiwum prawym przyciskiem, wybierz **Wyodrębnij wszystkie** i otwórz rozpakowany folder. Uruchom **`AudioDirectionRadar.exe`**. Pozostałe pliki zostaw obok programu. Środowisko .NET jest w paczce.
3. Przeczytaj komunikat **Zanim zagrasz online**. Przed grą sieciową sprawdź zasady gry, serwera i turnieju. Jeśli dopuszczają taką pomoc, możesz używać nakładki podczas rozgrywki. Przycisk **Rozumiem** zamyka komunikat.
4. Włącz grę i przejdź do samouczka albo spokojnego miejsca, w którym jest stałe źródło dźwięku, np. wodospad. Pozostaw włączone efekty dźwiękowe w grze. W razie potrzeby ścisz muzykę osobno.
5. W radarze w polu **Źródło dźwięku** wybierz **Domyślne urządzenie Windows**, jeśli gra korzysta z domyślnego wyjścia. Jeśli w grze wybrano konkretne słuchawki, wskaż te same słuchawki. Pozostaw wyłączony **Odsłuch przestrzenny na słuchawkach**.
6. Nasłuch zwykle rusza sam. Gdy jest zatrzymany, wybierz **Uruchom**. Sprawdź nazwę urządzenia i format w nagłówku. W sekcji **Diagnostyka i poziomy kanałów** szukaj zmieniających się wartości.
7. Jeśli koło jest ukryte, wybierz **Pokaż radar**. Obróć kamerę powoli w obie strony. Obserwuj, czy podświetlenie przesuwa się wraz ze zmianą kierunku dźwięku.

**Nasłuch** oznacza, że radar odbiera dźwięk z wyjścia Windows i rysuje wskazania. **Odsłuch** przekazuje ten dźwięk dodatkowo na inne urządzenie, np. z wirtualnego kabla na słuchawki. Możesz korzystać wyłącznie ze wskazań wizualnych.

**Ukryj radar** chowa koło i pozostawia nasłuch włączony. **Zatrzymaj** kończy nasłuch, pomiar kanałów i dodatkowy odsłuch. Jeśli korzystasz z kabla, zobacz też [jak wrócić do wcześniejszego wyjścia](#powrot).

<a id="odczyt" name="odczyt"></a>

## 2. Jak odczytać kierunek

Środek koła odpowiada słuchaczowi w grze. Orientacja zależy od tego, jak gra obraca dźwięk względem kamery lub postaci. Wyobraź sobie tarczę zegara.

| Miejsce na kole | Kierunek przy dźwięku przestrzennym |
| --- | --- |
| Na górze, godzina 12 | Przed Tobą, 0° |
| Po prawej, godzina 3, litera P | Z prawej, 90° |
| Na dole, godzina 6 | Za Tobą, 180° |
| Po lewej, godzina 9, litera L | Z lewej, 270° |

![W stereo lewy sektor jest aktywny. Różowy punkt przy literze L wskazuje dopasowanie próbki po lewej.](obrazy/stereo.png)

**Stereo** przekazuje lewą i prawą stronę. Przy podobnym poziomie obu kanałów możesz zobaczyć wskazanie pośrodku. Dźwięk dokładnie z przodu i z tyłu może wyglądać tak samo. Obróć kamerę i obserwuj zmianę stron.

![W trybie 7.1 aktywne są sektory z przodu po lewej, z prawej i z tyłu po prawej. Najsilniejszy jest prawy sektor.](obrazy/radar-71.png)

**5.1** dodaje środek z przodu i parę głośników bocznych albo tylnych, zależnie od konfiguracji. **7.1** ma osobne kanały boczne i tylne. Kanał basowy LFE nie wyznacza kierunku. W innych układach traktuj oznaczenia orientacyjnie.

Długość i kolor sektora pokazują siłę sygnału. Głośny odległy silnik może dać większe wskazanie niż ciche kroki tuż obok. Różowy punkt z napisem **Cel** oznacza [podobieństwo do próbki](#probka). Radar nie ustala tożsamości postaci ani jej pozycji na mapie.

**Przykład w grze zespołowej.** Poproś drugą osobę, żeby w trybie treningowym obeszła Twoją postać. Obserwuj kroki przy nieruchomej kamerze. Jeśli później zobaczysz silny sygnał za sobą, możesz obrócić kamerę i sprawdzić, czy zbliża się gracz, pojazd lub inne zagrożenie.

<a id="windows" name="windows"></a>

## 3. Zmiana źródła dźwięku w Windows

Najważniejsza zasada brzmi **wyjście gry i źródło radaru muszą wskazywać to samo urządzenie**. Wybranie urządzenia w samym polu **Źródło dźwięku** określa, czego radar słucha. Aby przesłać grę gdzie indziej, zmień też wyjście gry lub Windows.

Przed zmianami zapisz nazwę bieżących słuchawek, głośników i mikrofonu. Jeśli używasz osobnego zestawu do rozmów, zapisz również jego nazwę.

### Zmiana wyjścia dla całego komputera

**Windows 11**

1. Naciśnij **Win + I** i otwórz **System → Dźwięk**.
2. W sekcji **Wyjście** rozwiń w razie potrzeby listę urządzeń do odtwarzania.
3. Wybierz słuchawki, głośniki lub **CABLE Input (VB-Audio Virtual Cable)**. Możesz też kliknąć ikonę głośnika na pasku zadań i przycisk wyboru wyjścia obok suwaka głośności.

**Windows 10**

1. Naciśnij **Win + I** i otwórz **System → Dźwięk**.
2. W sekcji **Wyjście** rozwiń **Wybierz urządzenie wyjściowe** i wskaż właściwe urządzenie.
3. Możesz też kliknąć ikonę głośnika na pasku zadań, rozwinąć nazwę bieżącego wyjścia i wybrać inne.

W obu systemach pozycja **Domyślne urządzenie Windows** w radarze podąża za wyjściem systemowym. Wybór urządzenia po nazwie przypina je na stałe, także gdy jest obecnie domyślne. Po podłączeniu słuchawek lub instalacji sterownika kliknij **Odśwież**. Podczas nasłuchu zmiana źródła w radarze od razu otwiera nowy strumień.

### Zmiana wyjścia tylko dla gry

To wygodny wariant, jeśli chcesz zostawić komunikator, muzykę i powiadomienia na słuchawkach. Najpierw uruchom grę i przejdź do miejsca, w którym emituje dźwięk. Jeśli ma własne ustawienie **Urządzenie wyjściowe** lub **Output device**, możesz wybrać wyjście bezpośrednio w grze. Aby skutecznie sterować nim z Windows, w samej grze wybierz ustawienie systemowe lub domyślne.

| System | Jak wybrać wyjście dla gry |
| --- | --- |
| Windows 11 | **Win + I → System → Dźwięk → Mikser głośności**. W sekcji **Aplikacje** rozwiń wiersz gry i zmień **Urządzenie wyjściowe**. |
| Windows 10 | **Win + I → System → Dźwięk → Zaawansowane opcje dźwięku → Preferencje głośności i urządzeń aplikacji**. W wierszu gry zmień **Wyjście**. |

1. Ustaw wybrane wyjście, np. **CABLE Input** dla gry. Pozostaw **Wejście** bez zmian.
2. Jeśli gry nie ma na liście, odtwórz dźwięk w samej grze i ponownie otwórz mikser. Wybierz proces gry, jeśli program uruchamiający ma oddzielny wpis.
3. W radarze wybierz po nazwie to samo wyjście. Gdy gra wciąż korzysta z poprzedniego, zamknij ją i uruchom ponownie.
4. Aby cofnąć przypisanie, w tym samym wierszu wybierz **Domyślne** lub poprzednie urządzenie. Windows może pamiętać wybór dla gry także po ponownym uruchomieniu komputera.

### Klasyczny panel i mikrofon

Naciśnij **Win + R**, wpisz `mmsys.cpl` i zatwierdź klawiszem **Enter**. W karcie **Odtwarzanie** widać wyjścia, a w **Nagrywanie** wejścia, w tym mikrofony. W menu pod prawym przyciskiem można oddzielnie ustawić urządzenie domyślne i domyślne urządzenie komunikacyjne. Przy zwykłej zmianie dźwięku gry wystarczy zmienić odtwarzanie.

Nazwy niektórych opcji różnią się między wersjami Windows. Dodatkowe wskazówki znajdziesz w pomocy Microsoft dotyczącej [wyjścia dla aplikacji](https://support.microsoft.com/pl-pl/windows/hardware/audio/fix-app-audio-not-working-while-system-sounds-work-in-windows) oraz [głośników i słuchawek](https://support.microsoft.com/pl-pl/windows/hardware/audio/fix-audio-issues-when-no-sound-plays-from-speakers-or-headphones-in-windows).

<a id="kabel" name="kabel"></a>

## 4. Instalacja VB-CABLE

Jeśli używasz stereo i wystarczy Ci lewa oraz prawa strona, możesz pominąć instalację. Jeśli fizyczne wyjście ma już 5.1 lub 7.1, [skonfiguruj kanały bezpośrednio na nim](#kanaly). Wirtualny kabel przydaje się, gdy chcesz oddzielić grę od reszty systemu albo odebrać wielokanałowy sygnał z gry mimo słuchawek stereo.

### Dwa końce jednego kabla

| Nazwa w Windows | Gdzie ją znajdziesz | Do czego służy |
| --- | --- | --- |
| **CABLE Input** | Odtwarzanie, wyjście | Tu gra wysyła dźwięk. **To urządzenie wybierz jako źródło radaru.** |
| **CABLE Output** | Nagrywanie, wejście | Stąd inne aplikacje mogą odebrać dźwięk przesłany kablem. Przydaje się do opcjonalnego nasłuchiwania w Windows. |
| **Słuchawki lub głośniki** | Odtwarzanie, wyjście | Tu skieruj odsłuch, jeśli chcesz również słyszeć grę. |

Słowa „Input” i „Output” opisują kierunek względem wirtualnego kabla. Radar odczytuje to, co Windows **odtwarza**, dlatego wybiera się w nim **CABLE Input**. Pozostaw fizyczny mikrofon jako wejście w komunikatorze. Wybór **CABLE Output** w roli mikrofonu może przesłać rozmówcom dźwięk gry.

### Instalacja krok po kroku

1. Zapisz pracę i zamknij grę, komunikator oraz radar. Windows będzie wymagał ponownego uruchomienia.
2. Pobierz podstawowy pakiet **VB-CABLE Virtual Audio Device** dla Windows z [oficjalnej strony VB-Audio](https://vb-audio.com/Cable/). Możesz tam też przejść z radaru przez **Kreator konfiguracji 7.1 → Strona pobierania VB-CABLE**. Do opisanej konfiguracji wystarczy jeden kabel.
3. Kliknij pobrany plik ZIP prawym przyciskiem i wybierz **Wyodrębnij wszystkie**. Otwórz rozpakowany katalog.
4. Znajdź instalator dla Windows x64, np. `VBCABLE_Setup_x64.exe`. Kliknij prawym przyciskiem i wybierz **Uruchom jako administrator**. Uprawnienia są potrzebne do instalacji sterownika.
5. W instalatorze wybierz **Install Driver** i postępuj zgodnie z komunikatami. Jeśli dostępne jest tylko **Remove Driver**, sterownik może już być zainstalowany. Najpierw sprawdź listę urządzeń.
6. Uruchom komputer ponownie zgodnie z [instrukcją producenta](https://shop.vb-audio.com/en/win-apps/11-vb-cable.html). Wpisz `mmsys.cpl` w oknie **Win + R**. Sprawdź obecność **CABLE Input** w **Odtwarzaniu** i **CABLE Output** w **Nagrywaniu**.
7. Sprawdź, czy domyślnym wejściem jest nadal Twój mikrofon. Uruchom radar i kliknij **Odśwież** lub **Sprawdź ponownie** w kreatorze.

Sterownik VB-CABLE jest oddzielnym produktem VB-Audio. Paczka radaru go nie zawiera. Wirtualny kabel sam nie dodaje tylnych kanałów do nagrania stereo.

<a id="trasa" name="trasa"></a>

## 5. Jak skierować dźwięk na kabel

**Wybierz jeden z dwóch wariantów.** Po przełączeniu na kabel gra może zamilknąć w słuchawkach, choć radar już odbiera sygnał. Jeśli chcesz też słyszeć grę, włącz [odsłuch na fizycznym wyjściu](#odsluch).

### Wariant A — tylko gra, rozmowy zostają na słuchawkach

1. W Windows pozostaw fizyczne słuchawki lub głośniki jako wyjście domyślne. W radarze pozostaw wyłączone automatyczne przełączanie na VB-CABLE.
2. W grze lub w [mikserze Windows](#windows) wybierz **CABLE Input** jako wyjście tylko dla gry.
3. W panelu **Źródło dźwięku** radaru wybierz wprost **CABLE Input (VB-Audio Virtual Cable)**. W tym wariancie pomiń przycisk zmiany wyjścia systemowego w kreatorze.
4. Wybierz **Uruchom**, jeśli nasłuch jest zatrzymany. Sprawdź, czy poziomy zmieniają się podczas gry i opadają, gdy gra milknie.
5. W razie potrzeby [skonfiguruj kanały i odsłuch](#kanaly). Po grze pamiętaj o ręcznym cofnięciu przypisania w mikserze lub grze.

### Wariant B — tymczasowe przełączenie całego Windows w kreatorze

1. Wyjście w grze i jej wierszu w mikserze ustaw na **Domyślne**. W radarze wybierz **Kreator konfiguracji 7.1**.
2. Kliknij **Sprawdź ponownie**. Jeśli masz kilka wirtualnych kabli, wybierz ten, którego chcesz użyć.
3. Wybierz **Ustaw kabel jako wyjście i uruchom nasłuch**. Zmiana obejmuje domyślne wyjścia systemu, multimediów i rozmów. Aplikacje z własnym przypisaniem mogą nadal odtwarzać na innym urządzeniu.
4. W nagłówku sprawdź, czy aktywnym źródłem jest właściwy kabel. Przejdź do [ustawień 7.1 i odsłuchu](#kanaly).
5. **Zamknij** zamyka sam kreator. Jeśli chcesz od razu zakończyć przełączenie, kliknij **Przywróć urządzenia**.

![Kreator konfiguracji 7.1 przed zmianą wyjścia. Widać wybór CABLE Input, przycisk przełączenia, ustawienia odsłuchu oraz test kanałów.](obrazy/kreator-71.png)

### Automatyczne przełączanie przy każdym uruchomieniu nasłuchu

Gdy ręczna konfiguracja już działa, możesz w **Ustawieniach → Urządzenia Windows** zaznaczyć **Przełącz domyślne wyjście na VB-CABLE na czas nasłuchu** i wybrać **Zapisz**. Automatyka działa dla źródła **Domyślne urządzenie Windows**. Przypięcie konkretnego źródła ją pomija.

- Zostaw wyłączoną opcję **Przełącz także domyślny mikrofon na VB-CABLE**, jeśli rozmawiasz przez mikrofon. Jej włączenie może udostępnić dźwięk komputera innym osobom.
- Domyślnie program pamięta oddzielne urządzenia systemowe, multimedialne i komunikacyjne. Opcja **Po zatrzymaniu ustaw jedno wyjście dla wszystkich ról** pozwala celowo zastąpić je jednym urządzeniem. Analogiczny wybór dotyczy mikrofonu.
- Jeżeli po ponownym uruchomieniu nasłuchu nie chcesz już przełączać wyjścia, wyłącz automatykę i zapisz ustawienia.

<a id="kanaly" name="kanaly"></a>

## 6. Dźwięk 5.1 lub 7.1 i słuchawki

### Konfiguracja głośników w Windows i w grze

1. Otwórz **Panel dźwięku** w kreatorze albo naciśnij **Win + R**, wpisz `mmsys.cpl` i naciśnij **Enter**.
2. W karcie **Odtwarzanie** zaznacz **CABLE Input** lub fizyczne wyjście wielokanałowe, które odbiera dźwięk gry. Kliknij **Konfiguruj**.
3. Wybierz **7.1**, jeśli jest dostępne. W kreatorze Windows zaznacz obsługiwane głośniki boczne i tylne, przejdź dalej i zatwierdź. Przy zestawie fizycznym podaj rzeczywisty układ głośników. Jeżeli urządzenie ma tylko 5.1, wybierz ten układ.
4. Gdy **Konfiguruj** jest niedostępne, sprawdź **Właściwości → Zaawansowane → Format domyślny**. Jeśli sterownik oferuje 8 kanałów, możesz wybrać np. 8 kanałów przy 48 kHz. Sama zmiana częstotliwości nie zwiększa liczby kanałów. Jeśli dostępne są tylko 2 kanały, pozostań przy stereo lub wybierz inne wyjście.
5. Jeśli efekt przestrzenny Windows lub oprogramowanie słuchawek łączy kanały do stereo przed analizą, wyłącz ten efekt na analizowanym wyjściu. Właściwe opcje znajdziesz m.in. we **Właściwościach → Dźwięk przestrzenny**. Zapisz wcześniej dotychczasowe ustawienia, aby móc je odtworzyć.
6. W grze wybierz **7.1**, **5.1**, **Głośniki** lub **Kino domowe** stosownie do konfiguracji. Tryb słuchawkowy z wirtualizacją może generować gotowy miks stereo. Jeśli gra korzysta z ustawień Windows tylko przy starcie, uruchom ją ponownie.
7. W kreatorze radaru kliknij **Połącz ponownie**. W panelu głównym możesz także zatrzymać i ponownie uruchomić zwykły nasłuch, pamiętając, że zatrzymanie cofa tymczasową zmianę wyjścia. Sprawdź w nagłówku format **7.1** lub **5.1** i wykonaj [pomiar kanałów](#pomiar).

<a id="odsluch" name="odsluch"></a>

### Odsłuch na słuchawkach przez radar

Przykładowa droga dźwięku to **gra → CABLE Input → radar → fizyczne słuchawki**. Na ekranie widzisz kierunki z oryginalnych kanałów. W słuchawkach dostajesz sygnał dostosowany do dwóch uszu.

1. Podłącz słuchawki. W panelu głównym rozwiń **Wyjście słuchawkowe** i wybierz je po nazwie. Źródłem analizy pozostaje **CABLE Input**. Wyjście odsłuchu musi być inne niż źródło.
2. Włącz **Odsłuch przestrzenny na słuchawkach**. W kreatorze ta sama funkcja nazywa się **Włącz odsłuch na słuchawkach**.
3. Odczytaj status odsłuchu i nazwę wyjścia. Zacznij od niskiej głośności słuchawek. Jeśli zmienisz zestaw słuchawkowy, odśwież listę i wybierz nowe wyjście.
4. Jeśli zależy Ci wyłącznie na wizualizacji, pozostaw odsłuch wyłączony. Gra musi nadal przesyłać dźwięk na analizowane urządzenie.

Dodatkowy odsłuch wprowadza opóźnienie. Program prosi o bufor wyjściowy 50 ms. Rzeczywiste opóźnienie zależy również od sterownika, sprzętu i przetwarzania. Przy bezpośrednim odtwarzaniu na fizycznym wyjściu sam radar nie dodaje kolejnego etapu do toru odsłuchowego.

### Alternatywny odsłuch przez Windows

Jeśli wolisz użyć przekazywania systemowego, wyłącz dodatkowy odsłuch w radarze. Naciśnij **Win + R** i otwórz `mmsys.cpl`. Przejdź do **Nagrywanie → CABLE Output → Właściwości → Nasłuchiwanie**. Jeśli sterownik udostępnia tę opcję, zaznacz **Nasłuchuj tego urządzenia**, wybierz konkretne fizyczne słuchawki jako urządzenie odtwarzania i kliknij **Zastosuj**. Nie kieruj sygnału z powrotem na ten sam kabel.

Używaj tylko jednej metody odsłuchu naraz, aby uniknąć echa. Ustawienie systemowe pozostaje aktywne po zamknięciu programu. Aby je wyłączyć, odznacz to samo pole i zastosuj zmianę.

<a id="pomiar" name="pomiar"></a>

## 7. Jak wzrokowo sprawdzić kanały

Informacja **8 kanałów** w nagłówku mówi, ile kanałów udostępnia urządzenie. Gra może nadal wysyłać tylko dwa różne sygnały. Do rozpoznania kierunków potrzeba osobnych dźwięków w odpowiednich kanałach.

1. Włącz nasłuch i rozwiń **Diagnostyka i poziomy kanałów**. Wartość **RMS** opisuje średni poziom sygnału po filtracji, a **Szczyt** pokazuje jego najwyższy poziom w analizowanym bloku.
2. Otwórz **Win + R → `mmsys.cpl` → Odtwarzanie**, zaznacz badane wyjście i wybierz **Konfiguruj**. Uruchom test głośników. Jeżeli okno pozwala klikać poszczególne głośniki, klikaj je po kolei i porównuj podświetlane kierunki z pozycjami na kole.
3. Podczas sekwencji wybierz w sekcji **Test kanałów** przycisk **Sprawdź kanały**. Pomiar obejmuje 8 sekund odebranych próbek. Jeśli danych jest za mało, zakończy się po 15 sekundach. Możesz go przerwać.
4. Przeczytaj wynik. Gdy brakuje któregoś kierunku, powtórz próbę z sygnałem w tej części koła. Kanał basowy LFE może pozostać cichy. Zmiana urządzenia unieważnia poprzedni wynik.
5. Powtórz pomiar w grze, w scenie z dźwiękami po bokach i z tyłu. Jeżeli test Windows daje wyraźnie różne kierunki, a gra pokazuje tylko lewo i prawo, sprawdź ustawienia dźwięku gry.

Pomiar sprawdza aktywność i podobieństwo sygnałów między kanałami. Do potwierdzenia pełnego układu potrzeba aktywności wszystkich kierunków bez silnego powielenia sygnału. Cicha scena albo zbyt krótki fragment sekwencji mogą dać niepełny wynik mimo poprawnej konfiguracji.

<a id="nakladka" name="nakladka"></a>

## 8. Wygląd, położenie i czułość

![Ustawienia radaru. U góry suwaki rozmiaru i krycia, niżej blokada, przekazywanie kliknięć i opcje wyświetlania. Na dole przyciski Anuluj i Zapisz.](obrazy/ustawienia.png)

1. Otwórz **Ustawienia → Wygląd i położenie**. Wyłącz **Zablokuj położenie i rozmiar** oraz **Przekazuj kliknięcia do okna pod radarem**. Kliknij **Zapisz**.
2. Przeciągnij koło w wolny róg ekranu, tak aby nie zasłaniało napisów, mapy ani paska zdrowia. Przeciągnij dolny prawy róg, aby zmienić rozmiar. Program zapamiętuje położenie po zwolnieniu przycisku myszy.
3. Ustaw **Krycie** tak, aby sektory były czytelne na jasnym i ciemnym tle. Jeśli potrzebujesz bardziej widocznych opisów, zwiększ rozmiar radaru. Od 420 px możesz włączyć poziomy RMS.
4. Włącz **Zawsze na wierzchu**. Po ustawieniu położenia możesz włączyć przekazywanie kliknięć, żeby klikać elementy gry pod kołem. Do kolejnego przesunięcia trzeba tę opcję wyłączyć.

### Dostosowanie do konkretnej gry

- Jeśli trudno dostrzec ciche kroki, zwiększ stopniowo **Czułość** lub zmniejsz **Kontrast cichych dźwięków**. Wartość kontrastu 1 wyłącza korekcję.
- Jeśli koło świeci stale od tła, ścisz muzykę w grze albo ostrożnie podnieś **Próg odcięcia szumu** w **Zaawansowanych filtrach dźwięku**. Zbyt wysoki próg ukryje też część kroków.
- Jeśli wskazania między głośnikami przeskakują, spróbuj opcji **Wygładzaj kierunek między głośnikami w obrębie strefy**. W stereo nadal dostępne są tylko dwie strony.
- **Szybkość narastania** i **Szybkość wygaszania** wpływają na reakcję sektorów. Granice pasma ograniczają częstotliwości analizowane przez radar. Filtr nie zmienia dźwięku odtwarzanego w słuchawkach.

Zmieniaj po jednej opcji i porównuj tę samą scenę. W oknie ustawień **Zapisz** zatwierdza zmiany. **Anuluj**, **Esc** i zamknięcie krzyżykiem odrzucają szkic. **Przywróć domyślne** po zapisaniu resetuje cały profil programu, także wybór urządzeń i próbki. W panelu głównym wybory są zapisywane od razu.

<a id="probka" name="probka"></a>

## 9. Wyróżnianie wybranego dźwięku

Możesz wyróżnić np. powtarzalny sygnał alarmowy. Najlepiej sprawdza się krótka próbka bez rozmów i muzyki w tle, w której szukany dźwięk zaczyna się od razu.

1. Przygotuj własny plik WAV lub MP3, którego możesz użyć. W sekcji **Wykrywanie dźwięku** wybierz **Wczytaj WAV lub MP3**.
2. Po wczytaniu próbki program włącza **Wykrywaj próbkę**. Najpierw zostaw wyłączone **Pokazuj tylko cel**, żeby widzieć także zwykłe sektory.
3. Wróć do sceny z tym dźwiękiem. Szukaj różowego znacznika **Cel**. Zapis **Cel 91%** oznacza podobieństwo do próbki. Nie daje 91% pewności, że w tym miejscu znajduje się konkretna postać.
4. Zacznij od domyślnego **Progu podobieństwa** 62%. Jeśli znacznik pojawia się przy innych dźwiękach, podnieś próg. Jeśli pomija szukany dźwięk, obniż go stopniowo lub wybierz wyraźniejszą próbkę.
5. **Czas wyświetlania celu** domyślnie wynosi 2 sekundy. Wydłuż go, jeśli potrzebujesz więcej czasu na zauważenie sygnału. Pamiętaj, że przez ten czas źródło może się przemieścić.
6. **Pokazuj tylko cel** ukrywa pozostałe sektory. Wymaga gotowej próbki i aktywnego wykrywania. Aby wrócić do pełnego obrazu, odznacz tę opcję. **Usuń próbkę** wyłącza korzystanie z wzorca w radarze.

W scenach z wieloma nakładającymi się odgłosami możliwe są pominięcia i fałszywe trafienia. Korzystaj również z napisów, wskazówek wizualnych gry i komunikacji z zespołem.

<a id="powrot" name="powrot"></a>

## 10. Powrót do zwykłego dźwięku i mikrofonu

### Jeśli wyjście przełączył radar

Wybierz **Przywróć urządzenia**, aby wrócić do wcześniejszego wyjścia i ponownie uruchomić nasłuch. Jeśli kończysz grę, użyj **Zatrzymaj** lub zamknij program w zwykły sposób. Radar próbuje przywrócić urządzenia zmienione podczas sesji. Samo ukrycie koła lub zamknięcie kreatora pozostawia sesję aktywną.

### Jeśli wyjście zmieniono ręcznie albo komputer się zrestartował

1. Jeśli korzystasz z automatyki radaru, wyłącz ją w ustawieniach i zapisz zmiany. Zatrzymaj nasłuch.
2. W **Ustawieniach Windows → System → Dźwięk → Wyjście** wybierz wcześniejsze słuchawki lub głośniki.
3. W **Mikserze głośności** lub preferencjach aplikacji przywróć grze poprzednie wyjście lub **Domyślne**. Sprawdź również wybór wewnątrz gry i uruchom ją ponownie.
4. Otwórz `mmsys.cpl`. W **Odtwarzaniu** sprawdź zwykłe urządzenie domyślne i urządzenie komunikacyjne. W **Nagrywaniu** przywróć fizyczny mikrofon, również dla rozmów. W komunikatorze sprawdź oba urządzenia osobno.
5. Jeśli włączono przekazywanie przez Windows, otwórz **Nagrywanie → CABLE Output → Właściwości → Nasłuchiwanie**, odznacz **Nasłuchuj tego urządzenia** i kliknij **Zastosuj**.
6. Przywróć zmienione ręcznie ustawienia głośników i efektów przestrzennych. W radarze wybierz **Domyślne urządzenie Windows** lub używane słuchawki.

Automatyczne przywracanie dotyczy zmian dokonanych przez program. Przypisanie wyjścia grze, format głośników i przekazywanie ustawione ręcznie w Windows wymagają osobnego cofnięcia.

### Aktualizacja lub usunięcie programu

Zamknij program po przywróceniu urządzeń. Nowe wydanie rozpakuj do oddzielnego folderu. Profil jest przechowywany lokalnie w `%AppData%\AudioDirectionRadar\settings.json` i może zawierać ścieżkę do wybranej próbki. Nie publikuj go w zgłoszeniach.

Aby usunąć przenośną wersję radaru, usuń jej rozpakowany folder. Sterownik VB-CABLE pozostaje zainstalowany osobno. Jeżeli inne aplikacje go nie potrzebują, najpierw przełącz je na fizyczne urządzenia, następnie uruchom instalator VB-CABLE jako administrator, wybierz **Remove Driver** i ponownie uruchom komputer zgodnie z [zaleceniami VB-Audio](https://vb-audio.com/Cable/).

<a id="pomoc" name="pomoc"></a>

## 11. Najczęstsze problemy

| Co widzisz lub słyszysz | Co zrobić |
| --- | --- |
| Koło się nie pojawia | Wybierz **Pokaż radar**, włącz **Zawsze na wierzchu** i spróbuj trybu okna bez ramek w grze. |
| Koło jest puste mimo dźwięku w grze | Porównaj wyjście gry i źródło radaru. Wyłącz **Pokazuj tylko cel**. Sprawdź poziomy w diagnostyce, wyciszenie gry oraz próg odcięcia szumu. |
| Gra zamilkła po wyborze CABLE Input | [Włącz odsłuch na fizycznych słuchawkach](#odsluch) albo [przywróć poprzednie wyjście](#powrot). |
| Słychać echo lub podwójny dźwięk | Pozostaw tylko jeden odsłuch. Sprawdź pole **Nasłuchuj tego urządzenia** w Windows i opcję odsłuchu w radarze. |
| Rozmówcy słyszą grę | W Windows i komunikatorze wybierz swój fizyczny mikrofon. Wyłącz przełączanie mikrofonu na VB-CABLE w radarze. |
| Radar reaguje na rozmowy lub przeglądarkę | [Skieruj tylko grę na kabel](#trasa), a pozostałe aplikacje pozostaw na fizycznym wyjściu. |
| Brakuje CABLE Input | Po instalacji uruchom ponownie Windows. W **Odtwarzaniu** kliknij prawym przyciskiem puste miejsce, pokaż wyłączone urządzenia i sprawdź, czy kabel jest włączony. W radarze kliknij **Odśwież**. |
| Po zmianie słuchawek radar nadal pokazuje stare urządzenie | Odśwież listę i zmień przypięte źródło lub wybierz **Domyślne urządzenie Windows**. Sprawdź też **Wyjście słuchawkowe**. |
| Widać 7.1, ale aktywne są tylko dwie strony | [Sprawdź kanały](#pomiar) w Windows i grze. Źródłem może być gotowy miks stereo. Ustawienia dźwięku mono łączą strony. Jeśli potrzebujesz mono, zachowaj tę funkcję i uwzględnij ograniczenie kierunków. |
| Nie da się przesunąć koła | Wyłącz blokadę położenia i przekazywanie kliknięć, zapisz ustawienia, a potem przeciągnij koło. |
| Wskaźnik reaguje z opóźnieniem | Porównaj działanie z bezpośrednim wyjściem i bez dodatkowego odsłuchu. W diagnostyce **Długość bloku** oznacza czas odebranych próbek. Całkowite opóźnienie obejmuje też inne etapy. |

Jeśli problem pozostaje, [utwórz zgłoszenie na GitHubie](https://github.com/michalmaciak89/radar-dzwiekow-360/issues). Podaj wersję programu, wersję Windows, format z nagłówka i kroki potrzebne do odtworzenia problemu. Zasłoń prywatne nazwy, ścieżki i treść rozmów na zrzutach ekranu.
