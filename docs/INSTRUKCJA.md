# Sound Radar 360 · Radar Dźwięków 360

[English setup guide](../README.en.md) · [Strona projektu](../README.md#polski)

**Wirtualne 7.1 na zwykłych słuchawkach**

W grze korzystającej z dźwięku 7.1 radar pokazuje na ekranie, czy kroki dobiegają z przodu, z boku czy zza pleców. Zwykłe słuchawki wystarczą do odsłuchu przestrzennego. Jeśli polegasz wyłącznie na obrazie, możesz przejść całą konfigurację i sprawdzić kierunki wzrokowo.

Program dla Windows 10 i 11 x64 powstał z myślą o graczach z trudnościami ze słuchem. To część większego projektu platformy [Piraaci.pl](https://piraaci.pl/), która pomaga osobom z niepełnosprawnościami pokonywać bariery we wspólnej grze.

## Wybierz, od czego chcesz zacząć

- [1. Pierwsze uruchomienie i pięć kroków konfiguracji 7.1](#start)
- [2. Chcę zrozumieć wskazania radaru](#odczyt)
- [3. Chcę zmienić wyjście dźwięku w Windows 11 lub 10](#windows)
- [4. Chcę zainstalować VB-CABLE](#kabel)
- [5. Chcę przesłać na kabel samą grę albo dźwięk całego systemu](#trasa)
- [6. Chcę ustawić 7.1 w Windows i włączyć odsłuch na słuchawkach](#kanaly)
- [7. Chcę wzrokowo sprawdzić, czy działają tylne kanały](#pomiar)
- [8. Chcę zmienić położenie, wygląd i czułość radaru](#nakladka)
- [9. Chcę wyróżnić konkretny odgłos z gry](#probka)
- [10. Chcę przywrócić głośniki i mikrofon po grze](#powrot)
- [11. Szukam rozwiązania problemu](#pomoc)

> **Jeśli po włączeniu kabla nagle zniknął dźwięk**, wybierz w radarze **Przywróć urządzenia** lub **Zatrzymaj**. Jeśli nadal jest cicho, [przywróć wcześniejsze wyjście w Windows i w grze](#powrot).

<a id="start" name="start"></a>

## 1. Pierwsze uruchomienie i kreator 7.1

1. Na stronie [najnowszego wydania](https://github.com/michalmaciak89/radar-dzwiekow-360/releases/latest) znajdź sekcję **Assets** i pobierz **Radar-Dzwiekow-360-win-x64.zip**. Archiwa „Source code” zawierają kod dla programistów.
2. Kliknij plik ZIP prawym przyciskiem, wybierz **Wyodrębnij wszystkie** i otwórz rozpakowany folder. Uruchom **`AudioDirectionRadar.exe`**. Paczka zawiera środowisko .NET. Zostaw pozostałe pliki obok programu. Instrukcje otworzysz bez internetu w przeglądarce. Wybierz **INSTRUKCJA.html** po polsku lub **GUIDE.html** po angielsku.
3. Na pytanie **Chcesz włączyć 7.1 na zwykłych słuchawkach?** wybierz **Skonfiguruj 7.1**. Samo otwarcie kreatora nie zmienia domyślnego wyjścia Windows. Jeśli wybierzesz **Pomiń**, propozycja nie będzie wracać przy każdym uruchomieniu. Otworzysz ją ponownie przyciskiem **Kreator konfiguracji 7.1**.

### Przejdź przez pięć kroków

1. **Sprawdź lub zainstaluj VB-CABLE.** Jeżeli radar wykryje kabel, przejdzie prosto do kroku 2. W przeciwnym razie kliknij **Strona pobierania VB-CABLE** i [zainstaluj sterownik](#kabel). Przycisk **Wznów po restarcie** zapisuje etap i zamyka kreator. Samodzielnie uruchom ponownie Windows i otwórz radar. Program sprawdzi, czy kabel jest już dostępny.
2. **Ustaw 7.1 w Windows.** Wybierz na liście **CABLE Input**. Jeśli widzisz komunikat **Windows udostępnia układ 7.1**, kliknij **Dalej**. W przeciwnym razie otwórz **Panel dźwięku**, [skonfiguruj 7.1](#kanaly), wróć i kliknij **Sprawdź ponownie**. Kreator wymaga pełnego układu z kanałem centralnym, basowym, oboma bokami i tyłem.
3. **Skieruj dźwięk gry na kabel.** W grze wybierz tryb 7.1, a następnie [wybierz sposób przekazywania dźwięku](#trasa). W dolnej części okna sprawdź nazwę aktywnego źródła i format. Gdy radar połączy się z wyjściem 7.1, kliknij **Dalej**. Komunikat **Teraz · Brak sygnału** oznacza, że w tej chwili radar nie wykrywa dźwięku. Możesz skonfigurować słuchawki, zanim włączysz grę.
4. **Wybierz słuchawki.** Wskaż fizyczne słuchawki i zaznacz **Włącz odsłuch na słuchawkach**. Jeśli chcesz korzystać tylko z obrazu, wybierz **Dalej bez odsłuchu**. [Szczegóły odsłuchu](#odsluch).
5. **Sprawdź kierunki dźwięku.** Uruchom test głośników w Windows i kliknij **Sprawdź kanały**. [Odczytaj wynik](#pomiar) i powtórz próbę w grze. Przycisk **Przejdź do radaru** pokazuje nakładkę, również jeśli wcześniej była ukryta. Podczas pomiaru poczekaj na wynik albo kliknij **Przerwij test**. Pomiar możesz też wykonać później w panelu głównym.

### Gdy masz już wyjście wielokanałowe

Możesz pominąć instalację kabla. W **Źródle dźwięku** w panelu głównym wybierz urządzenie, na które gra wysyła dźwięk. Wybierz **Uruchom**, jeśli nasłuch jest zatrzymany. Otwórz ponownie kreator i wybierz **Sprawdź kanały obecnego źródła** lub skorzystaj z sekcji **Test kanałów** w panelu głównym.

### Przed wejściem do gry

- Przeczytaj komunikat **Zanim zagrasz online** i sprawdź zasady gry, serwera i turnieju. **Rozumiem** zamyka komunikat.
- Pozostaw włączone efekty dźwiękowe w grze. Obróć kamerę obok stałego źródła dźwięku, np. wodospadu. Obserwuj, jak zmienia się podświetlenie koła.
- **Nasłuch** oznacza, że radar odbiera dźwięk z wyjścia Windows i rysuje wskazania. **Odsłuch** przekazuje ten dźwięk na inne urządzenie, np. z wirtualnego kabla na słuchawki.
- **Ukryj radar** chowa koło i pozostawia nasłuch włączony. **Zatrzymaj** kończy nasłuch, pomiar i dodatkowy odsłuch. Zobacz, [jak wrócić do wcześniejszego wyjścia po grze](#powrot).

<a id="odczyt" name="odczyt"></a>

## 2. Jak odczytać kierunek

Środek koła odpowiada słuchaczowi w grze. Orientacja zależy od tego, jak gra obraca dźwięk względem kamery lub postaci. Wyobraź sobie tarczę zegara.

| Miejsce na kole | Kierunek przy dźwięku przestrzennym |
| --- | --- |
| Na górze, godzina 12 | Przed Tobą, 0° |
| Po prawej, godzina 3, litera P | Z prawej, 90° |
| Na dole, godzina 6 | Za Tobą, 180° |
| Po lewej, godzina 9, litera L | Z lewej, 270° |

![W trybie 7.1 aktywne są sektory z przodu po lewej, z prawej i z tyłu po prawej. Najsilniejszy jest prawy sektor.](obrazy/radar-71.png)

**W układzie 7.1** osobne kanały odpowiadają za przód, boki i tył. Kanał basowy LFE nie wyznacza kierunku. Wskazania zależą od rozdzielenia odgłosów przez grę. Jeśli sygnał ma tylko dwa kanały, można rozróżnić lewą i prawą stronę, a przód i tył mogą wyglądać tak samo.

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

VB-CABLE odbiera od gry osiem kanałów, zanim radar przygotuje odsłuch na zwykłych słuchawkach. Jeśli masz już fizyczne wyjście wielokanałowe, możesz [skonfigurować kanały bezpośrednio na nim](#kanaly).

### Dwa końce jednego kabla

| Nazwa w Windows | Gdzie ją znajdziesz | Do czego służy |
| --- | --- | --- |
| **CABLE Input** | Odtwarzanie, wyjście | Tu gra wysyła dźwięk. **To urządzenie wybierz jako źródło radaru.** |
| **CABLE Output** | Nagrywanie, wejście | Stąd inne aplikacje mogą odebrać dźwięk przesłany kablem. Przydaje się do opcjonalnego nasłuchiwania w Windows. |
| **Słuchawki lub głośniki** | Odtwarzanie, wyjście | Tu skieruj odsłuch, jeśli chcesz również słyszeć grę. |

Słowa „Input” i „Output” opisują kierunek względem wirtualnego kabla. Radar odczytuje to, co Windows **odtwarza**, dlatego wybiera się w nim **CABLE Input**. Pozostaw fizyczny mikrofon jako wejście w komunikatorze. Wybór **CABLE Output** w roli mikrofonu może przesłać rozmówcom dźwięk gry.

### Instalacja krok po kroku

![Krok 1 kreatora przy braku sterownika. Przycisk pobierania otwiera stronę VB-Audio. Na dole jest przycisk Wznów po restarcie.](obrazy/instalacja-vb-cable.png)

1. Zapisz pracę i zamknij grę oraz komunikator. Po instalacji trzeba będzie ponownie uruchomić Windows.
2. Pobierz podstawowy pakiet **VB-CABLE Virtual Audio Device** dla Windows z [oficjalnej strony VB-Audio](https://vb-audio.com/Cable/). Możesz tam też przejść z radaru przez **Kreator konfiguracji 7.1 → Skonfiguruj 7.1 → Strona pobierania VB-CABLE**. Do opisanej konfiguracji wystarczy jeden kabel.
3. Kliknij pobrany plik ZIP prawym przyciskiem i wybierz **Wyodrębnij wszystkie**. Otwórz rozpakowany katalog.
4. Znajdź instalator dla Windows x64, np. `VBCABLE_Setup_x64.exe`. Kliknij prawym przyciskiem i wybierz **Uruchom jako administrator**. Uprawnienia są potrzebne do instalacji sterownika.
5. W instalatorze wybierz **Install Driver** i postępuj zgodnie z komunikatami. Jeśli dostępne jest tylko **Remove Driver**, sterownik może już być zainstalowany. Najpierw sprawdź listę urządzeń.
6. Wybierz w kreatorze radaru **Wznów po restarcie**. Uruchom komputer ponownie zgodnie z [instrukcją producenta](https://shop.vb-audio.com/en/win-apps/11-vb-cable.html). Wpisz `mmsys.cpl` w oknie **Win + R**. Sprawdź obecność **CABLE Input** w **Odtwarzaniu** i **CABLE Output** w **Nagrywaniu**.
7. Sprawdź, czy domyślnym wejściem jest nadal Twój mikrofon. Otwórz radar. Jeżeli nadal widzisz etap instalacji, kliknij **Sprawdź ponownie**. Jeśli kabel został wykryty, przejdź do [formatu 7.1](#kanaly).

Sterownik VB-CABLE jest oddzielnym produktem VB-Audio. Paczka radaru go nie zawiera. Wirtualny kabel sam nie dodaje tylnych kanałów do nagrania stereo.

<a id="trasa" name="trasa"></a>

## 5. Jak skierować dźwięk na kabel

W kroku 3 kreatora wybierz **jeden z dwóch wariantów**. Najpierw [ustaw 7.1 w Windows i grze](#kanaly). Po przełączeniu na kabel gra może zamilknąć w słuchawkach, choć radar już odbiera sygnał. Odsłuch włączysz w kroku 4.

![Krok 3 kreatora. Wybrany kabel udostępnia osiem kanałów, ale gra jeszcze nie wysyła dźwięku. Przycisk Dalej jest aktywny.](obrazy/polaczenie-71.png)

### Wariant A — tylko gra, rozmowy zostają na słuchawkach

1. Pozostaw fizyczne słuchawki lub głośniki jako wyjście domyślne Windows. W radarze pozostaw wyłączone automatyczne przełączanie na VB-CABLE. Jeśli radar przełączył już cały komputer, najpierw kliknij **Przywróć urządzenia**.
2. Uruchom grę i przejdź do miejsca z aktywnym dźwiękiem. W ustawieniach gry lub przez przycisk **Mikser głośności** [wybierz wyjście tylko dla gry](#windows). Wskaż **CABLE Input**.
3. W kreatorze kliknij **Słuchaj gry z kabla**. Przycisk przypina radar do wybranego kabla. Przypisanie samej gry wykonujesz w punkcie 2.
4. Sprawdź, czy u dołu widać nazwę kabla, format 7.1 i **Jest sygnał**, gdy gra emituje dźwięk. Jeśli gra nadal używa poprzedniego wyjścia, uruchom ją ponownie.
5. Kliknij **Dalej** i [wybierz słuchawki](#odsluch). Po grze możesz cofnąć przypisanie w mikserze lub grze. W radarze w razie potrzeby wybierz **Domyślne urządzenie Windows**.

### Wariant B — tymczasowe przełączenie całego Windows

1. W grze i jej wierszu w mikserze ustaw wyjście **Domyślne**.
2. W kroku 3 wybierz **Ustaw kabel jako wyjście i uruchom nasłuch**. Zmiana obejmuje domyślne wyjścia systemu, multimediów i rozmów. Mikrofon pozostaje bez zmian. Aplikacje z własnym przypisaniem mogą nadal odtwarzać na innym urządzeniu.
3. W dolnej części okna sprawdź, czy aktywnym źródłem jest właściwy kabel. Kliknij **Dalej** i [wybierz słuchawki](#odsluch).
4. **Zamknij** zamyka sam kreator. Jeśli chcesz od razu zakończyć przełączenie, kliknij **Przywróć urządzenia**. Z kroku 4 lub 5 wrócisz wtedy do wyboru źródła w kroku 3. Po zakończeniu sesji przy następnym uruchomieniu możesz przełączyć kabel ponownie lub wcześniej włączyć automatykę.

### Automatyczne przełączanie przy każdym uruchomieniu nasłuchu

Gdy ręczna konfiguracja już działa, możesz w **Ustawieniach → Urządzenia Windows** zaznaczyć **Przełącz domyślne wyjście na VB-CABLE na czas nasłuchu** i wybrać **Zapisz**. Automatyka działa dla źródła **Domyślne urządzenie Windows**. Przypięcie konkretnego źródła ją pomija.

- Zostaw wyłączoną opcję **Przełącz także domyślny mikrofon na VB-CABLE**, jeśli rozmawiasz przez mikrofon. Jej włączenie może udostępnić dźwięk komputera innym osobom.
- Domyślnie program pamięta oddzielne urządzenia systemowe, multimedialne i komunikacyjne. Opcja **Po zatrzymaniu ustaw jedno wyjście dla wszystkich ról** pozwala celowo zastąpić je jednym urządzeniem. Analogiczny wybór dotyczy mikrofonu.
- Jeżeli po ponownym uruchomieniu nasłuchu nie chcesz już przełączać wyjścia, wyłącz automatykę i zapisz ustawienia.

<a id="kanaly" name="kanaly"></a>

## 6. Ustawienie 7.1 i odsłuch na zwykłych słuchawkach

### Konfiguracja głośników w Windows i w grze

1. W kroku 2 kreatora wybierz na liście odpowiedni kabel. Otwórz **Panel dźwięku** albo naciśnij **Win + R**, wpisz `mmsys.cpl` i naciśnij **Enter**.
2. W karcie **Odtwarzanie** zaznacz **CABLE Input** lub fizyczne wyjście wielokanałowe, które odbiera dźwięk gry. Kliknij **Konfiguruj**.
3. Wybierz **7.1**, jeśli jest dostępne. W kreatorze Windows zaznacz obsługiwane głośniki boczne i tylne, przejdź dalej i zatwierdź. Przy zestawie fizycznym podaj rzeczywisty układ głośników. Do przejścia przez kreator 7.1 wymagany jest układ z osobnymi bokami i tyłem. Jeśli masz tylko sprzęt 5.1, możesz skorzystać z niego bezpośrednio w panelu głównym.
4. Gdy **Konfiguruj** jest niedostępne, sprawdź **Właściwości → Zaawansowane → Format domyślny**. Jeśli sterownik oferuje 8 kanałów, możesz wybrać np. 8 kanałów przy 48 kHz. Sama zmiana częstotliwości nie zwiększa liczby kanałów. Jeśli dostępne są tylko 2 kanały, pozostań przy stereo lub wybierz inne wyjście.
5. Jeśli efekt przestrzenny Windows lub oprogramowanie słuchawek łączy kanały do stereo przed analizą, wyłącz ten efekt na analizowanym wyjściu. Właściwe opcje znajdziesz m.in. we **Właściwościach → Dźwięk przestrzenny**. Zapisz wcześniej dotychczasowe ustawienia, aby móc je odtworzyć.
6. W grze wybierz **7.1**, **5.1**, **Głośniki** lub **Kino domowe** stosownie do konfiguracji. Tryb słuchawkowy z wirtualizacją może generować gotowy miks stereo. Jeśli gra korzysta z ustawień Windows tylko przy starcie, uruchom ją ponownie.
7. W kroku 2 kreatora kliknij **Sprawdź ponownie**. Gdy pojawi się informacja o wykryciu 7.1, kliknij **Dalej** i [skieruj grę na kabel](#trasa). Po zmianie formatu w trakcie nasłuchu użyj **Połącz ponownie** w kroku 3 lub 5.

<a id="odsluch" name="odsluch"></a>

### Odsłuch na słuchawkach przez radar

Przykładowa droga dźwięku to **gra → CABLE Input → radar → fizyczne słuchawki**. Na ekranie widzisz kierunki z oryginalnych kanałów. W słuchawkach dostajesz sygnał dostosowany do dwóch uszu.

1. Podłącz słuchawki. W kroku 4 kreatora wybierz je po nazwie w sekcji **Wyjście słuchawkowe**. Jeśli ich nie widać, wybierz **Odśwież urządzenia**. Źródłem analizy pozostaje **CABLE Input**. Wyjście odsłuchu musi być inne niż źródło.
2. Zaznacz **Włącz odsłuch na słuchawkach**. W panelu głównym ta sama funkcja nazywa się **Odsłuch przestrzenny na słuchawkach**.
3. Odczytaj status odsłuchu i nazwę wyjścia. Zacznij od niskiej głośności słuchawek. Jeśli zmienisz zestaw słuchawkowy, odśwież listę i wybierz nowe wyjście.
4. Kliknij **Dalej**, aby przejść do pomiaru. Jeśli zależy Ci wyłącznie na wizualizacji, pozostaw odsłuch wyłączony i wybierz **Dalej bez odsłuchu**. Gra musi nadal przesyłać dźwięk na analizowane urządzenie.

Dodatkowy odsłuch wprowadza opóźnienie. Program prosi o bufor wyjściowy 50 ms. Rzeczywiste opóźnienie zależy również od sterownika, sprzętu i przetwarzania. Przy bezpośrednim odtwarzaniu na fizycznym wyjściu sam radar nie dodaje kolejnego etapu do toru odsłuchowego.

### Alternatywny odsłuch przez Windows

Jeśli wolisz użyć przekazywania systemowego, wyłącz dodatkowy odsłuch w radarze. Naciśnij **Win + R** i otwórz `mmsys.cpl`. Przejdź do **Nagrywanie → CABLE Output → Właściwości → Nasłuchiwanie**. Jeśli sterownik udostępnia tę opcję, zaznacz **Nasłuchuj tego urządzenia**, wybierz konkretne fizyczne słuchawki jako urządzenie odtwarzania i kliknij **Zastosuj**. Nie kieruj sygnału z powrotem na ten sam kabel.

Używaj tylko jednej metody odsłuchu naraz, aby uniknąć echa. Ustawienie systemowe pozostaje aktywne po zamknięciu programu. Aby je wyłączyć, odznacz to samo pole i zastosuj zmianę.

<a id="pomiar" name="pomiar"></a>

## 7. Jak wzrokowo sprawdzić kanały

Informacja **8 kanałów** w nagłówku mówi, ile kanałów udostępnia urządzenie. Gra może nadal wysyłać tylko dwa różne sygnały. Do rozpoznania kierunków potrzeba osobnych dźwięków w odpowiednich kanałach.

1. W kroku 5 kreatora obserwuj poziomy kanałów podczas pomiaru. W małym oknie przewiń środkową część kreatora, żeby zobaczyć wszystkie kanały. Jeśli używasz panelu głównego, włącz nasłuch i rozwiń **Diagnostyka i poziomy kanałów**. Wartość **RMS** opisuje średni poziom sygnału po filtracji, a **Szczyt** pokazuje jego najwyższy poziom w analizowanym bloku.
2. Otwórz **Win + R → `mmsys.cpl` → Odtwarzanie**, zaznacz badane wyjście i wybierz **Konfiguruj**. Uruchom test głośników. Jeżeli okno pozwala klikać poszczególne głośniki, klikaj je po kolei i porównuj podświetlane kierunki z pozycjami na kole.
3. Podczas sekwencji kliknij **Sprawdź kanały** w kreatorze lub sekcji **Test kanałów** panelu głównego. Pomiar obejmuje 8 sekund odebranych próbek. Jeśli danych jest za mało, zakończy się po 15 sekundach. Możesz go przerwać.
4. Przeczytaj wynik. Dotyczy ostatniego pomiaru. Wskaźnik **Teraz** pokazuje, czy aktualnie jest sygnał. Może pokazywać ciszę po zakończeniu udanej próby. Gdy brakuje któregoś kierunku, powtórz próbę z sygnałem w tej części koła. Kanał basowy LFE może pozostać cichy. Zmiana urządzenia unieważnia poprzedni wynik.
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
| Nie mogę przejść do kolejnego kroku | W kroku 2 wybierz kabel i kliknij **Sprawdź ponownie** po ustawieniu 7.1 w Windows. W kroku 3 uruchom nasłuch wybranego kabla. Sprawdź aktywne źródło u dołu okna. |
| Koło się nie pojawia | Na czas konfiguracji radar jest ukryty. Zamknij kreator. Wybierz **Pokaż radar**, włącz **Zawsze na wierzchu** i spróbuj trybu okna bez ramek w grze. |
| Koło jest puste mimo dźwięku w grze | Porównaj wyjście gry i źródło radaru. Wyłącz **Pokazuj tylko cel**. Sprawdź poziomy w diagnostyce, wyciszenie gry oraz próg odcięcia szumu. |
| Kabel przestał działać w kroku 4 lub 5 | Użyj **Wstecz**, wróć do kroku 2 i kliknij **Sprawdź ponownie**. W kroku 3 wybierz źródło jeszcze raz i sprawdź format. |
| Nie ma słuchawek na liście | Podłącz je i kliknij **Odśwież urządzenia** w kroku 4. Bez fizycznego wyjścia możesz wybrać **Dalej bez odsłuchu**. |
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
