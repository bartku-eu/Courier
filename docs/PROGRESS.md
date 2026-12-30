# Courier — stan projektu 2026-12-25

## 2026-12-30 · Publiczny GitHub Release RC · Build 261230057

- Faza **RC**, Build ID `261230057`; repozytorium GitHub zmienione na **publiczne** na polecenie właściciela.
- Zbudowano paczki ZIP Windows x64:
  - `Courier-RC-261230057-windows-x64-framework-dependent.zip` — wymaga .NET 10 Desktop Runtime x64 (40 plików, ~13 MB),
  - `Courier-RC-261230057-windows-x64-self-contained.zip` — zawiera runtime (227 plików, ~49 MB),
  - `SHA256SUMS.txt` z sumami kontrolnymi.
- Testy: **75/75** jednostkowych + **23/23** UI headless = **98/98**.
- Opublikowano GitHub Release (prerelease) z tagiem `rc-261230057` i załącznikami ZIP + `SHA256SUMS.txt`; zaktualizowano README/README.pl o sekcję Releases.

## 2026-12-30 · Panel O aplikacji (Design §5.7)

- Zastąpiono wcześniejsze karty jednym dwuczęściowym panelem 4 DIP z separatorem 1 DIP: lewa — logo 56, Courier, opis, osobne pola Wersja (`BuildMetadata.Version`, np. RC) i Build (9-cyfrowy ID); prawa — Twórca BARTKU.EU, aktywne linki Strona internetowa (`https://bartku.eu`) i GitHub (`https://github.bartku.eu`) z ikonami, tooltipami i nazwami dostępności, nieaktywne sloty Facebook/X „wkrótce”/„Coming soon”, `© rok BARTKU.EU`.
- Poniżej panelu przyciszone informacje System i Dane aplikacji; poniżej 560 DIP panel układa się pionowo z separatorem poziomym (padding 16 DIP).
- `Design.md` nie zawiera sekcji 5.7 — implementację oparto na `/workspace/Projects/mockups/about/rollout/Design-5.7-About-panel.md` i mockupie `courier.html`/`courier.png`; nie modyfikowano `Design.md`.
- Testy UI: `AboutPanelShowsSeparateVersionBuildCreatorLinksAndPlaceholders`, `AboutPanelStacksVerticallyBelow560Dip`; razem 75 testów jednostkowych + 23 UI headless (98).
- Zrzuty: `17-settings-about-dark.png` (odświeżony) i nowy `20-settings-about-light.png`; Build ID `261230056`.

## 2026-12-30 · RC · Build 261230048

- Faza zmieniona na **RC** (domyślna w `Courier.Desktop.csproj` i `tools/publish_windows.py`); `build-state.json`: `RC-261230048`.
- Zbudowano lokalne pakiety RC Windows x64:
  - `Releases/Courier-RC-261230048/framework-dependent/` — wymaga .NET 10 Desktop Runtime x64,
  - `Releases/Courier-RC-261230048/self-contained/` — zawiera runtime .NET, bez wymagania instalacji.
- Artefakt deweloperski: `artifacts/build-261230048/` (w `artifacts/` utrzymywane maks. 3 buildy: `261230043`, `261230046`, `261230048`).
- Testy: **75/75** jednostkowych + **21/21** UI headless = **96/96**. Zrzuty odświeżone w fazie RC (`17-settings-about-dark.png` pokazuje `RC · Build 261230048`).
- Status: kandydat RC gotowy do weryfikacji właściciela na Windows 11 / Surface Go 2; nie oznaczono akceptacji ani RTM. Bez instalatora, podpisu i publicznego GitHub Release.

## 2026-12-30 · Osobne zakładki paneli, zaokrąglone okna i 1 DIP na popupach

