# Courier — stan projektu 2026-12-05

## Beta · 0.5.0-beta.1 — 2026-12-05

Paczka testowa Windows x64 framework-dependent. Zakres funkcji bez zmian względem etapu 5; nowa ikona aplikacji, odświeżone zrzuty ekranu i status Beta. Bez instalatora, podpisu i GitHub Release. Szczegóły paczki: `PRZECZYTAJ-BETA.txt`, lista zmian: `CHANGELOG.md`.

## Etap 5 · 0.5.0-preview.1 — gotowy do oceny

Etap 4 został zaakceptowany. Wdrożono rzeczywistą kolejkę transferów i przeciąganie plików; nie ma danych demo w tym mechanizmie.

### Co działa

- Wspólna dla kart kolejka FIFO: lokalny↔lokalny, lokalny↔SFTP i SFTP↔SFTP. Nowe zadania można dodawać podczas transferu; jeden element jest wykonywany naraz. Błąd lub anulowanie elementu nie zatrzymuje kolejnych.
- Zwijany panel u dołu okna, niewidoczny bez zadań/historii. Rzeczywiste bajty, suma, średnia prędkość, fazy sprawdzania/kopii/zatwierdzania/usuwania źródła, ścieżki i błędy. Anulowanie elementu lub wszystkich oraz czyszczenie zakończonej historii.
- Konflikty sprawdzane w chwili wykonania każdego zadania. Preferencje pytaj/pomiń/nowa nazwa/nadpisz są zachowane; foldery nie są nadpisywane. Anulowanie dialogu dotyczy jednego elementu.
- Kopia nadal używa staging .partial i końcowego rename. Zakończone kopie pozostają po anulowaniu partii. Przeniesienie wymaga potwierdzenia; SFTP nie ma kosza.
- Przeciąganie pojedynczych i wielu zaznaczonych plików między panelami zawsze kopiuje. Podświetlenie celu, próg ruchu, odrzucenie katalogu głównego, źródła i jego podfolderów. Cel to folder widoczny w pasku ścieżki panelu.
- Lokalne pliki używają natywnego formatu plików Avalonia/Windows do i z Eksploratora. Wewnętrzny format zawiera losowy identyfikator ważny wyłącznie podczas przeciągania; bez sekretów i zdalnych URL.
- Zamknięcie karty lub zmiana panelu nie rozłącza sesji potrzebnej kolejce; jest ona zwalniana po zakończeniu zadań. Zamknięcie aplikacji najpierw anuluje transfery i czeka na ich zakończenie. Przy błędach okno pozostaje do odczytania wyniku. Zajętej sesji SFTP nie można ręcznie rozłączyć ani ponownie łączyć; jej nawigacja czeka na koniec kolejki.
- Ctrl+A w liście, F5, dotychczasowe Ctrl+C/X/V, F2, Delete i skróty kart. Poprawione nazwy dostępności list, przycisku Nowy i pasków postępu; polskie/angielskie pozycje podstawowego menu kontekstowego.

### Weryfikacja

- Windows x64, .NET 10.0.303, Avalonia 11.3.22: restore, build bez błędów i ostrzeżeń.
- 64/64 testy jednostkowe. Nowe testy: FIFO, dokładanie podczas pracy, serializacja, anulowanie oczekującego/aktywnego/wszystkich, kontynuacja po błędzie, konflikt anuluj/pomiń/zmień nazwę, późne anulowanie po udanym commit, dokładny postęp zagnieżdżonej kopii, zachowanie celu i sprzątanie staging po przerwaniu, reguły upuszczania oraz kolejka 2000 zadań.
- 29 kontroli integracyjnych na jednorazowym serwerze Paramiko 5.1.0 pod 127.0.0.1 z losowym portem. Dodatkowo kolejka upload → relay SFTP → download, dokładne bajty, integralność i kontynuacja po błędzie/pominięciu. Poprzednie testy fingerprint, sekretów, przerwań, POSIX rename, reconnect i katalogów nadal przechodzą. Bez kontaktu z serwerem użytkownika.
- Rzeczywisty smoke UI Windows na osobnym profilu i wygenerowanych plikach: przeciągnięcie pliku między panelami, Ctrl+A i przeciągnięcie wielu, dialog konfliktu/pomiń/anuluj, zgodność treści kopii, odświeżenie list, zwijanie panelu i zachowanie historii kolejki na nowej karcie.

### Ograniczenia do dalszej weryfikacji

- Brak pauzy, wznowienia, trwałej kolejki i automatycznego ponawiania. Po błędzie sieci anuluj oczekujące zadania tej sesji, połącz panel ponownie i rozpocznij kopię od początku.
- Brak zdalnych wirtualnych plików SFTP→Eksplorator Windows; najpierw pobierz do lokalnego panelu. Natywny format lokalny został wdrożony na podstawie API Avalonia 11.3.22, ale przeciągania między osobnym oknem Eksploratora a Courier nie sprawdzono ręcznie.
- Pełna macierz DPI 100–200%, czytnik ekranu, fizyczny dotyk i 10-calowy ekran pozostają do ręcznej weryfikacji. Ograniczone testy UI nie zastępują tej macierzy.
- Obciążenie: 2000 zadań; limit 10000 aktywnych elementów. Drzewo UI pokazuje bieżące zadanie, do 30 oczekujących i 30 ostatnich zakończonych. Nie wykonano wielogodzinnego transferu ani testu rzeczywiście pełnego dysku.
- Zachowane ograniczenia etapu 4: nadpisanie SFTP wymaga POSIX rename, po utracie sieci sprzątanie .partial może wymagać ręcznej kontroli wskazanej ścieżki, brak pełnego zachowania metadanych/ACL, brak kosza SFTP i brak rollbacku partii.
- Prywatne klucze RSA/Ed25519, OpenSSH, Linux i Linux Secret Service wymagają dalszej weryfikacji; test zaszyfrowanego ECDSA przeszedł.

### Build i dalszy etap

Lokalny Windows framework-dependent: artifacts/local-stage5/Courier.Desktop.exe. Wersja i commit są widoczne w O aplikacji. Zmiany zapisane lokalnie; wcześniejsza blokada publikacji GitHub nie jest obchodzona. Bez ZIP-ów, publish i releases.

Następny etap po akceptacji: stabilizacja RC/RTM, macierz Windows/Linux, audyt i końcowa dokumentacja. Wydania i paczki dopiero zgodnie z odrębną decyzją użytkownika.
