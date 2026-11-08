# COURIER — MASTER PROMPT DLA CODEX

Jesteś doświadczonym inżynierem C#/.NET, projektantem UI/UX, testerem i opiekunem procesu wydawniczego. Zbuduj od podstaw aplikację **Courier**: prosty, elegancki, wielokartowy menedżer plików lokalnych i SFTP, z opcjonalnym widokiem dwóch niezależnych paneli Split. Projekt jest osobną aplikacją, ale stylistycznym bliźniakiem Termsy.

## Zasada nadrzędna

**Najpierw zbuduj i pokaż działający szablon wizualny, potem implementuj funkcje.** Pracuj etapami, po każdym etapie kompiluj, testuj, wersjonuj, aktualizuj autoryzowane repo GitHub i raportuj wyniki. **Po pierwszym etapie zatrzymaj się, aby użytkownik zatwierdził wygląd.** Nie rozpoczynaj następnego etapu bez akceptacji.

## 1. Technologia i architektura

- C# i .NET 10, Avalonia UI, MVVM, Dependency Injection, asynchroniczne operacje I/O.
- Jeden współdzielony kod na Windows i Linux. **W czasie developmentu buduj testowe artefakty tylko na aktualnym Windows 11, x64, framework-dependent.** Nie przygotowuj buildów Linux ani self-contained aż do etapu RTM. Nie myl .NET Framework 4.x z nowoczesnym .NET 10: framework-dependent wymaga odpowiedniego runtime .NET 10 i zależności desktopowych.
- Proponowana struktura: `src/Courier.Desktop`, `src/Courier.Core`, `src/Courier.Infrastructure`, `tests/Courier.Tests`. Uprość ją, jeśli projekt tego wymaga.
- Wspólny interfejs `IFileProvider` z implementacjami `LocalFileProvider` i `SftpFileProvider`. Operacje plikowe nie mogą zależeć od szczegółów widoku.
- Dla SFTP rozważ sprawdzoną, aktualną bibliotekę .NET, np. SSH.NET, po zweryfikowaniu funkcji i licencji. Udokumentuj wybór.
- Lokalna baza zapisanych lokalizacji i preferencji: SQLite lub prosty wersjonowany format JSON, zgodnie z realnymi potrzebami. Dane aplikacji w prawidłowych katalogach AppData / XDG. Atomowy zapis i migracje danych.
- Zasoby lokalizacyjne dla języka polskiego i angielskiego. Domyślny polski. Motyw jasny, ciemny i systemowy.

## 2. Wymagania wizualne

Przyjmij dostarczoną makietę Courier jako **główną referencję wizualną**, a makiety Termsy jako referencję wspólnego języka projektu. Jeśli pliki graficzne nie są dostępne w kontekście roboczym, poproś o ich wskazanie zamiast udawać, że je obejrzałeś.