- Model: `PaneGroup` po lewej i opcjonalny po prawej; `TabState` to pojedynczy panel (`PanelState`). `ShellViewModel` prowadzi aktywne karty obu grup, aktywną stronę, przenoszenie i zamykanie zakładek (ostatnia karta prawego panelu zwija Split; ostatnia karta lewego promuje prawy panel albo odtwarza Start).
- UI: w trybie pojedynczym jeden pasek zakładek, w Split dwa niezależne paski 180×36 DIP wyrównane do kolumn paneli. Każdy pasek ma własne „+”, strzałki overflow (180 DIP, nieaktywne na krańcach), kółko myszy, gest poziomy i auto-przewijanie aktywnej karty. Przeciągnięcie zakładki na prawą połowę belki (z podpowiedzią) lub menu kontekstowe tworzy Split; przeciąganie między paskami przenosi zakładkę; aktywny panel ma akcent na zakładce i pasku adresu. Usunięto ikony Split/Zamknij sekcję z pasków adresu paneli.
- Przeniesiono `Copy/Move to other pane` i menu kontekstowe plików na aktywną zakładkę drugiego panelu; transfery, SFTP, wyszukiwarka i skróty działają na aktywnym panelu.
- Okna i dialogi: usunięto `WindowCorners.cs` (`DWMWCP_DONOTROUND`); Windows 11 DWM natywnie zaokrągla okna jak w Noteixie. Poprawiono aktualizację `OffScreenMargin` przez `Dispatcher.UIThread.Post` na zmianę `WindowState`, `RenderScaling` i `PositionChanged` (okno główne i dialogi) — belka nie jest ucinana przy maksymalizacji.
- 1 DIP hairline: `UiTokens.HairlineRadius=1` dla zakładek, `OverlayCornerRadius=1` dla menu, popupów, list ComboBox i tooltipów, ramki dialogów; karty pozostają 4 DIP.
- Domyślny Split tworzy drugi panel z własną zakładką (test `DefaultSplitOpensSecondPaneWithItsOwnTab`).
- Przycisk Split wrócił na prawo paska adresu aktywnego panelu (tryb pojedynczy); tworzy prawy panel z własną zakładką, a w Split zmienia się w X zamykający dany panel (prawy zwija Split, lewy promuje prawy panel); testy `SplitButtonAppearsInSingleModeAndOpensSecondPaneWithOwnTab`, `SplitCloseButtonsCloseTheChosenPane`.
- Panele startują 50/50, a proporcja ustawiona separatorem jest zachowywana po nawigacji (test `SplitPanesStartEqualKeepResizedRatioAndRightTabsTouchDivider`); zakładki prawego panelu bez marginesu od linii podziału.
- Po połączeniu SFTP nazwa zakładki aktualizuje się od razu, bez wchodzenia do folderu.
- Zamknięcie jedynej karty-lokalizacji otwiera Start, a zamknięcie jedynej karty Start zamyka aplikację; test `ClosingOnlyLocationTabOpensStartWhileClosingOnlyStartClosesApplication`.
- Ikony kopiuj/przenieś do drugiego panelu pokazują kierunek strzałkami w prawo (aktywny lewy panel) lub w lewo (aktywny prawy panel); test `OtherPaneToolbarIconsPointTowardTheOtherPanel`.
- Nazwa „Courier” obok logo w belce na Start/Ustawieniach/Lokalizacjach; w eksploratorze plików ukryta, gdy pojawiają się przyciski plikowe.
- Delikatny separator 1 px (`Line` @ 45%) pod górną belką okna głównego i dialogów; dodany test UI `TitleBarHasDelicateBottomDivider`. Razem 75 testów jednostkowych + 21 UI (96).
- Testy: `75` jednostkowych + `14` UI headless (`TabStripTests`, w tym przeciąganie zakładki na prawą połowę; `SettingsPageTests`). Zrzuty odświeżone; nowy `19-split-tabs-dark.png`.

## 2026-12-29 · Nowy panel ustawień

