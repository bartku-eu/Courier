# Historia zmian

## RC · Build 261230057 — 2026-12-30 (RC, Windows x64)

- Publiczny GitHub Release RC: repozytorium publiczne; paczki ZIP `Courier-RC-261230057-windows-x64-framework-dependent.zip` i `Courier-RC-261230057-windows-x64-self-contained.zip` (z `SHA256SUMS.txt`), testy 75/75 + 23/23 UI (98/98), Build ID `261230057`.
- Sekcja O aplikacji zgodnie z Design.md §5.7: jeden dwuczęściowy panel (karta 4 DIP) z separatorem 1 DIP — po lewej logo, nazwa, opis i osobne pola **Wersja** (faza) oraz **Build** (Build ID z metadanych), po prawej **Twórca**, **BARTKU.EU**, aktywne linki **Strona internetowa** (`https://bartku.eu`) i **GitHub** (`https://github.bartku.eu`) z ikonami, tooltipami i nazwami dostępności, nieaktywne sloty **Facebook** i **X** „wkrótce”/„Coming soon” oraz `© rok BARTKU.EU`. Poniżej panelu przyciszone informacje System i Dane aplikacji; układ pionowy poniżej 560 DIP; nowy zrzut jasny `20-settings-about-light.png`.

## RC · Build 261230048 — 2026-12-30 (RC, Windows x64)

