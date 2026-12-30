# Project.md — Courier Application Specification

> Universal working rules: `AGENTS.md`. Release rules: `Release.md`. File layout: `Structure.md`. GitHub rules: `Github.md`. Visual standards: `Design.md`.

## 1. Application identity

- **Application name:** Courier
- **Working name / codename:** Courier
- **Short description:** Wielokartowy menedżer plików lokalnych i SFTP dla Windows z opcjonalnym widokiem dwóch niezależnych paneli (Split).
- **One-sentence purpose:** Zarządzanie plikami lokalnymi i zdalnymi (SFTP) w nowoczesnym interfejsie kart i paneli.
- **Problem being solved:** Brak lekkiego, wielokartowego menedżera plików z SFTP i własnym, spójnym UI w stylu Windows 11.
- **Target users:** Użytkownicy Windows potrzebujący pracy z plikami lokalnymi i serwerami SFTP.
- **Owner's intended use:** Narzędzie osobiste/do testów produkcyjnych; rozwój etapowy z akceptacją właściciela.
- **Starting version:** Build ID `YYMMDDNNN` (faza RC). Pierwszy RTM: `1.0.0`; brak wersji 0.x dla faz przed RTM.
- **Branding/logo supplied:** `courier.ico`, `courier.png` (zestaw w `Icons/`), makieta Courier i styl Termsy.
- **Reference applications/products:** Termsy (wspólny język wizualny), makieta Courier.

## 2. Scope and goals

### 2.1 Main goals
- Wielokartowy eksplorator z niezależnymi panelami.
- Obsługa folderów lokalnych i profili SFTP.
- Operacje plikowe z konfliktami nazw i koszem Windows.
- Trwała kolejka transferów z postępem i anulowaniem.

### 2.2 Must-have features
- Karty Start/eksplorator/ustawienia/zapisane lokalizacje.
- Panele lokalne i Split z historią, filtrem, sortowaniem, zaznaczeniem.
- Operacje: tworzenie, rename, kopia, przenoszenie, konflikty, kosz Windows.
- Profile SFTP z TOFU host key i reconnect.
- Kolejka FIFO transferów lokalny↔lokalny, lokalny↔SFTP, SFTP↔SFTP.
- Drag-and-drop między panelami (kopia).

### 2.3 Should-have features
- Natywny drag-and-drop z Eksploratorem Windows.
- Testy GUI w różnych DPI i dostępność.

### 2.4 Later / out of scope
- FTP bez szyfrowania, terminal SSH, chmura, podgląd multimediów, wtyczki, edytor plików.
- Pauza/wznowienie, trwałość kolejki po restarcie, auto-retry.
- Zdalne pliki wirtualne SFTP→Eksplorator.
- Nadpisanie SFTP bez `posix-rename@openssh.com`.
- Linux (buildy, testy, poprawki, pakiety, Secret Service/libsecret) — odłożony na przyszłość po wersji 1.0.

### 2.5 Success definition
Użytkownik może zarządzać plikami lokalnymi i SFTP w wielu kartach/panelach, z bezpiecznymi połączeniami, kolejką transferów i spójnym UI.

## 3. Users and workflows

- **Użytkownicy:** użytkownicy Windows pracujący z plikami lokalnymi i serwerami SFTP.
- **Uprawnienia:** brak ról w aplikacji; dostęp zależy od uprawnień systemu/SSH.
- **Typowe użycie:** przeglądanie folderów, kopiowanie/przenoszenie, zarządzanie profilami SFTP, transfery.

### Workflow 1 — Lokalny eksplorator
- Start: karta Start → wybierz folder/lokalizację.
- Akcje: nawigacja, zaznaczenie, operacje plikowe, konflikty.
- Sukces: operacja zakończona, lista odświeżona.
- Błędy: brak uprawnień/miejsca → komunikat; anulowanie zachowuje ukończone.

### Workflow 2 — SFTP
- Start: profil SFTP → weryfikacja host key → sekret przy połączeniu.
- Akcje: nawigacja, transfery, rozłączenie/ponowne połączenie.
- Sukces: połączenie i operacje.
- Błędy: zmieniony klucz blokuje; brak POSIX rename blokuje nadpisanie.