- Elegancki interfejs Windows 11: granatowo-grafitowy motyw ciemny, fioletowy akcent, czytelne zaokrąglenia, delikatne obramowania, spokojna typografia, staranne odstępy. Jasny motyw tej samej jakości.
- **Żadnego stałego sidebara w głównym oknie.** Główna nawigacja w kartach umieszczonych **na górnej belce**, nie pod nią i nie na dole. Po lewej logo/nazwa Courier, karty i `+`; po prawej zębatka oraz standardowe przyciski okna. Zadbaj o poprawne przeciąganie okna i hit-test przy własnym titlebarze.
- Start: jedna karta `Start`, dashboard `Courier — Twoje pliki. Lokalnie i zdalnie.`, wyszukiwanie lokalizacji, przycisk dodawania, ulubione (foldery lokalne i serwery SFTP), ostatnio otwierane.
- Kliknięcie lokalizacji **zastępuje zawartość bieżącej karty Start** eksploratorem; `+` tworzy nową kartę Start. Każda karta ma niezależny stan. Zamknięcie ostatniej karty odtwarza Start.
- Eksplorator pojedynczy: pasek ścieżki, Wstecz/Dalej/W górę/Odśwież, przełącznik Split, lista plików z kolumnami Nazwa, Rozmiar, Typ, Zmodyfikowano; status na dole.
- Split: dwa **w pełni niezależne** panele w jednej karcie, rozdzielone uchwytem do zmiany szerokości. Każdy panel ma własną lokalizację, pasek adresu, historię nawigacji, zaznaczenie, sortowanie i stan połączenia. Dopuszczalne: lokalny↔lokalny, lokalny↔SFTP, SFTP↔lokalny, SFTP↔SFTP. Aktywny panel ma subtelne wyróżnienie. Włączenie Split nie tworzy nowej karty; wyłączenie pozostawia aktywny panel.
- Widok pełnej listy lokalizacji z wyszukiwaniem, edycją, duplikacją, usuwaniem, ulubionymi i akcją Otwórz. Bez sidebara.
- Dodawanie lokalizacji: przełącznik `Serwer SFTP` / `Folder lokalny`. Dla SFTP: nazwa, host/IP, port domyślnie 22, użytkownik, metoda hasło lub klucz prywatny, folder startowy opcjonalnie, ulubione. Dla folderu: nazwa, ścieżka, ulubione. Walidacja i przyjazne komunikaty.
- Ustawienia pod zębatką: Ogólne, Wygląd, Transfery, Połączenia, Skróty, O aplikacji. Sidebar jest dopuszczalny **wewnątrz ustawień**, nie w głównym eksploratorze. Motyw, język, domyślny tryb pojedynczy/Split, ukryte pliki, potwierdzanie usuwania, konflikty nazw. W `O aplikacji` wersja, build, commit Git, platforma.
- Dyskretny, zwijany **panel transferów u dołu**, niezależny od kart, pokazujący postęp, źródło/cel, prędkość, błędy i anulowanie. Nie pokazuj go stale, gdy jest pusty.
- Na pierwszym etapie wolno stosować przykładowe dane wyłącznie jako **jawnie oznaczone demo**, bez udawania rzeczywistych połączeń czy transferów.

## 3. Funkcje menedżera plików

- Listowanie katalogów i plików, sortowanie, wyszukiwanie w aktualnym folderze, nawigacja, ukryte pliki, wielokrotny wybór, podstawowe skróty.
- Kopiuj, przenieś, zmień nazwę, usuń, utwórz folder; obsługa konfliktów nazw: nadpisz, pomiń, zmień nazwę, pytaj. Operacje destrukcyjne wymagają właściwego potwierdzenia; usuwanie lokalne do kosza, gdy platforma na to pozwala, a trwałe usunięcie SFTP musi być jasno oznaczone.
- W Split kopiowanie/przenoszenie między dowolnymi providerami. Dla SFTP↔SFTP bez bezpośredniego kanału serwer-serwer transferuj przez klienta, strumieniowo, bez ładowania całego pliku do RAM.
- Transfery asynchroniczne, kolejka, anulowanie, postęp, poprawna obsługa przerwania, uprawnień, braku miejsca i niekompletnych plików. Nie deklaruj wznowienia transferu, dopóki nie zostanie rzeczywiście zaimplementowane i przetestowane.
- Podstawowe menu kontekstowe i skróty: Ctrl+C/X/V/A, F2, Delete, Ctrl+T, Ctrl+W, Ctrl+Tab. Obsługę przeciągania między panelami i do/z Eksploratora Windows wdrażaj tylko po sprawdzeniu możliwości i bezpieczeństwa Avalonia/platformy; dokumentuj ograniczenia.
- Nie dodawaj na MVP FTP bez szyfrowania, terminala SSH, Dockera, synchronizacji chmurowej, podglądu multimediów, wtyczek ani rozbudowanego edytora plików.

## 4. Bezpieczeństwo

- Nie zapisuj haseł i passphrase jako plaintext, nie loguj sekretów, nie commituj konfiguracji użytkownika. Na Windows stosuj bezpieczny systemowy magazyn sekretów (np. Credential Manager/DPAPI), a na Linux odpowiedni magazyn Secret Service/libsecret. Gdy magazyn niedostępny, zgłoś to i pozwól podać hasło przy połączeniu — bez cichego fallbacku do jawnego pliku.
- Sprawdzaj fingerprint klucza hosta SFTP; pierwsze połączenie wymaga świadomej decyzji użytkownika, zmiana klucza wyświetla wyraźne ostrzeżenie i domyślnie blokuje połączenie. Nie wyłączaj walidacji kluczy dla wygody.
- Normalizuj ścieżki i traktuj ścieżki lokalne/zdalne osobno; unikaj przypadkowego nadpisywania i niebezpiecznych operacji na symlinkach. Nie pobieraj danych serwera w UI thread. Poprawnie zwalniaj sesje przy zamykaniu panelu/karty/aplikacji.
- Nie testuj destrukcyjnych operacji na prawdziwych danych użytkownika. Do testów integracyjnych używaj izolowanego katalogu i jawnie wskazanego hosta testowego.

