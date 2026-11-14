# Courier — stan projektu 2026-11-14

## Etap 4 · 0.4.0-preview.1 — gotowy do oceny

Etap 3 został zaakceptowany. Dodatkowo poprawiono belkę okna dodawania lokalizacji: własny titlebar Courier, akryl/blur, przyciski w kolorach, przeciąganie, maksymalizacja i zaokrąglona rama. Ten sam mechanizm obsługuje dialogi operacji, logowania i klucza hosta.

### SFTP

- SSH.NET 2026.0.0 (MIT), osobny projekt Courier.Infrastructure.
- Logowanie hasłem lub kluczem prywatnym/passphrase. Profil JSON nadal nie zawiera sekretów. Opcjonalny zapis po udanym połączeniu korzysta wyłącznie z Windows Credential Manager. Przy niedostępności magazynu sekret jest podawany dla sesji, bez fallbacku do pliku. Na innych systemach magazyn nie jest jeszcze zaimplementowany.
- Każdy panel/karta otrzymuje własnego SftpClient. Wybór lokalizacji jest dostępny z ikony folderu/serwera w panelu. Obsługa lokalny↔SFTP oraz SFTP↔SFTP, także tego samego profilu w dwóch panelach.
- Pierwszy klucz hosta wymaga jawnego potwierdzenia fingerprintu SHA256. Host+port i publiczny klucz są pinowane w known-hosts.json obok state.json. Zmiana klucza lub uszkodzenie pliku zaufania blokuje połączenie; bez cichej akceptacji i bez słabszych algorytmów jako obejścia.
- POSIX-owe ścieżki zdalne są oddzielone od Windows. Nawigacja, ukryte pliki, sortowanie, zaznaczenie, tworzenie pliku/folderu, zmiana nazwy i operacje plikowe działają przez endpoint panelu. Zdalne nazwy różniące się tylko wielkością liter są rozróżniane.
- Dowiązania i pliki specjalne są blokowane, także w przodkach ścieżki. Sprawdzenie korzysta z wpisów katalogowych, aby kanonizacja biblioteki nie ukryła dowiązania.
- Transfer strumieniowy z buforem 128 KiB, bez ładowania całego pliku do RAM. Snapshot drzewa metadanych jest budowany przed kopią; foldery nie są enumerowane ponownie podczas tworzenia celu. SFTP↔SFTP idzie przez klienta, przez osobne sesje.
- Częściowe dane są zapisywane pod unikalną nazwą .partial i zatwierdzane przez rename. Nadpisywanie pliku SFTP wymaga posix-rename@openssh.com; brak rozszerzenia oznacza bezpieczną odmowę, nie usunięcie istniejącego pliku. Foldery nie są nadpisywane.
- Usuwanie SFTP jest jawnie TRWAŁE i zawsze potwierdzane, niezależnie od preferencji kosza lokalnego. Przenoszenie z SFTP także ostrzega o braku kosza. Lokalny kosz pozostaje zachowany.
- Timeout handshake 90 s (w tym decyzja o fingerprint), operacji 30 s, keepalive 20 s. Anulowanie, rozłączenie, ponowne połączenie oraz zamykanie sesji przy zamknięciu panelu/karty/aplikacji. Podczas transferu nie można zmieniać providerów; zamknięcie karty najpierw anuluje operację.

### Weryfikacja

- Restore i kompilacja Windows x64 Release: 0 błędów, 0 ostrzeżeń.
- 50/50 testów jednostkowych, w tym dotychczasowe operacje lokalne i magazyn konfiguracji, POSIX paths, trust-on-first-use, odmowa zaufania, zmiana klucza, błędny plik zaufania, zakres host+port, rozdzielenie tożsamości poświadczeń i case-sensitive zaznaczenie.
- 26 kontroli integracyjnych na jednorazowym serwerze Paramiko 5.1.0 pod 127.0.0.1 z losowym portem i osobnym katalogiem tymczasowym. Żadnego kontaktu z serwerami użytkownika.
- Sprawdzono hasło, zaszyfrowany klucz ECDSA, listowanie, blokadę dowiązania, upload/download i integralność danych, zagnieżdżone katalogi, relay SFTP↔SFTP, zmianę nazwy, nadpisanie POSIX, przenoszenie między sesjami, trwałe usunięcie w fixture, odmowę dostępu, błędne hasło, odmowę zaufania, anulowanie przed/w trakcie transferu i handshake, sprzątanie .partial, odmowę nadpisania bez rozszerzenia, rozłączenie serwera i reconnect oraz blokadę zmienionego klucza.
- Windows Credential Manager: testowy sekret zapisany, odczytany i usunięty; cel testowy miał własny losowy identyfikator, nie używano poświadczeń użytkownika.
- UI: uruchomiono aplikację i obejrzano własną belkę okna dodawania (brak standardowej belki Windows). Pełnego ręcznego testu logowania i decyzji o fingerprint w GUI jeszcze nie wykonano; te ścieżki protokołu przetestowano przez backend/harness.

### Ograniczenia

- Nie testowano na serwerze produkcyjnym ani rzeczywistym OpenSSH. Szyfrowany ECDSA przeszedł; prywatne klucze RSA/Ed25519 wymagają dodatkowego testu. Próba prywatnego RSA w fixture nie znalazła wspólnej metody — nie obniżano zabezpieczeń jako obejścia. Patrz DEPENDENCIES.md.
- Bez posix-rename serwer nie pozwala na bezpieczne nadpisanie istniejącego celu. Można wybrać inną nazwę lub pominięcie.
- Po utracie sieci sprzątnięcie pliku .partial może się nie udać; aplikacja podaje jego ścieżkę do sprawdzenia po reconnect. Nie ma wznowienia transferu ani transakcyjnego rollbacku całej partii.
- Transfery między providerami nie zachowują kompletnych metadanych/ACL/trybów pliku. Zawartość jest kopiowana strumieniowo; źródło ruchu jest usuwane dopiero po zatwierdzeniu celu i kontroli metadanych.
- Historia ostatnich folderów nadal dotyczy lokalnych ścieżek. Profile SFTP są dostępne w ulubionych i liście lokalizacji.
- Linux Secret Service/libsecret, pełna kolejka z postępem bajtowym i prędkością, macierz DPI/dotyk oraz integracja schowka/drag-and-drop pozostają kolejnymi pracami. Język angielski części starszych komunikatów jest niepełny.

### Budowanie i Git

Brak ZIP-ów, publish i releases. Wyłącznie lokalne buildy i testy. CI wykonuje build/test; test sieciowy uruchamiany osobno zgodnie z docs/TEST_PLAN.md. Zmiany zapisywane lokalnie na main, bez obchodzenia wcześniejszej blokady push do GitHub.

Następny etap po akceptacji: kolejka transferów i ergonomia (etap 5).

Dodatkowa uwaga: kontrola dowiązań SFTP wymaga listowania przodków ścieżki. Serwery dające wyłącznie prawo przejścia przez przodka, bez listowania, mogą wymagać innej polityki po stronie serwera; aplikacja nie pomija kontroli bezpieczeństwa.
