<p align="center">
  <img src="assets/images/courier.png" width="128" alt="Courier" />
</p>

<h1 align="center">Courier</h1>

<p align="center">
  Wielokartowy menedżer plików lokalnych i SFTP dla Windows — dwa panele, kolejka transferów, zapisane lokalizacje i bezpieczne połączenia.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261225003</strong> · Windows 11 x64 (desktop + Surface Go 2 przy 150%); pierwszy RTM: <strong>1.0.0</strong>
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

Pozostałe: [zapisane lokalizacje](docs/screenshots/04-locations-dark.png) · [ustawienia](docs/screenshots/05-settings-dark.png) · [nowa lokalizacja SFTP](docs/screenshots/07-new-location-sftp-dark.png) · [motyw jasny](docs/screenshots/08-start-light.png). Sposób generowania i ograniczenia renderowania: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Funkcje

- **Dwa niezależne panele:** każdy ma własną historię, filtr, sortowanie, ukryte pliki i zaznaczenie; obsługa lokalnych dysków i folderów oraz SFTP.
- **Operacje plikowe:** tworzenie folderów, kopiowanie plików i folderów, przenoszenie, zmiana nazwy, usuwanie do Kosza Windows; rozwiązywanie konfliktów (pytaj, pomiń, nowa nazwa, nadpisz plik).
- **Karty i skróty:** `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, wewnętrzny schowek `Ctrl+C/X/V`, `F2` zmiana nazwy, `Delete` do kosza, `F5` odświeżenie.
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
| Build | `YYMMDDNNN` w `build-state.json`; obecnie `Beta · Build 261225003`; pierwszy RTM `1.0.0` |

## Uruchomienie

Wymagany .NET 10 SDK. `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release`, `dotnet run --project src/Courier.Desktop`. Build automatycznie przydziela nowy Build ID. W aplikacji wybierz folder, dysk lub wpisz ścieżkę; pliki można też przeciągać między panelami.

Ręczna alokacja: `python3 tools/allocate_build_id.py --phase Beta`. Izolowany profil testowy: `Courier.Desktop.exe --data-dir <folder>`.

## Ograniczenia

- Rozwijane wyłącznie Windows 11 x64; Linux odłożony do czasu po RTM. Integracja z osobnym oknem Eksploratora wymaga jeszcze ręcznej weryfikacji. SFTP nie ma kosza, pauzy, wznawiania ani automatycznego ponawiania; nadpisywanie pliku zdalnego wymaga rozszerzenia `posix-rename@openssh.com`. Foldery nie są scalane ani nadpisywane. Paczki milestonowe dopiero po akceptacji właściciela; brak instalatora i podpisu.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/PROGRESS.md](docs/PROGRESS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) · [docs/TEST_PLAN.md](docs/TEST_PLAN.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
