# Architektura

- Courier.Core: IFileProvider, LocalFileProvider, modele konfiguracji ApplicationState/UserPreferences/SavedLocation oraz StateStore. Brak zależności od Avalonia.
- Courier.Desktop: MainWindow, ShellViewModel i niezależne stany paneli, FileExplorer, SavedLocations, PreferencesPage, osobny WindowChrome. Provider i magazyn są przekazywane konstruktorem z composition root App.
- Courier.Tests: izolowane testy operacji lokalnych, nawigacji i magazynu konfiguracji.

## Konfiguracja

StateStore przechowuje JSON w ApplicationData/Courier/state.json. Schemat 2 obejmuje lokalizacje, preferencje i ostatnie foldery. Schemat 1 migruje przy odczycie, a przy następnej zmianie zapisuje się jako wersja 2. Enumy są tekstowe. Walidacja obejmuje wersję, identyfikatory, zakresy, ścieżki i profile SFTP. Nie istnieją właściwości na hasła i passphrase.

Zapis wykonywany poza wątkiem UI: pojedyncza kolejka aktualizacji stanu, niezmieniane poprzednie snapshoty, plik tymczasowy na tym samym woluminie, flush i File.Replace/Move. Kopia .bak zachowuje poprzedni stan. Odczyt uszkodzonych danych próbuje kopii; oryginał jest zachowany. Nieznany nowszy format lub brak sprawnej kopii blokuje zapis, zamiast przywracać domyślne dane na dysku. Błędy są widoczne w stopce. Zapis ma blokadę plikową i kontrolę zawartości odczytanej przez daną instancję; cudzych zmian nie nadpisuje.

Ustawienia stosowane są po załadowaniu. Domyślny Split i ukryte pliki dotyczą nowych widoków; istniejące panele zachowują niezależny stan. Ustawienia i pełna lista lokalizacji mają jawny typ widoku karty, niezależny od jej tytułu.

## Operacje lokalne

I/O poza wątkiem UI, generacje wyników listowania, anulowanie oraz kopiowanie strumieniowe przez plik .partial. Zamykanie okna w trakcie operacji najpierw ją anuluje. Na jednym dysku systemowa zmiana ścieżki; między dyskami zatwierdzona kopia i kosz źródła po sprawdzeniu metadanych. Cała partia nie jest transakcyjna. Dowiązania/reparse points są blokowane. Kosz Windows przez Microsoft.VisualBasic.FileIO; brak cichego trwałego fallbacku na innych platformach.

## SFTP — kolejny etap

Profile SFTP są wyłącznie konfiguracją: brak DNS, sesji, logowania i transferów. Prywatny klucz jest wskazywany ścieżką, jego zawartość nie jest kopiowana do JSON. Implementacja SftpFileProvider, magazyn sekretów, fingerprint i sprawdzenie licencji/biblioteki będą wdrażane osobno w etapie 4.
