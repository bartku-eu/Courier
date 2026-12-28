<p align="center">
  <img src="assets/images/courier.png" width="128" alt="Courier" />
</p>

<h1 align="center">Courier</h1>

<p align="center">
  <strong>PL:</strong> Wielokartowy menedżer plików lokalnych i SFTP dla Windows — dwa panele, kolejka transferów, zapisane lokalizacje i bezpieczne połączenia.<br />
  <strong>EN:</strong> A multi-tab local and SFTP file manager for Windows — dual panes, transfer queue, saved locations and secure connections.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261225003</strong> · Windows 11 x64 (desktop + Surface Go 2 at 150%); first RTM: <strong>1.0.0</strong>
</p>

## Zrzuty ekranu / Screenshots

| Start — ciemny / dark | Eksplorator / Explorer |
| --- | --- |
| ![Start](docs/screenshots/01-start-dark.png) | ![Eksplorator](docs/screenshots/02-explorer-dark.png) |

| Podzielony widok / Split | Kolejka transferów / Transfer queue |
| --- | --- |
| ![Split](docs/screenshots/03-split-dark.png) | ![Kolejka](docs/screenshots/06-transfer-queue-dark.png) |

Pozostałe / more: [zapisane lokalizacje / locations](docs/screenshots/04-locations-dark.png) · [ustawienia / settings](docs/screenshots/05-settings-dark.png) · [nowa lokalizacja SFTP / new SFTP location](docs/screenshots/07-new-location-sftp-dark.png) · [motyw jasny / light theme](docs/screenshots/08-start-light.png). Sposób generowania i ograniczenia renderowania: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Funkcje / Features

### Polski

- **Dwa niezależne panele:** każdy ma własną historię, filtr, sortowanie, ukryte pliki i zaznaczenie; obsługa lokalnych dysków i folderów oraz SFTP.
- **Operacje plikowe:** tworzenie folderów, kopiowanie plików i folderów, przenoszenie, zmiana nazwy, usuwanie do Kosza Windows; rozwiązywanie konfliktów (pytaj, pomiń, nowa nazwa, nadpisz plik).
- **Karty i skróty:** `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, wewnętrzny schowek `Ctrl+C/X/V`, `F2` zmiana nazwy, `Delete` do kosza, `F5` odświeżenie.
- **Przeciąganie:** przenoszenie zaznaczonych plików do drugiego panelu (kopia do folderu z paska ścieżki, także SFTP↔lokalny i SFTP↔SFTP); lokalne pliki korzystają z natywnego przeciągania Windows do/z Eksploratora.
- **SFTP:** zapisane profile, połączenia z hasłem lub kluczem, weryfikacja klucza hosta przy pierwszym połączeniu (zmiana klucza blokuje połączenie), osobna sesja dla każdego panelu, rozłączanie i ponowne łączenie.
- **Kolejka transferów:** wspólna kolejka FIFO z rzeczywistymi bajtami, średnią prędkością, fazą, źródłem/celem i błędami; możliwość anulowania pojedynczych zadań lub całej kolejki.
- **Dane i bezpieczeństwo:** hasła i passphrase nigdy nie trafiają do JSON; opcjonalne zapamiętanie korzysta z Windows Credential Manager; konfiguracja w `%APPDATA%/Courier/state.json` z zapisem atomowym i kopią `.bak`.

### English

- **Two independent panes:** each with its own history, filter, sort order, hidden-file setting and selection; supports local disks/folders and SFTP.
- **File operations:** create folders, copy files and folders, move, rename, delete to the Windows Recycle Bin; conflict handling (ask, skip, new name, overwrite file).
- **Tabs and shortcuts:** `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, internal clipboard `Ctrl+C/X/V`, `F2` rename, `Delete` to trash, `F5` refresh.
- **Drag and drop:** drag selected files to the other pane (copies into the folder shown in its path bar, including SFTP↔local and SFTP↔SFTP); local files use native Windows drag and drop to/from Explorer.
- **SFTP:** saved profiles, password or key authentication, host-key verification on first connection (a changed key blocks the connection), a separate session per pane and reconnect/disconnect.
- **Transfer queue:** shared FIFO queue with actual bytes, average speed, phase, source/destination and errors; cancel individual items or the whole queue.
- **Data and security:** passwords and passphrases never go into JSON; optional remembering uses Windows Credential Manager; state lives in `%APPDATA%/Courier/state.json` with atomic writes and a `.bak` copy.

## Technologia / Tech stack

| Obszar / Area | Szczegóły / Details |
| --- | --- |
| Język / Language | C# / .NET 10 |
| UI | Avalonia 11.3.22, Windows 11 x64 |
| SFTP | SSH.NET, Windows Credential Manager |
| Build | `YYMMDDNNN` w `build-state.json`; obecnie / current `Beta · Build 261225003`; pierwszy RTM / first RTM `1.0.0` |

## Uruchomienie / Getting started

**PL:** Wymagany .NET 10 SDK. `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release`, `dotnet run --project src/Courier.Desktop`. Build automatycznie przydziela nowy Build ID. W aplikacji wybierz folder, dysk lub wpisz ścieżkę; pliki można też przeciągać między panelami.

**EN:** Requires the .NET 10 SDK. Run `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release`, `dotnet run --project src/Courier.Desktop`. The build allocates a new Build ID automatically. In the app choose a folder, drive or type a path; files can also be dragged between panes.

Ręczna alokacja / manual allocation: `python3 tools/allocate_build_id.py --phase Beta`. Izolowany profil testowy / isolated test profile: `Courier.Desktop.exe --data-dir <folder>`.

## Ograniczenia / Limitations

- **PL:** Rozwijane wyłącznie Windows 11 x64; Linux odłożony do czasu po RTM. Integracja z osobnym oknem Eksploratora wymaga jeszcze ręcznej weryfikacji. SFTP nie ma kosza, pauzy, wznawiania ani automatycznego ponawiania; nadpisywanie pliku zdalnego wymaga rozszerzenia `posix-rename@openssh.com`. Foldery nie są scalane ani nadpisywane. Paczki milestonowe dopiero po akceptacji właściciela; brak instalatora i podpisu.
- **EN:** Windows 11 x64 only; Linux is deferred until after RTM. Native drag and drop with a separate Explorer window still needs manual verification. SFTP has no trash, pause, resume or automatic retry; overwriting a remote file requires `posix-rename@openssh.com`. Folders are never merged or overwritten. Milestone packages require owner approval; no installer or code signing yet.

## Dokumentacja / Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/PROGRESS.md](docs/PROGRESS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) · [docs/TEST_PLAN.md](docs/TEST_PLAN.md)

## Licencja / License

MIT — zobacz [LICENSE](LICENSE). / MIT — see [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
