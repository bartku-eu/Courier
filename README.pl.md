<p align="center">
  <img src="assets/images/courier.png" width="128" alt="Courier" />
</p>

<h1 align="center">Courier</h1>

<p align="center">
  Wielokartowy menedżer plików lokalnych i SFTP dla Windows — dwa panele, kolejka transferów, zapisane lokalizacje i bezpieczne połączenia.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230057</strong> · Windows 11 x64 (desktop + Surface Go 2 przy 150%); pierwszy RTM: <strong>1.0.0</strong>
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Zrzuty ekranu

| Start — ciemny | Eksplorator |
| --- | --- |
| ![Start](docs/screenshots/01-start-dark.png) | ![Eksplorator](docs/screenshots/02-explorer-dark.png) |

| Podzielony widok | Kolejka transferów |
| --- | --- |
| ![Podzielony widok](docs/screenshots/03-split-dark.png) | ![Kolejka transferów](docs/screenshots/06-transfer-queue-dark.png) |

| Ustawienia — ogólne | Ustawienia — wygląd |
| --- | --- |
| ![Ustawienia](docs/screenshots/05-settings-dark.png) | ![Ustawienia — wygląd](docs/screenshots/14-settings-appearance-dark.png) |

Pozostałe: [zapisane lokalizacje](docs/screenshots/04-locations-dark.png) · [ustawienia — skróty](docs/screenshots/15-settings-shortcuts-dark.png) · [ustawienia — połączenia](docs/screenshots/16-settings-connections-dark.png) · [ustawienia — o aplikacji](docs/screenshots/17-settings-about-dark.png) · [ustawienia — o aplikacji (jasny)](docs/screenshots/20-settings-about-light.png) · [ustawienia — motyw jasny](docs/screenshots/18-settings-light.png) · [nowa lokalizacja SFTP](docs/screenshots/07-new-location-sftp-dark.png) · [nowa karta](docs/screenshots/12-new-tab-dark.png) · [wiele kart / strzałki przewijania](docs/screenshots/13-many-tabs-dark.png) · [split — zakładki paneli](docs/screenshots/19-split-tabs-dark.png) · [motyw jasny](docs/screenshots/08-start-light.png). Sposób generowania i ograniczenia renderowania: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Funkcje