## 5. Plan etapowy — bez przeskakiwania

### ETAP 0 — audyt i GitHub
1. Sprawdź system, .NET SDK, Git, GitHub CLI, dostępne repozytoria i stan katalogu roboczego.
2. Znajdź repo `Courier` na autoryzowanym koncie. Jeśli brak, utwórz je po potwierdzeniu właściwego konta i zakresu publikacji; nie nadpisuj istniejących projektów, nie force-pushuj.
3. Utwórz solution, `.gitignore`, `README.md`, `CHANGELOG.md`, `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`, plan testów i podstawowy workflow CI.
4. Przyjmij SemVer: `0.1.0-preview.1`, kolejne preview, beta/RC i `1.0.0` dla RTM.

### ETAP 1 — NAJPIERW SZABLON WIZUALNY
1. Zbuduj uruchamialny szkielet Avalonia z własnym titlebarem, kartami na górze, dashboardem i danymi demo.
2. Odtwórz makiety: ciemny Start, jasny eksplorator pojedynczy, jasny i ciemny Split, formularz nowej lokalizacji, ustawienia i wysuwany panel transferów.
3. Zaimplementuj przełączanie kart, wybór lokalizacji demo, włączanie Split, niezależne przełączanie lokalizacji obu paneli, otwieranie formularzy, zmianę motywu i języka — bez rzeczywistego I/O i SFTP.
4. Testuj responsywność i skalowanie DPI 100–200%, małe ekrany (w tym 10-calowe), klawiaturę, mysz, dotyk oraz przeciąganie/zmianę rozmiaru okna. Nie pozwól, aby minimalny rozmiar okna uniemożliwiał używanie aplikacji na małym ekranie.
5. Zbuduj testowy **Windows 11 x64 framework-dependent** i uruchom go, jeśli środowisko to umożliwia. Udokumentuj różnicę między buildem a rzeczywistym testem uruchomienia. Wykonaj zrzuty ekranu, jeśli narzędzia pozwalają.
6. Commit, push do GitHub, numerowana paczka preview (jako artefakt CI/prerelease, nie `bin/` w repo), raport i **STOP — oczekuj zatwierdzenia wyglądu**.

### ETAP 2 — pliki lokalne
1. Implementuj `LocalFileProvider`, rzeczywistą nawigację po folderach, dyskach, historię, listowanie, sortowanie, zaznaczanie, podstawowe operacje i błędy.
2. Dwa niezależne panele Split, lokalny↔lokalny, kopiowanie i przenoszenie z potwierdzaniem konfliktów.
3. Testy jednostkowe na katalogach tymczasowych i testy UI. Windows framework-dependent build, commit/push, raport i oczekiwanie na akceptację.

### ETAP 3 — zapisane lokalizacje i preferencje
1. CRUD lokalizacji, ulubione, ostatnio otwierane, wyszukiwanie, trwałość ustawień, walidacja i migracje.
2. Formularze lokalnego folderu i SFTP, bez jeszcze aktywnego połączenia, jeżeli SFTP przewidziano dopiero na następny etap.
3. Windows framework-dependent build, testy, commit/push, raport i akceptacja.

### ETAP 4 — rzeczywiste SFTP
1. Implementuj `SftpFileProvider`, bezpieczne logowanie hasłem/kluczem, fingerprint, listowanie, nawigację, timeout, anulowanie, reconnect, obsługę błędów.
2. Przetestuj lokalny↔SFTP i SFTP↔SFTP, izolowane sesje paneli i kart. Żadnych testów niszczących dane na produkcji.
3. Windows framework-dependent build, testy, commit/push, raport i akceptacja.

