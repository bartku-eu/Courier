# Courier

Wielokartowy menedżer plików lokalnych i SFTP. Obecna wersja lokalna: **0.4.0-preview.1**, etap 4. C#/.NET 10, Avalonia 11.3.22, Windows x64.

## Uruchomienie lokalne

Wymagany .NET 10 SDK do budowania.

- `dotnet restore`
- `dotnet build -c Release`
- `dotnet test -c Release`
- `dotnet run --project src/Courier.Desktop`

W aplikacji wybierz folder, dysk lub wpisz ścieżkę. Każdy panel ma niezależną historię, filtr, sortowanie, ukryte pliki i zaznaczenie.

## Obsługiwane operacje

Listowanie, tworzenie folderów, kopiowanie plików i folderów, przenoszenie, zmiana nazwy, kosz Windows. Konflikty: pytaj, pomiń, nowa nazwa, nadpisz plik. Foldery nie są scalane ani nadpisywane — wybierz pominięcie lub nową nazwę. Dowiązania są widoczne, ale nawigacja i operacje przez dowiązania są blokowane.

Ctrl+C/X/V używa wewnętrznego schowka aplikacji (między panelami i kartami); Ctrl+A w liście zaznacza pliki. F2 zmienia nazwę, Delete przenosi do kosza. Ctrl+T/W/Tab obsługuje karty.

Usunięcie i przeniesienie wymagają potwierdzenia. Kosz jest dostępny na Windows; poza Windows nie ma cichego zastąpienia trwałym usunięciem. System może dodatkowo zapytać o operację kosza (np. na dyskach sieciowych).

## Stan i ograniczenia

Trwałe lokalizacje, ulubione, historia folderów i preferencje są dostępne. Profile lokalne i SFTP można dodawać, edytować, duplikować i usuwać z listy lokalizacji. Profile SFTP obsługują rzeczywiste połączenia. Pierwszy klucz hosta wymaga porównania fingerprintu i potwierdzenia; zmiana klucza blokuje połączenie. Hasła i passphrase nigdy nie trafiają do JSON; opcjonalne zapamiętanie korzysta z Windows Credential Manager. Pełna kolejka transferów pozostaje kolejnym etapem. Wykonywana jest jedna operacja na raz. Zakończone elementy partii pozostają na miejscu po anulowaniu; nie ma obietnicy wznowienia ani wycofania całej partii. Przeniesienie w obrębie dysku używa systemowej zmiany ścieżki. Między dyskami: kopia tymczasowa, zatwierdzenie celu, weryfikacja metadanych źródła, kosz źródła; błąd końcowej fazy pozostawia kopię i źródło oraz zgłasza błąd. Nie jest to transakcja obejmująca zewnętrzne zmiany plików.

Rozwijamy wyłącznie lokalny build Windows. Zgodnie z decyzją użytkownika nie tworzymy ZIP-ów, artefaktów wydawniczych ani releases do ukończenia projektu. CI wyłącznie kompiluje i testuje.

Szczegółowy raport: [docs/PROGRESS.md](docs/PROGRESS.md).

## Dane użytkownika

Konfiguracja: `%APPDATA%/Courier/state.json` na Windows (ApplicationData/XDG na innych platformach). Zapis atomowy z kopią `.bak`, migracją formatu i ochroną przed nadpisaniem nowszych danych. W razie wykrycia zmian z innej instancji starsze okno wymaga ponownego uruchomienia.

Do izolowanych testów można uruchomić `Courier.Desktop.exe --data-dir D:/PROJECTS/Courier/artifacts/stage3-smoke`. Nie używać tego profilu do danych produkcyjnych.

## SFTP

Otwórz zapisany profil albo wybierz go z ikony folderu/serwera w panelu. Hasło lub passphrase podaje się przy połączeniu; zapis w magazynie Windows jest opcjonalny. Każdy panel ma osobną sesję. Menu lokalizacji panelu zawiera rozłączenie i ponowne połączenie. SFTP nie ma kosza — trwałe usuwanie jest zawsze potwierdzane.

Nadpisywanie pliku SFTP wymaga rozszerzenia `posix-rename@openssh.com`. Przy braku rozszerzenia cel nie jest usuwany. Nie ma jeszcze wznowienia ani pełnej kolejki transferów. Zobacz [raport](docs/PROGRESS.md), [zależności](docs/DEPENDENCIES.md) i [plan testów](docs/TEST_PLAN.md).
