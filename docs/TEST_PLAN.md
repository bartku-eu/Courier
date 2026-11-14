# Weryfikacja etapu 2

## Wykonane

18 testów automatycznych: 5 testów modelu kart/paneli i 13 testów providera na plikach tymczasowych. Listowanie, tworzenie/zmiana nazw, zagnieżdżone kopie, pomijanie/nowa nazwa/nadpisanie/anulowanie konfliktu, anulowanie tokenem, błąd zablokowanego pliku, sprzątanie .partial, niedozwolony cel w źródle, przeniesienie na jednym dysku, data modyfikacji, zmiana wielkości liter i blokada junction. Test junction tworzy wyłącznie dowiązanie w izolowanym katalogu tymczasowym i usuwa samo dowiązanie.

Ręczny smoke Windows x64: Start, lokalna ścieżka, Split, niezależna ścieżka celu, zaznaczenie klawiaturą i kopiowanie do drugiego panelu; odczyt i zgodność treści kopii.

## Pozostałe testy integracyjne

Kosz Windows i anulowanie jego dialogu, przenoszenie między dyskami, dyski sieciowe, brak uprawnień i miejsca, duże katalogi, równoległe zmiany źródła, DPI 100–200%, dotyk, mały ekran. Testy zmian plików zawsze w odrębnym katalogu tymczasowym.

Nie uruchamiać testów destrukcyjnych na danych użytkownika. Brak paczek ZIP, publish i releases do ukończenia projektu.

## Etap 3 — 2026-11-14

38 testów ogółem. Dodatkowe testy StateStoreTests sprawdzają restart, preferencje, profile, brak pól hasła/passphrase, ograniczenie historii, migrację, odzyskanie .bak, zachowanie .corrupt, blokadę nieznanych wersji i uszkodzonych plików, anulowanie, atomowość, równoległe zapisy, zduplikowane ID i ochronę przed nadpisaniem zmian drugiej instancji.

Smoke UI używa --data-dir artifacts/stage3-smoke. Wykonano zapis folderu do ulubionych, otwarcie, historię, jasny motyw i restart; wszystkie te dane przetrwały restart. Obejrzano formularz SFTP z nieaktywnym połączeniem. Nie testowano żadnego rzeczywistego hosta.

## Etap 4 — 2026-11-14

50 testów jednostkowych w solution. Sieciowy test integracyjny jest osobnym harness, aby CI nie udawał testu sieci bez uruchomionego serwera:

    uv run --with paramiko==5.1.0 --python 3.13 python tests/sftp_fixture.py

Fixture nasłuchuje tylko na 127.0.0.1, wybiera losowy port, generuje sekrety i klucze w runtime oraz używa własnego katalogu tymczasowego. Uruchamia tests/Courier.SftpSmoke i przekazuje dane procesu przez zmienne środowiskowe; nie wypisuje sekretów. 26 kontroli obejmuje hasło, zaszyfrowany ECDSA, integralność upload/download/relay i katalogów, błędy, anulowanie, rozłączenie/reconnect, brak rozszerzenia POSIX, trust/fingerprint i systemowy magazyn Windows. Test trwałego usuwania obejmuje wyłącznie wygenerowane dane fixture.

Do sprawdzenia ręcznie: logowanie z GUI, porównanie fingerprint z administratorem testowego serwera, OpenSSH z kluczami RSA/Ed25519, prawa/ACL, duże katalogi, brak miejsca, dłuższe utraty sieci oraz DPI/dotyk. Nie testować operacji destrukcyjnych na danych użytkownika. Bez ZIP i releases.

## Etap 5 — 2026-11-14

64 testy jednostkowe i 29 kontroli SFTP wykonane na Windows x64. TransferQueueTests obejmuje FIFO/serializację, dokładanie podczas pracy, anulowanie aktywne/oczekujące/wszystkich, kontynuację po błędzie, anulowanie i ponowne sprawdzenie konfliktów, rename/skip, commit po późnym anulowaniu, dokładne bajty, staging, drop rules i obciążenie 2000 elementów. SftpSmoke rozszerzono o rzeczywistą kolejkę upload/relay/download, bajty i integralność oraz kontynuację po brakującym źródle.

UI używa artifacts/stage5-ui/profile i wygenerowanych source/target. Sprawdzono myszą pojedynczy i wielokrotny drag-and-drop między panelami, Ctrl+A, konflikt/pomiń/anuluj, odświeżenie celu, zwijanie i wspólną historię na nowej karcie.

Do sprawdzenia ręcznie: native Explorer↔Courier (tylko lokalne pliki), SFTP drag w GUI po logowaniu wykonanym przez użytkownika, fizyczny dotyk, pełna macierz DPI/czytnik ekranu, przenoszenie między dyskami, pełny dysk i długotrwałe transfery. Remote→Explorer wirtualnych plików nie obsługujemy. Kolejka nie ma trwałości, pauzy ani resume. Anulowane/ukończone elementy nie cofają poprzednich kopii.