- Lewa nawigacja w karcie 4 DIP (224 DIP, elementy 42 DIP, aktywny z akcentowym paskiem); treść w kartach 4 DIP z paddingiem 16 DIP.
- Pola i przyciski panelu 36 DIP z promieniem 4 DIP; własny przełącznik 44×24 DIP bez angielskich napisów `On/Off`; kafelki motywu z podglądem.
- Rozdzielone sekcje: Ogólne (język, zachowanie, konflikty nazw), Wygląd (motyw), Transfery, Połączenia, Skróty (keycapy), O aplikacji (logo, wersja, system, dane). Wszystkie teksty PL/EN i dotychczasowe ustawienia zachowane.
- Poniżej 800 DIP nawigacja przechodzi nad treść, a wiersze z kontrolkami układają się pionowo.
- Testy headless: `tests/Courier.UiTests` — 4 nowe testy panelu ustawień (karty/kontrolki/dostępność, osobne sekcje i zmiana motywu, zapis przełączników i języka, responsywność). Razem 70 testów jednostkowych + 8 UI.
- Zrzuty: `05-settings-dark.png` oraz nowe `14`–`18` (Wygląd, Skróty, Połączenia, O aplikacji, motyw jasny).

## 2026-12-29 · Zakładki 180×36 i przewijanie paska kart

- Stała szerokość zakładki 180 DIP, wysokość 36 DIP.
- Strzałki przewijania po prawej stronie paska pojawiają się tylko przy nadmiarze kart, przewijają o 180 DIP i są nieaktywne na krańcach; aktywna karta jest automatycznie widoczna po wyborze/dodaniu/zamknięciu/zmianie rozmiaru; obsługa rolki myszy i gestu poziomego.
- Testy headless: `tests/Courier.UiTests` (4 testy: rozmiar, brak strzałek, strzałki + przewijanie w obie strony + ukrycie po poszerzeniu, auto-scroll). Razem 70 testów jednostkowych + 4 UI.

## 2026-12-29 · Styl techniczny Termsy

- Okno główne i dialogi: 0 DIP narożników; DWM `DWMWCP_DONOTROUND` (Windows 11) zachowuje natywny frame, resize, snap, cień i max/restore.
- Karty/panele 4 DIP, padding kart 16 DIP (kompakt 12). Belka 36 DIP, zakładki 0 DIP. Kontrolki i funkcje bez zmian.
- Nowe `UiTokens`; testy tokenów projektowych (70/70).

## 2026-12-29 · Przycisk Nowa lokalizacja

- Na Start po prawej stronie paska: akcentowy „+ Nowa lokalizacja” (ikona + tekst, bez wypełnienia); poniżej 700 px szerokości zostaje sama ikona z tooltipem.
- Testy 67/67; zrzuty headless odświeżone.

## 2026-12-29 · Nowy Start i popup lokalizacji

- Start: bez hero; pasek (przyciski | szukajka | +) na górze; Ulubione jako responsywne kafle 3/2/1 kolumn (`ResponsiveGrid`, min 270, max 340, odstęp 20); bez gwiazdek, „⋯” widoczne po najechaniu; Ostatnio otwierane jako czyste wiersze.
- Menu lokalizacji: kolory z motywu przez zasoby `MenuFlyout*`; bieżąca lokalizacja tylko akcentem + ✓.
- Testy 67/67; zrzuty 01, 08, 11, 12 odświeżone.

## 2026-12-29 · Menu lokalizacji i zrzuty nowej karty

- Menu „Wybierz lokalizację” oznacza bieżącą lokalizację ✓ i ma akcje Dodaj nową lokalizację… / Zarządzaj lokalizacjami….
- Nowe zrzuty: `11-location-menu-dark.png`, `12-new-tab-dark.png`.

## 2026-12-29 · Zamykanie sekcji w Split

- W Split każda sekcja ma X („Zamknij tę sekcję”) zamykające dokładnie ten panel; drugi zajmuje całość. Pojedynczy widok: Split otwiera drugą sekcję.
- Testy 67/67; zrzuty headless odświeżone.