- **Dwa niezależne panele:** każdy ma własny pasek zakładek (własne karty, aktywną kartę, przewijanie overflow i „+”), historię, filtr, sortowanie, ukryte pliki i zaznaczenie; przeciągnięcie karty na prawą połowę belki lub menu kontekstowe tworzy Split, a zamknięcie ostatniej karty prawego panelu zwija podział; obsługa lokalnych dysków i folderów oraz SFTP.
- **Operacje plikowe:** tworzenie folderów, kopiowanie plików i folderów, przenoszenie, zmiana nazwy, usuwanie do Kosza Windows; rozwiązywanie konfliktów (pytaj, pomiń, nowa nazwa, nadpisz plik).
- **Karty i skróty:** stałe karty 180×36 DIP z akcentowym podkreśleniem, strzałki przewijania o 180 DIP (nieaktywne na krańcach), przewijanie kółkiem myszy i gestem poziomym oraz automatyczne przewijanie do aktywnej karty; `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, wewnętrzny schowek `Ctrl+C/X/V`, `F2` zmiana nazwy, `Delete` do kosza, `F5` odświeżenie.
- **Wygląd i ustawienia:** płaska, nieprzezroczysta belka z natywnie zaokrąglonymi oknami i dialogami przez DWM Windows 11 (przeciąganie, zmiana rozmiaru, snap, cień i maksymalizacja/przywrócenie zachowane) oraz 1 DIP hairline na zakładkach, menu, popupach i tooltipach; karty 4 DIP z paddingiem 16 DIP; przeprojektowany panel ustawień z kartami, własnymi przełącznikami 44×24 DIP, kafelkami motywu i sześcioma sekcjami (Ogólne, Wygląd, Transfery, Połączenia, Skróty, O aplikacji); dwuczęściowy panel O aplikacji pokazuje osobne pola Wersja i Build, twórcę BARTKU.EU oraz linki do strony i GitHuba (Facebook/X wkrótce); interfejs PL/EN z motywem jasnym, ciemnym i systemowym.
- **Przeciąganie:** przenoszenie zaznaczonych plików do drugiego panelu (kopia do folderu z paska ścieżki, także SFTP↔lokalny i SFTP↔SFTP); lokalne pliki korzystają z natywnego przeciągania Windows do/z Eksploratora.
- **SFTP:** zapisane profile, połączenia z hasłem lub kluczem, weryfikacja klucza hosta przy pierwszym połączeniu (zmiana klucza blokuje połączenie), osobna sesja dla każdego panelu, rozłączanie i ponowne łączenie.
- **Kolejka transferów:** wspólna kolejka FIFO z rzeczywistymi bajtami, średnią prędkością, fazą, źródłem/celem i błędami; możliwość anulowania pojedynczych zadań lub całej kolejki.
- **Dane i bezpieczeństwo:** hasła i passphrase nigdy nie trafiają do JSON; opcjonalne zapamiętanie korzysta z Windows Credential Manager; konfiguracja w `%APPDATA%/Courier/state.json` z zapisem atomowym i kopią `.bak`.

## Technologia

| Obszar | Szczegóły |
| --- | --- |
| Język | C# / .NET 10 |
| UI | Avalonia 11.3.22, Windows 11 x64 |
| SFTP | SSH.NET, Windows Credential Manager |
| Build | `YYMMDDNNN` w `build-state.json`; obecnie `RC · Build 261230057`; pierwszy RTM `1.0.0` |

## Uruchomienie

Wymagany .NET 10 SDK. `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release` (testy jednostkowe oraz testy UI headless Avalonia w `tests/Courier.UiTests`) i `dotnet run --project src/Courier.Desktop`. Build automatycznie przydziela nowy Build ID. W aplikacji wybierz folder, dysk lub wpisz ścieżkę; pliki można też przeciągać między panelami. Zrzuty ekranu do dokumentacji: `dotnet run --project tools/Courier.Screenshots -c Release -- docs/screenshots`.

Ręczna alokacja: `python3 tools/allocate_build_id.py --phase RC`. Izolowany profil testowy: `Courier.Desktop.exe --data-dir <folder>`.

## Wydania

Aktualny kandydat RC: **RC · Build 261230057** — [GitHub Releases](https://github.com/bartku-eu/Courier/releases/tag/rc-261230057).

| Paczka | Platforma | Tryb | Wymagania |
| --- | --- | --- | --- |
| [`Courier-RC-261230057-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/Courier-RC-261230057-windows-x64-framework-dependent.zip) | Windows 11 x64 | Framework-dependent | Wymaga .NET 10 Desktop Runtime (x64) |
| [`Courier-RC-261230057-windows-x64-self-contained.zip`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/Courier-RC-261230057-windows-x64-self-contained.zip) | Windows 11 x64 | Self-contained | Nie wymaga instalacji .NET |

Sumy kontrolne: [`SHA256SUMS.txt`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/SHA256SUMS.txt). Wszystkie paczki są załączone do [GitHub Release](https://github.com/bartku-eu/Courier/releases/tag/rc-261230057).

Rozpakuj ZIP i uruchom `Courier.Desktop.exe`. To testowe paczki RC: bez instalatora i bez podpisu kodu. RC jest kandydatem i nie zastępuje przyszłego wydania RTM 1.0.0.

## Ograniczenia

- Rozwijane wyłącznie Windows 11 x64; Linux odłożony do czasu po RTM. Integracja z osobnym oknem Eksploratora wymaga jeszcze ręcznej weryfikacji. Automatyczne testy UI działają w trybie headless; rzeczywiste renderowanie na Windows 11, zaokrąglone narożniki DWM, dotyk, czytnik ekranu i skalowanie 125–200% na Surface Go 2 wymagają jeszcze ręcznej weryfikacji. SFTP nie ma kosza, pauzy, wznawiania ani automatycznego ponawiania; nadpisywanie pliku zdalnego wymaga rozszerzenia `posix-rename@openssh.com`. Foldery nie są scalane ani nadpisywane. To kandydat RC (Windows 11 x64) opublikowany jako paczki ZIP framework-dependent i self-contained w GitHub Releases; brak instalatora i podpisu kodu.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/PROGRESS.md](docs/PROGRESS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) · [docs/TEST_PLAN.md](docs/TEST_PLAN.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
