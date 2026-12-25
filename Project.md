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
- **Starting version:** 0.1.0-pre-alpha.1 (historycznie 0.1.0-preview.1)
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
- Własna belka AcrylicBlur, kolorowe przyciski okna, zakrzywione aktywne karty, ukrywane scrollbary.
- Karty na belce, Split z przezroczystym uchwytem, marginesy/odstęp 15 px.
- DPI 100–200% do weryfikacji.

### 5.6 Project-specific design exceptions
- Min okno 600×440 (standard 640×420) — wymuszone przez właściciela.
- Title bar 44 DIP (standard 40).
- Padding 15 px (standard 20/16).
- Radius 12/8 (standard 10/6).
- Typografia 36/20/14/13/12 (standard 22/16/14/13/12/11).
- Tokeny semantyczne zastąpione brushami zależnymi od `dark`.
- Brak sidebara (górne karty).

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

- About: logo, „Courier 0.5.0-beta.1”, etap 5 Beta, build (`InformationalVersion`), OS, ścieżka danych.
- Brak linków social/support (placeholdery do dodania).

## 9. Technology and architecture

- C# / .NET 10, Avalonia 11.3.22, SSH.NET 2026.0.0.
- Bez DI i pełnego MVVM; `ShellViewModel` lekki; `MainWindow` partial koordynuje.
- `LocalFileProvider.Comparison` decyduje o case sensitivity.
- Async I/O bez blokowania UI; stan przechwytywany przed `await`.
- `Render()` często pełne; kolejka odświeża się co 200 ms.

## 10. Platforms and deployment

- Development: Windows x64, Release, framework-dependent.
- **Wersja 1.0 (RTM): wyłącznie Windows x64** (Windows 10/11). Linux nie jest budowany ani testowany w obecnym cyklu; buildy/testy/poprawki i pakiety linuxowe odłożone na przyszłość po 1.0.
- Kosz i Credential Manager: Windows. Linux nie jest deklarowany jako wspierany w 1.0.
- Paczki: lokalne foldery `Releases/`, bez ZIP przed RTM (odstępstwo: Beta ZIP na polecenie właściciela).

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
| 6 | Beta/RC | hardening Windows, DPI, dostępność, dotyk (Surface Go 2) |

Etap 5 ukończony (0.5.0-beta.1). Następny: stabilizacja RC/RTM.

## 13. Acceptance criteria

- Build Release bez błędów/ostrzeżeń.
- Testy jednostkowe (64) przechodzą.
- Harness SFTP (29 kontroli) przechodzi.
- Zrzuty headless z nową ikoną.
- Brak sekretów w Git.
- Owner akceptuje etap przed pushem.

## 14. Known issues, assumptions and open decisions

- Drag-and-drop z Eksploratorem Windows niezweryfikowany ręcznie.
- SFTP w GUI po prawdziwym logowaniu niepotwierdzone.
- DPI/dotyk/czytnik ekranu niekompletne.
- Linux: poza zakresem 1.0 — buildy, testy, poprawki i pakiety odłożone na przyszłość.
- Dotyk/rysik: poprawki Etapu T wymagają ręcznej weryfikacji na Surface Go 2.
- Brak pauzy/wznawiania i trwałości kolejki.
- Brak zdalnych plików wirtualnych SFTP.
- Nadpisanie SFTP wymaga POSIX rename.
- RSA/Ed25519 i realny OpenSSH do weryfikacji.

## 15. Project-specific rules and approvals

- Odchylenia Design (patrz 5.6) są wymuszone przez właściciela i udokumentowane.
- Brak sidebara (górne karty) — decyzja właściciela.
- Wersja 1.0 wyłącznie Windows x64; Linux odłożony na przyszłość (decyzja 2026-12-24).
- Marginesy 15 px — decyzja właściciela.
- Ikona aplikacji odświeżona z zestawu `Icons` (2026-12-04).
- Paczka Beta ZIP utworzona na wyraźne polecenie właściciela (odstępstwo od standardu no-ZIP).
- AGENTS.md Courier: zapytanie o GitHub po każdym etapie; brak artefaktów/sekretów w Git.
- Approval required before: push, tag, release, package, real server use, destructive ops outside fixture.
