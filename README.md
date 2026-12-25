# Courier

![Courier](assets/images/courier.png)

Wielokartowy menedżer plików lokalnych i SFTP. Faza **Beta**; każda kompilacja otrzymuje **Build ID** `YYMMDDNNN` (np. `261225002`). Pierwszy RTM: `1.0.0`. C#/.NET 10, Avalonia 11.3.22, Windows 11 x64 (desktop + Surface Go 2 150%). Linux odłożony na po RTM.

## Zrzuty ekranu

| Start (ciemny) | Eksplorator |
| --- | --- |
| ![Start](docs/screenshots/01-start-dark.png) | ![Eksplorator](docs/screenshots/02-explorer-dark.png) |

| Split | Kolejka transferów |
| --- | --- |
| ![Split](docs/screenshots/03-split-dark.png) | ![Kolejka](docs/screenshots/06-transfer-queue-dark.png) |

Pozostałe: [zapisane lokalizacje](docs/screenshots/04-locations-dark.png), [ustawienia](docs/screenshots/05-settings-dark.png), [nowa lokalizacja SFTP](docs/screenshots/07-new-location-sftp-dark.png), [motyw jasny](docs/screenshots/08-start-light.png). Sposób generowania i ograniczenia renderowania: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Uruchomienie lokalne

Wymagany .NET 10 SDK do budowania.

- `dotnet restore`
- `dotnet build -c Release` — projekt automatycznie wywołuje `tools/allocate_build_id.py` i zapisuje nowy Build ID w `build-state.json`
- `dotnet test -c Release`
- `dotnet run --project src/Courier.Desktop`

Ręczna alokacja (opcjonalna): `python3 tools/allocate_build_id.py --phase Beta` (na Windows `python`). Build ID jest w tytule okna i w O aplikacji (`Beta · Build <ID>`). `build-state.json` jest wersjonowany w Git.

W aplikacji wybierz folder, dysk lub wpisz ścieżkę. Każdy panel ma niezależną historię, filtr, sortowanie, ukryte pliki i zaznaczenie.

## Obsługiwane operacje

Listowanie, tworzenie folderów, kopiowanie plików i folderów, przenoszenie, zmiana nazwy, kosz Windows. Konflikty: pytaj, pomiń, nowa nazwa, nadpisz plik. Foldery nie są scalane ani nadpisywane — wybierz pominięcie lub nową nazwę. Dowiązania są widoczne, ale nawigacja i operacje przez dowiązania są blokowane.

Ctrl+C/X/V używa wewnętrznego schowka aplikacji (między panelami i kartami); Ctrl+A w liście zaznacza pliki. F2 zmienia nazwę, Delete przenosi do kosza. Ctrl+T/W/Tab obsługuje karty. F5 odświeża listę.

Przeciągnij zaznaczone pliki do drugiego panelu: zawsze jest to kopia do folderu widocznego w jego pasku ścieżki (także SFTP↔lokalny i SFTP↔SFTP). Panel docelowy zostaje podświetlony. Upuszczenie na wiersz folderu także używa folderu z paska, nie otwiera tego wiersza. Do przenoszenia użyj Wytnij/Wklej lub ikony przeniesienia z potwierdzeniem. Lokalne pliki korzystają z natywnego przeciągania Windows do/z Eksploratora; zdalne najpierw pobierz do lokalnego panelu. Integracja z osobnym oknem Eksploratora wymaga jeszcze ręcznej weryfikacji.

Usunięcie i przeniesienie wymagają potwierdzenia. Kosz jest dostępny na Windows; poza Windows nie ma cichego zastąpienia trwałym usunięciem. System może dodatkowo zapytać o operację kosza (np. na dyskach sieciowych).

## Stan i ograniczenia

Trwałe lokalizacje, ulubione, historia folderów i preferencje są dostępne. Profile lokalne i SFTP można dodawać, edytować, duplikować i usuwać z listy lokalizacji. Profile SFTP obsługują rzeczywiste połączenia. Pierwszy klucz hosta wymaga porównania fingerprintu i potwierdzenia; zmiana klucza blokuje połączenie. Hasła i passphrase nigdy nie trafiają do JSON; opcjonalne zapamiętanie korzysta z Windows Credential Manager. Transfery trafiają do jednej kolejki FIFO wspólnej dla kart. Jeden element jest wykonywany, kolejne oczekują; można dodawać nowe i anulować pojedyncze lub wszystkie. Panel pokazuje rzeczywiste bajty, średnią prędkość, fazę, źródło/cel i błędy. Zakończone elementy partii pozostają na miejscu po anulowaniu; nie ma obietnicy wznowienia ani wycofania całej partii. Przeniesienie w obrębie dysku używa systemowej zmiany ścieżki. Między dyskami: kopia tymczasowa, zatwierdzenie celu, weryfikacja metadanych źródła, kosz źródła; błąd końcowej fazy pozostawia kopię i źródło oraz zgłasza błąd. Nie jest to transakcja obejmująca zewnętrzne zmiany plików.

Rozwijamy wyłącznie Windows 11 x64 (desktop + Surface Go 2 przy 150% skalowaniu). Linux odłożony na po RTM. Paczki milestonowe przygotowujemy dopiero po jawnej akceptacji właściciela; w tym cyklu bez instalatora, podpisu i GitHub Release. CI wyłącznie kompiluje i testuje.

## Buildy i paczki

- Zwykłe buildy trafiają wyłącznie do standardowych `bin/` i `obj/`; nie kopiujemy ich do `Releases/` i nie tworzymy ZIP-ów.
- Paczkę milestonową (folder `Releases/Courier-Beta-<BuildID>/`) przygotowujemy dopiero po jawnej akceptacji właściciela, zgodnie z `Release.md`. Folder `Releases/` nie jest utrzymywany dla zwykłych buildów.

Szczegółowy raport: [docs/PROGRESS.md](docs/PROGRESS.md).

## Dane użytkownika

Konfiguracja: `%APPDATA%/Courier/state.json` na Windows (ApplicationData/XDG na innych platformach). Zapis atomowy z kopią `.bak`, migracją formatu i ochroną przed nadpisaniem nowszych danych. W razie wykrycia zmian z innej instancji starsze okno wymaga ponownego uruchomienia.

Do izolowanych testów można uruchomić `Courier.Desktop.exe --data-dir D:/PROJECTS/Courier/artifacts/stage3-smoke`. Nie używać tego profilu do danych produkcyjnych.

## SFTP

Otwórz zapisany profil albo wybierz go z ikony folderu/serwera w panelu. Hasło lub passphrase podaje się przy połączeniu; zapis w magazynie Windows jest opcjonalny. Każdy panel ma osobną sesję. Menu lokalizacji panelu zawiera rozłączenie i ponowne połączenie. SFTP nie ma kosza — trwałe usuwanie jest zawsze potwierdzane.

Nadpisywanie pliku SFTP wymaga rozszerzenia `posix-rename@openssh.com`. Przy braku rozszerzenia cel nie jest usuwany. Nie ma pauzy, wznowienia ani automatycznego ponawiania. Kolejka i jej historia są przechowywane tylko w bieżącej sesji. Po zerwaniu SFTP anuluj oczekujące zadania tej sesji, połącz panel ponownie i zleć kopię od początku. Zobacz [raport](docs/PROGRESS.md), [zależności](docs/DEPENDENCIES.md) i [plan testów](docs/TEST_PLAN.md).
