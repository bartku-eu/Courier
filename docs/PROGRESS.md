# Courier — stan projektu 2026-11-14

## Etap 3 · 0.3.0-preview.1 — gotowy do oceny

Etap 2 został zaakceptowany przez użytkownika. Etap 3 dodaje zapisane lokalizacje, ulubione, historię ostatnio otwieranych folderów i trwałe preferencje.

### Działa

- Dashboard Start z wyszukiwaniem zapisanych lokalizacji, ulubionymi i ostatnio otwieranymi folderami.
- Osobna karta wszystkich lokalizacji: wyszukiwanie po nazwie/ścieżce/hoście, otwieranie, edycja, duplikacja, usuwanie wpisu z potwierdzeniem, ulubione. Usuwanie wpisu nie usuwa plików.
- Formularz folderu lokalnego: nazwa, pełna ścieżka, systemowy wybór folderu, sprawdzenie dostępności, ulubione.
- Formularz SFTP: nazwa, host/IP, port 22, użytkownik, metoda uwierzytelniania, opcjonalna ścieżka klucza i folder startowy. Wyraźnie nieaktywne połączenie. Brak pól zapisywania hasła i passphrase.
- Preferencje: język PL/EN, jasny/ciemny/systemowy motyw, domyślny Split, domyślnie ukryte pliki, potwierdzenie kosza i konflikty nazw. Wyłączenie potwierdzenia kosza oraz włączenie automatycznego nadpisywania wymaga świadomej decyzji w ustawieniach. Przenoszenie nadal jest potwierdzane.
- Ustawienia i lista lokalizacji otwierają własne karty; nie zastępują przypadkowo karty plików o takiej samej nazwie.
- JSON w katalogu ApplicationData/Courier/state.json (Windows: %APPDATA%/Courier). Wersja schematu 2; migracja schematu 1 w pamięci i zapis przy kolejnej zmianie.
- Zapis do pliku tymczasowego w tym samym katalogu, flush, atomowe zastąpienie i kopia .bak. Odczyt kopii po uszkodzeniu pliku głównego, zachowanie uszkodzonego pliku osobno. Nieznany nowszy format blokuje zapis.
- Blokada zapisu oraz sprawdzanie ostatnio odczytanej zawartości chronią przed utratą zmian po otwarciu dwóch instancji. Po wykryciu cudzej zmiany należy ponownie uruchomić starsze okno.
- Historia deduplikowana i ograniczona do 20 wpisów. Hasła i passphrase nie występują w modelu zapisu.

### Sprawdzone

- .NET 10 SDK 10.0.303 (dostępny w obecnym środowisku); global.json dopuszcza nowsze feature bands .NET 10.
- Restore z NuGet, kompilacja Release Windows x64 bez błędów i ostrzeżeń.
- 38/38 testów: 19 wcześniejszych oraz 19 przypadków konfiguracji (domyślne wartości, round-trip, kopia zapasowa, odzyskiwanie, blokada przy uszkodzeniu lub nowszej wersji, migracja, deduplikacja historii, CRUD modelu, walidacja SFTP, brak pól sekretów, anulowanie, współbieżny zapis, zduplikowane identyfikatory i ochrona przed nieaktualną instancją).
- Rzeczywisty test UI w osobnym profilu artifacts/stage3-smoke: dodanie lokalizacji lokalnej do ulubionych, otwarcie jej, zapis historii, zmiana motywu na jasny, zamknięcie i ponowne uruchomienie. Lokalizacja, historia i motyw wróciły poprawnie.
- Obejrzano formularze lokalny i SFTP w jasnym/ciemnym interfejsie; formularz SFTP pokazuje port 22 i informację o braku aktywnego połączenia.

### Ograniczenia

SFTP nadal nie wykonuje połączeń. Nie ma magazynu haseł ani kluczy hosta — to etap 4. Pełna kolejka transferów i jej ustawienia pozostają etapem 5. Angielska wersja części dawnych komunikatów operacji lokalnych jest niepełna. Nie wykonano pełnych testów dotyku, DPI 100–200%, Linux ani wszystkich scenariuszy braku miejsca/uprawnień. Blokady między instancjami sprawdzono testem magazynu, nie dwoma równocześnie obsługiwanymi oknami UI.

### Zasady budowania

Brak ZIP-ów, publish i releases do ukończenia projektu. Wyłącznie lokalny build, testy i uruchomienie. CI nadal tylko restore/build/test. Testowy przełącznik --data-dir wskazuje odrębny katalog profilu; domyślny profil użytkownika nie zawiera danych smoke testu.

Historia Git zapisywana lokalnie na main. Push do baciany/Courier pozostaje wstrzymany po wcześniejszej odmowie automatycznej kontroli; nie obchodzono blokady.

Następny etap, po akceptacji: rzeczywiste SFTP z bezpiecznym uwierzytelnianiem i weryfikacją klucza hosta.