## 2026-12-29 · Kompaktowy nagłówek eksploratora

- Górny margines treści eksploratora 4 DIP (Start/Ustawienia bez zmian), dolny margines paska adresu 4 DIP, nagłówek listy bez górnego marginesu.
- Testy 67/67; zrzuty headless odświeżone.

## 2026-12-29 · Połączone pole adresu i delikatna linia Split

- Dropdown dysku i breadcrumb w jednej ramce z separatorem; root (/ lub C:) nie jest powtarzany w ścieżce; w rootcie szare „Folder główny”.
- Edycja pełnej ścieżki: dwuklik na polu lub Ctrl+L; Enter przechodzi, Esc wraca do breadcrumbów.
- Linia Split: 1 px w kolorze `Line`, obszar chwytu nadal 32 px.
- Testy 67/67; zrzuty headless odświeżone.

## 2026-12-29 · Ikona ukrytych plików

- Oko przeniesione z belki do paska adresu każdego panelu (za ścieżką); aktywna wersja: niebieska z promieniami, nieaktywna: szara bez promieni. Działa niezależnie dla lewego i prawego panelu.
- Testy 67/67; nowy zrzut `10-hidden-files-dark.png`.

## 2026-12-29 · Poprawki chromu i ścieżki

- Pierwsza karta bez odstępu od lewej krawędzi.
- Ścieżka jako klikalne segmenty (breadcrumb) z edycją po dwukliku; wyśrodkowana pionowo.
- Nagłówek listy 32 DIP, tekst wyśrodkowany, równe marginesy.

## 2026-12-29 · Nowy układ chromu (belka + karty + adres)

- Belka: logo, akcje plikowe (Nowy jako menu folder/plik bez chevrona), lupa otwierająca pole szukania w belce (Ctrl+F), oko (ukryte pliki), ustawienia, przyciski okna.
- Karty w osobnym pasku pod belką; pasek adresu z kompaktowym dyskiem pod kartami.
- Usunięto wiersz filtrów i dolny pasek akcji; wyszukiwanie i ukryte działają na aktywnym panelu (w Split aktywny panel ma akcentową ramkę pola ścieżki).
- Testy 67/67; zrzuty headless odświeżone (także `09-search-open-dark.png`).

## 2026-12-29 · Poprawki układu po nowym stylu

- Karty w belce bez zaokrągleń (proste górne narożniki).
- Pojedynczy eksplorator bez karty i ramki; Split bez kart z pojedynczą niebieską linią 2 px (chwyt 32 px, działa też dotykiem/rysikiem).
- Testy 67/67; zrzuty headless odświeżone.

## 2026-12-29 · Nowy płaski styl (wzór: Noteix)

- Płaski pasek tytułu i dialogów 36 DIP, całkowicie nieprzezroczysty (usunięto Acrylic/Blur).
- Karty spłaszczone w górnej belce: zaokrąglone górne rogi, aktywne z tłem strony, akcentowym tekstem/ikoną i podkreśleniem; nieaktywne z delikatnym hover.
- Konturowe ikony w jednej rodzinie (24×24, stroke 1.6), kolor `IconInk` z akcentem tam, gdzie ma znaczenie.
- Zrzuty headless odświeżone; testy 67/67.

## 2026-12-25 · standard Release: Build ID i Windows 11 / Surface Go 2

- Nowy `Release.md` (standard): Build ID `YYMMDDNNN` przydzielany przed każdą kompilacją przez `tools/allocate_build_id.py`, stan w `build-state.json` (wersjonowany), brak wersji 0.x — wyświetlanie `Beta · Build <ID>`; pierwszy RTM `1.0.0`.
- Platforma: Windows 11 x64, desktop + Surface Go 2 przy 150%; Linux odłożony na po RTM.
- Usunięto starą paczkę z `Releases/`; zwykłe buildy tylko w `bin/` i `obj/`.
- Testy: 67/67; zrzuty headless odświeżone.