- Pierwszy kandydat RC (Windows 11 x64): lokalne pakiety `Releases/Courier-RC-261230048/framework-dependent` i `Releases/Courier-RC-261230048/self-contained`, testy 75/75 + 21/21 UI (96/96), odświeżone zrzuty; bez instalatora, podpisu i publicznego GitHub Release.
- Zamykanie ostatniej karty: jeśli jedyną kartą jest lokalizacja/folder, zamyka ją i otwiera Start; jeśli jedyną kartą jest Start, zamknięcie karty zamyka aplikację (z zachowaniem standardowej obsługi trwających transferów i zapisu stanu).
- Ikony „kopiuj/przenieś do drugiego panelu” w belce pokazują kierunek: strzałki w prawo, gdy aktywny jest lewy panel, i w lewo, gdy aktywny jest prawy; tooltipy i menu kontekstowe mówią wprost „do prawego/lewego panelu”.
- `artifacts/` zachowuje maksymalnie 3 najnowsze buildy (najnowszy + 2 starsze); starsze są automatycznie usuwane przez `tools/publish_windows.py`.
- Split: przycisk w pasku adresu zmienia się w X i zamyka wybrany panel (prawy zwija Split, lewy promuje prawy panel); proporcje paneli startują 50/50 i są zachowywane po nawigacji oraz ponownym renderze; zakładki prawego panelu przylegają do linii podziału bez marginesu.
- Po połączeniu z lokalizacją SFTP nazwa zakładki aktualizuje się od razu (np. Homeport), bez konieczności wejścia w folder.
- Widoczny przycisk Split (ikona dwóch paneli) w pasku adresu aktywnego panelu po prawej, jak wcześniej — widoczny w trybie pojedynczego panelu; tworzy prawy panel z własną zakładką i osobnym paskiem zakładek, po podziale przycisk znika.
- Split tworzy drugą zakładkę w prawym panelu (również przy wariancie `DefaultSplit`); panele mają osobne paski zakładek, a stary podział z jednej wspólnej karty nie jest już używany.
- Nazwa „Courier” obok logo w górnej belce na stronach bez akcji plikowych (Start, Ustawienia, Lokalizacje); w eksploratorze plików znika, gdy pojawiają się przyciski „Nowy” i operacje na plikach.
- Delikatny 1-pikselowy separator (linia `Line` z przezroczystością 45%) pod górną belką okna i dialogów, oddzielający belkę od paska zakładek i treści.
- Panele mają osobne paski zakładek: w trybie pojedynczym jeden pasek, w Split dwa niezależne paski z własnym „+”, strzałkami overflow, przewijaniem kółkiem/gestem i drag & drop. Podział tworzy się przez przeciągnięcie zakładki na prawą połowę paska lub z menu kontekstowego; przeciąganie między paskami przenosi zakładkę, a zamknięcie ostatniej zakładki prawego panelu zwija Split. Aktywny panel jest wyróżniony akcentem; usunięto ikony Split/Zamknij z pasków adresu.
- Natywne zaokrąglenie okien i dialogów przez DWM Windows 11 (jak w Noteixie — usunięto wymuszanie 0 DIP); zakładki, menu, popupy i tooltipy mają 1 DIP hairline. Poprawiono aktualizację `OffScreenMargin` przy maksymalizacji (belka nie jest ucinana).
- Panel ustawień przeprojektowany w stylu technicznym: karty 4 DIP (padding 16), lewa nawigacja z akcentowym zaznaczeniem, własne pola i przełączniki 44×24 DIP bez `On/Off`, kafelki motywu z podglądem, sekcje Ogólne/Wygląd/Transfery/Połączenia/Skróty/O aplikacji rozdzielone i responsywne poniżej 800 DIP. Polskie/angielskie teksty i wszystkie dotychczasowe ustawienia zachowane; nowe testy headless (`SettingsPageTests`).
- Zakładki o stałej szerokości 180×36 DIP; pasek kart z przewijaniem strzałkami (tylko przy nadmiarze, 180 DIP, nieaktywne na krańcach), obsługą kółka myszy/gestu poziomego i automatycznym przewijaniem aktywnej karty. Nowe testy headless `tests/Courier.UiTests`.
- Styl techniczny (wzór Termsy): kwadratowe narożniki okna i dialogów 0 DIP (DWM bez zaokrąglania, z zachowaniem ramki/snap/cień), karty i panele 4 DIP, padding kart 16 DIP (kompakt 12), belka i zakładki 36/0 DIP.
- Start: przycisk dodawania zmieniony na akcentowy „+ Nowa lokalizacja” po prawej stronie paska (na wąskim oknie sam plus z tooltipem).
- Ekran Start: usunięty nagłówek z logo i nazwą; pasek akcji na górze (przyciski po lewej, szukajka po środku, „+” po prawej); Ulubione w responsywnej siatce 3/2/1 kolumn (kafle bez gwiazdek, „⋯” widoczne po najechaniu); Ostatnio otwierane jako czyste wiersze.
- Popup wyboru lokalizacji w kolorach motywu (tło/ramka/hover z palety aplikacji zamiast domyślnej szarości).
- Menu wyboru lokalizacji (ikona folderu/serwera): oznacza bieżącą lokalizację ✓, dodaje separator oraz akcje „Dodaj nową lokalizację…” i „Zarządzaj lokalizacjami…”.
- Split: każda sekcja ma własny przycisk X zamykający dokładnie tę sekcję; druga zajmuje całą szerokość. W widoku pojedynczym ikona Split otwiera drugą sekcję.
- Zmniejszono pustą przestrzeń nad listą w eksploratorze: górny margines treści 4 DIP, dolny margines paska adresu 4 DIP, nagłówek listy bez górnego marginesu.
- Połączone pole adresu: dropdown dysku + separator + breadcrumb bez powtarzania roota; edycja przez dwuklik lub Ctrl+L; delikatna linia Split w kolorze ramki.
- Ikona ukrytych plików przeniesiona z belki do paska adresu każdego panelu (za ścieżką); aktywna jest niebieska z promieniami, nieaktywna szara bez promieni.
- Dopracowanie chromu: pierwsza karta na lewo bez odstępu, ścieżka jako klikalne okruszki (breadcrumb, dwuklik edytuje), niższy nagłówek listy z równymi marginesami.
- Nowy układ chromu: belka z logo i akcjami (Nowy bez chevrona — menu folder/plik), karty pod belką, pasek adresu pod kartami; wyszukiwanie rozwijane z belki (ikona lupy / Ctrl+F), ukryte pliki jako ikona oka; usunięto osobne wiersze filtrów i dolny pasek akcji.
- Dopracowanie układu: karty bez zaokrągleń, eksplorator w trybie pojedynczym bez karty/ramki, Split z pojedynczą niebieską linią do zmiany proporcji paneli.
- Nowy płaski styl: nieprzezroczysty pasek tytułu i dialogów (36 DIP, bez Acrylic/Mica/Glass), płaskie karty w górnej belce z akcentowym podkreśleniem, konturowy zestaw ikon w stylu Noteix, paleta bez zmian.
- Nowy standard `Release.md`: numeryczny Build ID `YYMMDDNNN` dla każdej kompilacji, `build-state.json` i `tools/allocate_build_id.py`; usunięto wersjonowanie 0.x i starą paczkę z `Releases/`. Build ID widoczny w tytule i O aplikacji (`Beta · Build ...`). Platforma główna: Windows 11 desktop + Surface Go 2 150%; Linux odłożony po RTM.
- Etap T — obsługa dotyku i rysika: przesuwanie okna i dialogów palcem/rysikiem, tap i drag kart, większe cele dotykowe, long-press menu kontekstowe (z akcjami Kopiuj/Przenieś do drugiego panelu w Split), dotykowy splitter, paski przewijania reagujące na przewijanie dotykiem. Myszy bez zmian.
- Zakres 1.0: wyłącznie Windows x64. Linux (buildy, testy, poprawki, pakiety) odłożony na przyszłość.
- Dopracowanie panelu transferów: wektorowa ikona rozwijania wyrównana z tekstem, subtelne bezramkowe przyciski akcji i równe odstępy górny/dolny.
- Etap B: ponawianie nieudanych transferów (pojedynczo i wszystkie), „Zastosuj do wszystkich w tej partii” dla konfliktów, automatyczne pomijanie identycznych plików (rozmiar + mtime), eksport historii transferów do CSV, kopiowanie ścieżki i „Pokaż w Eksploratorze” dla plików lokalnych.