### Workflow 3 — Split i transfery
- Włączenie Split, dwa panele, drag-and-drop (kopia), kolejka transferów, anulowanie.

## 4. Functional specification and application logic

Moduły:
- **Core:** `ApplicationState`/`StateStore` (JSON v2, atomowy zapis, migracja, `.bak`), `LocalFileProvider` (I/O, walidacja, kosz, blokada reparse), `IFileEndpoint`/`RemotePath`/`FileTransfer` (staging `.partial`), `TransferQueue` (FIFO, statusy, snapshoty, anulowanie).
- **Infrastructure:** `SftpFileProvider` (SSH.NET, sesja per panel, timeouty), `KnownHostsStore` (TOFU/pinning), `CredentialVault` (Windows Credential Manager).
- **Desktop:** `MainWindow` (partial, chrome, karty, panele, formularze, DnD, kolejka), `ShellViewModel`/`TabState`/`PanelState`.

Global behaviour: startup ładuje stan w `Opened`; ostatnia karta odtwarza Start; zamknięcie anuluje transfery i czeka; sesje SFTP zwalniane po zakończeniu kolejki.

## 5. UI and visual specification

- Motyw: ciemny niebieski `#218BEE`, jasny/systemowy.
- Płaska, nieprzezroczysta belka (36 DIP); okna i dialogi mają natywne zaokrąglenie Windows 11 DWM (jak w Noteixie), a zakładki, menu, popupy i tooltipy subtelne 1 DIP; ukrywane scrollbary.
- Ikony „kopiuj/przenieś do drugiego panelu” w belce zmieniają kierunek strzałek zależnie od aktywnego panelu (lewy → strzałki w prawo, prawy → w lewo) wraz z tooltipami i menu kontekstowym.
- Osobne paski zakładek dla paneli: tryb pojedynczy ma jeden pasek, a Split dwa niezależne paski (180×36 DIP) wyrównane do kolumn paneli. Każdy pasek ma własne „+”, strzałki przewijania (180 DIP, tylko przy nadmiarze), koło myszy/gest poziomy i auto-przewijanie aktywnej karty. Podział tworzy się w belce zakładek przez przycisk Split po prawej stronie paska adresu aktywnego panelu (widoczny w trybie pojedynczego panelu), przeciągnięcie karty na prawą połowę lub menu kontekstowe; przeciąganie między paskami przenosi kartę. Split z pojedynczą linią, marginesy/odstęp 15 px.
- DPI 100–200% do weryfikacji.