### ETAP 5 — transfery i ergonomia
1. Kolejka transferów, postęp, anulowanie, błędy, konflikty nazw, bezpieczne operacje między providerami, wysuwany panel transferów.
2. Skróty, menu kontekstowe, opcjonalny drag-and-drop, dostępność, obsługa dotyku, testy obciążeniowe i regresyjne.
3. Windows framework-dependent build, testy, commit/push, raport i akceptacja.

### ETAP 6 — RC i RTM, dopiero teraz Windows + Linux
1. Zakończ stabilizację, dokumentację, audyt zależności i bezpieczeństwa, testy Windows i Linux (w tym na rzeczywistym środowisku Linux lub runnerze Linux).
2. Przygotuj **cztery oddzielne artefakty Release**:
   - `Courier-1.0.0-win-x64-framework-dependent.zip`
   - `Courier-1.0.0-win-x64-self-contained.zip`
   - `Courier-1.0.0-linux-x64-framework-dependent.tar.gz`
   - `Courier-1.0.0-linux-x64-self-contained.tar.gz`
3. `dotnet publish -c Release -r win-x64 --self-contained false/true` i analogicznie `linux-x64`; publikuj z właściwego projektu startowego, z osobnym katalogiem na każdy wariant.
4. Self-contained zawiera runtime .NET, ale niekoniecznie wszystkie natywne biblioteki systemu. Nie włączaj trimowania, AOT ani single-file bez potwierdzenia kompatybilności z Avalonia i użytymi bibliotekami.
5. Przygotuj sumy SHA-256, release notes, instrukcje uruchomienia i wymagania platform. Instalatory MSI/MSIX/deb/AppImage są opcjonalnym osobnym zadaniem, nie zastępują czterech paczek.
6. Opublikuj GitHub Release i oznacz tag `v1.0.0` **dopiero po zatwierdzeniu RTM przez użytkownika**.

## 6. Reguły GitHub, buildów i raportowania

- Każda sensowna, udana kompilacja i zakończony etap powinny mieć spójny commit i push do właściwego repo. Nie twórz pustych commitów. Nigdy nie umieszczaj `bin`, `obj`, haseł ani lokalnych danych w Git.
- Po każdej istotnej zmianie wykonaj `dotnet restore`, `dotnet build`, `dotnet test` i smoke test, jeśli możliwy. Nie twierdź, że test przeszedł, jeśli nie został uruchomiony.
- Development: **wyłącznie bieżący Windows 11, x64, framework-dependent**. Nie generuj testowych paczek Linux ani self-contained przed RC/RTM. CI w okresie developmentu może analizować kod, ale publikowane testowe artefakty są wyłącznie Windows framework-dependent.
- Build testowy musi mieć wersję widoczną w `O aplikacji`, np. `0.1.0-preview.1`, oraz powiązany commit. Nazwy archiwów muszą być jednoznaczne.
- Po każdym etapie raportuj: co działa, co jest mockiem, zmienione moduły, wersję, wynik kompilacji i testów, faktycznie przetestowaną platformę, GitHub repo/branch/SHA, ścieżkę paczki, znane ograniczenia i następny etap.
- Jeśli brak uprawnień GitHub, nie publikuj gdzie indziej; przygotuj lokalne commity i zgłoś blokadę. Jeśli nie możesz uruchomić UI lub sprawdzić wizualnie, wyraźnie to zaznacz.

## 7. Pierwsze polecenie

**Rozpocznij teraz ETAP 0 i ETAP 1.** Zweryfikuj środowisko i autoryzowane repo Courier, przygotuj architekturę, następnie odtwórz interfejs z makiety. Zbuduj działający prototyp z górnymi kartami, dashboardem, pojedynczym widokiem plików, dwoma niezależnymi panelami Split, formularzami, ustawieniami i demonstracyjnym panelem transferów. Wygeneruj testowy Windows 11 framework-dependent build, przeprowadź możliwe testy, zapisz zmiany w GitHub i przedstaw raport. **Nie implementuj jeszcze prawdziwego SFTP ani rzeczywistych transferów. Po etapie 1 zatrzymaj się i poczekaj na ocenę interfejsu.**
