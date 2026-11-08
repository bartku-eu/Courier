# Courier

Wielokartowy menedżer plików lokalnych i docelowo SFTP. Obecna wersja lokalna: **0.2.0-preview.1**, etap 2. C#/.NET 10, Avalonia 11.3.22, Windows x64.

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

SFTP, trwałe lokalizacje i preferencje oraz pełna kolejka transferów są kolejnymi etapami. Wykonywana jest jedna operacja na raz. Zakończone elementy partii pozostają na miejscu po anulowaniu; nie ma obietnicy wznowienia ani wycofania całej partii. Przeniesienie w obrębie dysku używa systemowej zmiany ścieżki. Między dyskami: kopia tymczasowa, zatwierdzenie celu, weryfikacja metadanych źródła, kosz źródła; błąd końcowej fazy pozostawia kopię i źródło oraz zgłasza błąd. Nie jest to transakcja obejmująca zewnętrzne zmiany plików.

Rozwijamy wyłącznie lokalny build Windows. Zgodnie z decyzją użytkownika nie tworzymy ZIP-ów, artefaktów wydawniczych ani releases do ukończenia projektu. CI wyłącznie kompiluje i testuje.

Szczegółowy raport: [docs/PROGRESS.md](docs/PROGRESS.md).