### 5.6 Project-specific design exceptions
- Min okno 600×440 (standard 640×420) — wymuszone przez właściciela.
- Title bar 36 DIP (płaski, nieprzezroczysty, bez Acrylic/Mica/Glass) z delikatnym 1 px separatorem (`Line` @ 45%) pod spodem; karty w tej samej belce, spłaszczone, z akcentowym podkreśleniem. Nazwa „Courier” obok logo jest widoczna, gdy w belce nie ma przycisków plikowych (Start/Ustawienia/Lokalizacje); w eksploratorze plików znika na rzecz „Nowy” i akcji na plikach.
- Padding strony 15 px; padding kart standardowy 16 DIP, kompaktowy 12 DIP.
- Promienie: okna i dialogi — natywne DWM Windows 11 (na maksymalizacji bez zaokrąglenia); zakładki, menu, popupy i tooltipy — 1 DIP hairline; karty/panele 4 DIP; kontrolki bez zmian.
- Typografia 36/20/14/13/12 (standard 22/16/14/13/12/11).
- Tokeny semantyczne zastąpione brushami zależnymi od `dark`.
- Brak sidebara (górne karty); panele mają niezależne paski zakładek zamiast jednego wspólnego paska.
- Zamknięcie jedynej karty-lokalizacji otwiera Start; zamknięcie jedynej karty Start zamyka aplikację. W wielu kartach lub Split zamknięcie wybiera sąsiednią kartę / zwija bądź promuje panel.
- Karty stałe 180×36 DIP w paskach paneli; każdy panel ma własne przewijanie i overflow (180 DIP, nieaktywne na krańcach), obsługę kółka myszy, gestu poziomego i przeciągania (w obrębie paska reorder, między paskami przeniesienie, na prawą połowę — utworzenie Split). Zamknięcie ostatniej karty prawego panelu zwija Split; zamknięcie ostatniej karty lewego promuje prawy panel lub odtwarza Start. Aktywny panel ma akcent na zakładce i pasku adresu. Pasek adresu panelu ma po prawej przycisk Split w trybie pojedynczym, który w trybie Split zmienia się w X zamykający dany panel. Panele startują z równymi szerokościami 50/50, a proporcja ustawiona separatorem jest zachowywana po nawigacji. Zakładki prawego panelu przylegają do linii podziału bez marginesu.
- Styl techniczny (wzór: Termsy + Noteix, 2026-12-30): natywne zaokrąglenie okien/dialogów DWM (drag/resize/snap/cień/max-restore zachowane), 1 DIP hairline na zakładkach i popupach, belka 36 DIP, karty/panele 4 DIP, padding kart 16 DIP (kompakt 12); bez zmian funkcji.
- Maksymalizacja: `OffScreenMargin` aktualizowany przez `Dispatcher.UIThread.Post` po zmianie `WindowState`, `RenderScaling` i `PositionChanged` (okno główne i dialogi), żeby górna belka nie była ucinana.
- Panel ustawień (2026-12-29): lewa nawigacja w karcie 4 DIP (224 DIP, elementy 42 DIP, aktywny z akcentowym paskiem); treść w kartach 4 DIP z paddingiem 16 DIP; pola i przyciski panelu 36 DIP z promieniem 4 DIP; własny przełącznik 44×24 DIP (bez napisów On/Off); kafelki motywu z podglądem. Sekcje rozdzielone: Ogólne (język, zachowanie, konflikty nazw), Wygląd (motyw), Transfery, Połączenia, Skróty, O aplikacji. Poniżej 800 DIP nawigacja przenosi się nad treść, a wiersze z kontrolkami układają się pionowo. Testy headless w `tests/Courier.UiTests`.

## 6. Data, storage and integrations

- Dane: `%APPDATA%\Courier\state.json` (Windows) / `ApplicationData` (inne), `known-hosts.json` obok.
- JSON v2, atomowy zapis, `.bak`, migracja, ochrona przed nadpisaniem.
- Sekrety nigdy w JSON; opcjonalnie Windows Credential Manager.
- SFTP: SSH.NET 2026.0.0, hasło lub klucz, TOFU, pinning, reconnect, POSIX rename do nadpisywania.
- Brak rollbacku partii; przeniesienie usuwa źródło po zatwierdzeniu celu.

## 7. Settings and localization

- Język PL/EN przez `T(pl,en)`.
- Motyw Dark/Light/System.
- Ustawienia: DefaultSplit, ShowHidden, ConfirmDelete, NameConflicts.
- Trwałe profile, ulubione, ostatnie foldery.

## 8. About and creator information

- About (zgodnie z `Design.md §5.7` — wzorzec z `Design-5.7-About-panel.md`): jeden dwuczęściowy panel w karcie 4 DIP z separatorem 1 DIP; szeroko lewa część ~1.5×, prawa ~1×, poniżej 560 DIP układ pionowy z separatorem poziomym i paddingiem 16 DIP (szeroko 24/20 DIP).
- Lewa część: logo 56 DIP, „Courier”, tagline, opis oraz dwa osobne pola **Wersja** (faza przed RTM / SemVer po RTM) i **Build** (9-cyfrowy Build ID) czytane z `BuildMetadata` (`InformationalVersion`), bez łączenia w jeden badge.
- Prawa część: `TWÓRCA`/`CREATOR`, **BARTKU.EU**, linki w kolejności: **Strona internetowa** (`https://bartku.eu`, aktywny), **GitHub** (`https://github.bartku.eu`, aktywny), **Facebook** i **X** (nieaktywne sloty `wkrótce`/`Coming soon`, bez adresów URL), oraz `© {rok} BARTKU.EU` na dole.
- Aktywne linki: ikona, tooltip pełnego URL, nazwa dostępności, widoczny focus i otwieranie w systemowej przeglądarce.
- Poniżej panelu: przyciszone informacje techniczne **System** i **Dane aplikacji** (zachowane).
- Brak nazwy BARTKU DEV STUDIO i starych placeholderów Instagram/Wsparcie.