## 0.5.0-beta.1 — 2026-12-05 (Beta, Windows x64)

- Nowa ikona aplikacji z zestawu `Icons`: ikona okna i pliku EXE, logo w belce oraz na pulpicie Start, a także odświeżone zrzuty ekranu w dokumentacji. Bez zmian w działaniu aplikacji.
- Paczka Beta framework-dependent dla Windows x64 do testów produkcyjnych; bez instalatora i bez podpisu.
- Dokumentacja: galeria zrzutów ekranu wygenerowanych przez Avalonia Headless (`docs/screenshots`), opis w `docs/SCREENSHOTS.md` oraz narzędzie `tools/Courier.Screenshots`. Bez zmian w działaniu aplikacji.

## 0.5.0-preview.1 — 2026-11-14 (lokalny etap 5)

- Poprawka układu: usunięty stały napis i 28-pikselowa stopka; marginesy wokół paneli i odstęp między nimi wyrównane do 15 px. Komunikat błędu zapisu pojawia się tylko w razie potrzeby.

- Rzeczywista kolejka FIFO wspólna dla kart, bajty, prędkość, fazy i błędy; anulowanie jednego lub wszystkich elementów.
- Zwijany panel z historią, konflikty sprawdzane w chwili wykonania, sesje SFTP zachowane na potrzeby kolejki po zamknięciu karty.
- Drag-and-drop kopiuje pojedyncze/wiele plików między panelami; natywny format lokalnych plików Windows do/z Eksploratora (weryfikacja ręczna między aplikacjami pozostaje).
- Ctrl+A, F5, nazwy dostępności i odświeżenie list po kolejce. Brak zdalnych plików wirtualnych, pauzy/resume i trwałej kolejki.
- 64 testy jednostkowe, 29 kontroli integracyjnych SFTP oraz smoke przeciągania w UI Windows. Bez ZIP i releases.

## 0.1.0-preview.1 — 2026-11-08

- Pierwszy prototyp Avalonia/.NET 10.
- Górne karty, dashboard, eksplorator demo i dwa niezależne panele.
- Jasny i ciemny motyw, formularz lokalizacji i panel transferów demo.
- Oryginalne zasoby courier.png i courier.ico.