## Etap B · ergonomia transferów — zaimplementowane

- Ponów pojedynczy/nieudane, „Zastosuj do wszystkich” w konfliktach, pomijanie identycznych (rozmiar + mtime), eksport CSV, kopiowanie ścieżki, Pokaż w Eksploratorze (lokalne).
- Testy: 67/67 (nowe: retry pojedynczy/zbiorczy, pomijanie identycznych).

## Etap T · obsługa dotyku i rysika (Surface Go 2) — do weryfikacji na urządzeniu

- Własny gest przesuwania okna i dialogów dla touch/pen (mysz bez zmian).
- Karty: tap i przeciąganie dotykiem; większe cele dotykowe (karty 36 px, przyciski 40 px, wiersze listy 40 px).
- Long-press otwiera menu kontekstowe na liście plików; w Split menu zawiera „Kopiuj/Przenieś do drugiego panelu”.
- Splitter: obszar trafienia 32 px i obsługa touch/pen.
- Paski przewijania reagują na przewijanie dotykiem.
- Test: build Release, 64/64 testy, zrzuty headless; **weryfikacja palcem i rysikiem na Surface Go 2 wymagana ręcznie**.

## Beta · 0.5.0-beta.1 — 2026-12-05

Paczka testowa Windows x64 framework-dependent. Zakres funkcji bez zmian względem etapu 5; nowa ikona aplikacji, odświeżone zrzuty ekranu i status Beta. Bez instalatora, podpisu i GitHub Release. Szczegóły paczki: `PRZECZYTAJ-BETA.txt`, lista zmian: `CHANGELOG.md`.

## Etap 5 · 0.5.0-preview.1 — gotowy do oceny

Etap 4 został zaakceptowany. Wdrożono rzeczywistą kolejkę transferów i przeciąganie plików; nie ma danych demo w tym mechanizmie.

### Co działa

- Wspólna dla kart kolejka FIFO: lokalny↔lokalny, lokalny↔SFTP i SFTP↔SFTP. Nowe zadania można dodawać podczas transferu; jeden element jest wykonywany naraz. Błąd lub anulowanie elementu nie zatrzymuje kolejnych.
- Zwijany panel u dołu okna, niewidoczny bez zadań/historii. Rzeczywiste bajty, suma, średnia prędkość, fazy sprawdzania/kopii/zatwierdzania/usuwania źródła, ścieżki i błędy. Anulowanie elementu lub wszystkich oraz czyszczenie zakończonej historii.
- Konflikty sprawdzane w chwili wykonania każdego zadania. Preferencje pytaj/pomiń/nowa nazwa/nadpisz są zachowane; foldery nie są nadpisywane. Anulowanie dialogu dotyczy jednego elementu.
- Kopia nadal używa staging .partial i końcowego rename. Zakończone kopie pozostają po anulowaniu partii. Przeniesienie wymaga potwierdzenia; SFTP nie ma kosza.
- Przeciąganie pojedynczych i wielu zaznaczonych plików między panelami zawsze kopiuje. Podświetlenie celu, próg ruchu, odrzucenie katalogu głównego, źródła i jego podfolderów. Cel to folder widoczny w pasku ścieżki panelu.
- Lokalne pliki używają natywnego formatu plików Avalonia/Windows do i z Eksploratora. Wewnętrzny format zawiera losowy identyfikator ważny wyłącznie podczas przeciągania; bez sekretów i zdalnych URL.
- Zamknięcie karty lub zmiana panelu nie rozłącza sesji potrzebnej kolejce; jest ona zwalniana po zakończeniu zadań. Zamknięcie aplikacji najpierw anuluje transfery i czeka na ich zakończenie. Przy błędach okno pozostaje do odczytania wyniku. Zajętej sesji SFTP nie można ręcznie rozłączyć ani ponownie łączyć; jej nawigacja czeka na koniec kolejki.
- Ctrl+A w liście, F5, dotychczasowe Ctrl+C/X/V, F2, Delete i skróty kart. Poprawione nazwy dostępności list, przycisku Nowy i pasków postępu; polskie/angielskie pozycje podstawowego menu kontekstowego.