## 9. Technology and architecture

- C# / .NET 10, Avalonia 11.3.22, SSH.NET 2026.0.0.
- Bez DI i pełnego MVVM; `ShellViewModel` lekki; `MainWindow` partial koordynuje.
- `LocalFileProvider.Comparison` decyduje o case sensitivity.
- Async I/O bez blokowania UI; stan przechwytywany przed `await`.
- `Render()` często pełne; kolejka odświeża się co 200 ms.

## 10. Platforms and deployment

- Development: Windows x64, Release, framework-dependent.
- **Platforma główna: Windows 11 x64** — desktop oraz tablet **Surface Go 2 przy skalowaniu 150%**. Dotyk i rysik są pierwszej klasy wymaganiem.
- Linux: całkowicie odłożony na dalszy plan (możliwy jako aktualizacja po RTM). Brak buildów, testów i paczek Linux w cyklu 1.0.
- Kosz i Credential Manager: Windows.
- Buildy zwykłe: wyłącznie standardowe `bin/` i `obj/` (opcjonalnie lokalne `artifacts/` do testów); bez kopiowania każdego buildu do `Releases/` i bez ZIP. Paczki milestonowe dopiero po jawnej akceptacji właściciela, nazewnictwo wg `Release.md`.
- W `artifacts/` trzymamy maksymalnie 3 najnowsze buildy (najnowszy + 2 starsze); starsze katalogi `build-*` są usuwane przy nowym publishu przez `tools/publish_windows.py`.
- Publiczny GitHub Release RC (2026-12-30, Build `261230057`): repozytorium publiczne na polecenie właściciela; paczki ZIP `Courier-RC-261230057-windows-x64-framework-dependent.zip` i `Courier-RC-261230057-windows-x64-self-contained.zip`; RC publikowane jako prerelease. Kolejne kandydaty RC otrzymują nowe Build ID i osobne paczki.

## 11. Supplied assets and references

| Asset | Użycie |
| --- | --- |
| `assets/icons/courier.ico`, `assets/images/courier.png` | ikona aplikacji i logo |
| `assets/images/UI.png`, `assets/images/SFTP Client.png` | makiety |
| `Icons/` (zewnętrzny) | nowe ikony projektów |
| `docs/*`, `README`, `CHANGELOG` | dokumentacja |

## 12. Development stages

| Stage | Phase | Cel |
| --- | --- | --- |
| 1 | Pre-Alpha | szablon wizualny, chrome, karty |
| 2 | Alpha | eksplorator lokalny, operacje, state |
| 3 | Beta | profile, SFTP, host key, reconnect |
| 4 | RC | transfery SFTP, queue, DnD |
| 5 | Beta | kolejka FIFO, ergonomia, DnD, ikony |
| 6 | Beta/RC | hardening Windows 11, DPI 150% (Surface Go 2), dotyk, dostępność |

Etap 5 ukończony w fazie Beta. Faza RC rozpoczęta (Build ID nadawany przy każdej kompilacji); następny: weryfikacja RC na Windows 11 i przygotowanie RTM.

## 13. Acceptance criteria

- Build Release bez błędów/ostrzeżeń, z Build ID z `build-state.json`.
- Testy jednostkowe (67) przechodzą.
- Harness SFTP (29 kontroli) przechodzi.
- Zrzuty headless z nową ikoną.
- Brak sekretów w Git.
- Owner akceptuje etap przed pushem.

## 14. Known issues, assumptions and open decisions

