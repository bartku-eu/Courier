# Courier

Wielokartowy menedżer plików lokalnych i SFTP. Wersja 0.1.0-preview.3 to prototyp wizualny etapu 1, inspirowany UI.png, z dołączonym logo i ikoną.

Wszystkie lokalizacje, pliki i transfery są oznaczonym demo. Aplikacja nie łączy się z serwerami i nie wykonuje operacji na plikach użytkownika. Formularz nie zapisuje haseł.

Wymagania: Windows x64 i .NET 10 Runtime. Budowanie: `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release`. Uruchomienie: `dotnet run --project src/Courier.Desktop`.

W prototypie: Start, karty, eksplorator, Split z niezależną historią, formularz lokalizacji, podgląd ustawień, motywy, częściowa wersja angielska i demonstracyjne transfery.

Etap 2 wymaga akceptacji wyglądu. Szczegóły i ograniczenia: docs/PROGRESS.md.