### Weryfikacja

- Windows x64, .NET 10.0.303, Avalonia 11.3.22: restore, build bez błędów i ostrzeżeń.
- 64/64 testy jednostkowe. Nowe testy: FIFO, dokładanie podczas pracy, serializacja, anulowanie oczekującego/aktywnego/wszystkich, kontynuacja po błędzie, konflikt anuluj/pomiń/zmień nazwę, późne anulowanie po udanym commit, dokładny postęp zagnieżdżonej kopii, zachowanie celu i sprzątanie staging po przerwaniu, reguły upuszczania oraz kolejka 2000 zadań.
- 29 kontroli integracyjnych na jednorazowym serwerze Paramiko 5.1.0 pod 127.0.0.1 z losowym portem. Dodatkowo kolejka upload → relay SFTP → download, dokładne bajty, integralność i kontynuacja po błędzie/pominięciu. Poprzednie testy fingerprint, sekretów, przerwań, POSIX rename, reconnect i katalogów nadal przechodzą. Bez kontaktu z serwerem użytkownika.
- Rzeczywisty smoke UI Windows na osobnym profilu i wygenerowanych plikach: przeciągnięcie pliku między panelami, Ctrl+A i przeciągnięcie wielu, dialog konfliktu/pomiń/anuluj, zgodność treści kopii, odświeżenie list, zwijanie panelu i zachowanie historii kolejki na nowej karcie.

### Ograniczenia do dalszej weryfikacji

- Brak pauzy, wznowienia, trwałej kolejki i automatycznego ponawiania. Po błędzie sieci anuluj oczekujące zadania tej sesji, połącz panel ponownie i rozpocznij kopię od początku.
- Brak zdalnych wirtualnych plików SFTP→Eksplorator Windows; najpierw pobierz do lokalnego panelu. Natywny format lokalny został wdrożony na podstawie API Avalonia 11.3.22, ale przeciągania między osobnym oknem Eksploratora a Courier nie sprawdzono ręcznie.
- Pełna macierz DPI 100–200%, czytnik ekranu, fizyczny dotyk i 10-calowy ekran pozostają do ręcznej weryfikacji. Ograniczone testy UI nie zastępują tej macierzy.
- Obciążenie: 2000 zadań; limit 10000 aktywnych elementów. Drzewo UI pokazuje bieżące zadanie, do 30 oczekujących i 30 ostatnich zakończonych. Nie wykonano wielogodzinnego transferu ani testu rzeczywiście pełnego dysku.
- Zachowane ograniczenia etapu 4: nadpisanie SFTP wymaga POSIX rename, po utracie sieci sprzątanie .partial może wymagać ręcznej kontroli wskazanej ścieżki, brak pełnego zachowania metadanych/ACL, brak kosza SFTP i brak rollbacku partii.
- Prywatne klucze RSA/Ed25519, OpenSSH, Linux i Linux Secret Service wymagają dalszej weryfikacji; test zaszyfrowanego ECDSA przeszedł.

### Build i dalszy etap

Lokalny Windows framework-dependent: artifacts/local-stage5/Courier.Desktop.exe. Wersja i commit są widoczne w O aplikacji. Zmiany zapisane lokalnie; wcześniejsza blokada publikacji GitHub nie jest obchodzona. Bez ZIP-ów, publish i releases.

Następny etap: stabilizacja RC na Windows, macierz Windows (DPI, motywy, dotyk na Surface Go 2), audyt i końcowa dokumentacja. Wersja 1.0 wyłącznie Windows x64; Linux odłożony na przyszłość.