- Drag-and-drop z Eksploratorem Windows niezweryfikowany ręcznie.
- SFTP w GUI po prawdziwym logowaniu niepotwierdzone.
- DPI/dotyk/czytnik ekranu niekompletne.
- Linux: całkowicie poza zakresem 1.0 — buildy, testy, poprawki i pakiety możliwe dopiero jako aktualizacja po RTM.
- Dotyk/rysik: poprawki Etapu T wymagają ręcznej weryfikacji na Surface Go 2.
- Brak pauzy/wznawiania i trwałości kolejki.
- Brak zdalnych plików wirtualnych SFTP.
- Nadpisanie SFTP wymaga POSIX rename.
- RSA/Ed25519 i realny OpenSSH do weryfikacji.

## 15. Project-specific rules and approvals

- Odchylenia Design (patrz 5.6) są wymuszone przez właściciela i udokumentowane.
- Brak sidebara (górne karty) — decyzja właściciela.
- Start: pasek akcji u góry (przyciski szybkie / szukajka / +), Ulubione w siatce 3/2/1 kolumn (kafle bez gwiazdek, ⋯ po najechaniu), Ostatnio otwierane jako wiersze bez paneli. Popup lokalizacji w kolorach motywu.
- Styl 2026-12-29: płaski pasek tytułu i dialogów 36 DIP bez przezroczystości, karty płaskie o prostych narożnikach w górnej belce, konturowe ikony wielokolorowe tam gdzie to sensowne, paleta bez zmian.
- W widoku Split każda sekcja ma przycisk X zamykający dokładnie tę sekcję (druga staje się jedyną na całą szerokość); pojedynczy widok ma ikonę Split otwierającą drugą sekcję.
- Pojedynczy widok eksploratora bez karty/ramki — treść bezpośrednio na tle strony; Split bez kart, z pojedynczą niebieską linią (2 px, obszar chwytu 32 px) do zmiany proporcji.
- Pasek adresu: połączone pole (dropdown dysku/root + separator + breadcrumb) bez powtarzania roota; klikalne segmenty, dwuklik lub Ctrl+L edytuje pełną ścieżkę. W katalogu głównym szary napis „Folder główny”. Nagłówek listy 32 DIP z wyśrodkowanym tekstem. Linia Split 1 px w kolorze `Line` (jak ramka pod paskiem kart), obszar chwytu 32 px.
- Układ 2026-12-29: w belce okna tylko logo + akcje plikowe (Nowy — menu folder/plik bez chevrona, wytnij/kopiuj/wklej/zmień/usuń, w Split kopiuj/przenieś do drugiego panelu); po prawej lupa (rozwija pole szukania w belce, Ctrl+F), ustawienia i przyciski okna. Ikona oka jest w pasku adresu każdego panelu (za ścieżką): aktywna niebieska z promieniami, nieaktywna szara bez promieni; przełącza ukryte pliki tego panelu. Karty w osobnym pasku pod belką; pasek adresu (z kompaktowym dyskiem) pod kartami. Brak osobnych wierszy filtrów i paska akcji.
- Windows 11 x64 (desktop + Surface Go 2 150%) jest głównym celem; Linux odłożony na po RTM (decyzja 2026-12-25).
- Numeracja: Build ID `YYMMDDNNN` dla każdej kompilacji, faza RC; pierwszy RTM 1.0.0; brak `0.x` (decyzja 2026-12-25).
- Zwykłe buildy w `bin/`/`obj/`; brak folderu `Releases/` dla zwykłych buildów i brak paczek bez akceptacji.
- Marginesy 15 px — decyzja właściciela.
- Ikona aplikacji odświeżona z zestawu `Icons` (2026-12-04).
- Stara paczka `Releases/Courier-0.5.0-beta.1-...zip` usunięta; paczki milestonowe po akceptacji, z nazwą `Courier-<Phase>-<BuildID>`; paczki RC publikowane jako ZIP `Courier-RC-<BuildID>-windows-x64-<tryb>.zip`.
- AGENTS.md Courier: zapytanie o GitHub po każdym etapie; brak artefaktów/sekretów w Git.
- Approval required before: push, tag, release, package, real server use, destructive ops outside fixture.