## 0.1.0-preview.2 — 2026-11-08

- Niebieski motyw kontrolek, kart i ikon.
- Belka AcrylicBlur z przezroczystym tłem i bezpiecznym fallbackiem.
- Aktywna karta połączona z treścią; zamknięcie wewnątrz karty.
- Ikony wektorowe zamiast znaków czcionki w belce i listach.
- Przesuwanie okna przez wolną belkę oraz logo; niezależne przeciąganie kart.
- Test zachowania aktywnej karty i historii przy zmianie kolejności.

## 0.1.0-preview.3 — 2026-11-08

- Kolorowe ikony okna: minimalizacja niebieska, maksymalizacja zielona, zamknięcie czerwone.
- Symetryczna zębatka ustawień i wyrównanie przycisku nowej karty z przyciskami okna.
- Aktywna karta z wklęsłymi dolnymi łukami w stylu Edge.
- Paski przewijania ukryte w spoczynku, pokazywane przy krawędzi lub podczas przewijania, z płynnym wygaszaniem.

## 0.2.0-preview.1 — 2026-11-08

- Prawdziwy eksplorator lokalny i nowy moduł Courier.Core.
- Dwa niezależne panele, historia, filtrowanie, sortowanie i zaznaczenie.
- Tworzenie, kopiowanie, przenoszenie, zmiana nazw i kosz Windows z potwierdzeniami.
- Konflikty nazw, anulowanie i sprzątanie plików tymczasowych.
- 18 testów i test UI kopiowania między panelami.
- Wyłączone publikowanie artefaktów w CI; brak ZIP-ów i releases.

## Usprawnienia eksploratora — 2026-11-08

- Zamykanie kart środkowym przyciskiem myszy.
- Kompaktowe paski ikon z podpowiedziami; usunięty osobny pasek Start/Split.
- Przełącznik Split w panelach, przezroczysty uchwyt zmiany ich szerokości.
- Zaokrąglone pola i listy rozwijane.
- Menu + Nowy: folder lub pusty plik o własnej nazwie i rozszerzeniu, bez edytora.
- Tworzenie pliku przez CreateNew zapobiega nadpisaniu istniejącego pliku.

## 0.3.0-preview.1 — 2026-11-14 (lokalny etap 3)

- Zapisane lokalizacje lokalne i SFTP, ulubione, edycja, duplikacja i usuwanie wpisów.
- Wyszukiwanie i pełna lista lokalizacji w osobnej karcie; historia ostatnich folderów.
- Trwałe preferencje języka, motywu, Split, ukrytych plików, potwierdzenia kosza i konfliktów.
- Atomowy JSON, wersjonowanie/migracja, kopia zapasowa, odzyskiwanie i ochrona przed cudzymi zmianami.
- Formularze SFTP bez aktywnego połączenia i bez zapisywania sekretów.
- 38 testów oraz smoke UI z ponownym uruchomieniem w izolowanym profilu.
- SDK .NET 10.0.303 z roll-forward do nowszego feature band .NET 10; brak paczek i releases.

## 0.4.0-preview.1 — 2026-11-14 (lokalny etap 4)

- Wspólna transparentna/rozmyta belka dialogów, kolorowe przyciski i przeciąganie okien.
- Rzeczywiste SFTP przez SSH.NET 2026.0.0: hasło, klucz prywatny, zaufane fingerprinty i blokada zmienionego klucza.
- Opcjonalny Windows Credential Manager, bez zapisu sekretów w JSON.
- Niezależne sesje paneli i transfery strumieniowe lokalny↔SFTP oraz SFTP↔SFTP.
- Staging, bezpieczne nadpisywanie POSIX, blokada dowiązań, anulowanie, timeout, reconnect i zwalnianie sesji.
- Trwałe usuwanie SFTP zawsze wymaga potwierdzenia.
- 50 testów jednostkowych i 26 kontroli integracyjnych na izolowanym serwerze loopback.
- Brak paczek ZIP i releases.
