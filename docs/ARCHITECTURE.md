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

## Etap 4 — transport SFTP

Courier.Infrastructure zawiera SftpFileProvider, KnownHostsStore i CredentialVault. IFileEndpoint rozszerza provider o niezależne operacje na ścieżkach i strumieniach. LocalFileProvider implementuje endpoint lokalny, a RemotePath obsługuje wyłącznie POSIX. FileTransfer koordynuje staging, snapshot i transfery między endpointami.

Znane hosty to osobny, wersjonowany plik publicznych kluczy; brak automatycznej akceptacji pierwszego klucza i brak fallbacku przy zmianie lub uszkodzeniu danych. Sekrety są opcjonalnie przechowywane w Win32 Credential Manager; nie ma właściwości hasła w modelu JSON. Identyfikator magazynu wiąże lokalizację z hostem, portem, użytkownikiem, metodą i ścieżką klucza, aby edycja profilu nie wysłała starego sekretu pod inny adres.

PanelState trzyma swój endpoint i profil zdalny. Zamknięcie karty lub wyłączenie Split zwalnia nieużywaną sesję. Schowek aplikacji zachowuje konkretny endpoint źródła, a nie tylko ścieżkę. Dwóch sesji nie używa się do bezpośredniego server-to-server transferu — pliki przechodzą przez ograniczony bufor klienta. Manifest źródła nie rośnie w czasie kopii.

DialogChrome zapewnia wspólną belkę aplikacji dla dodawania/edycji, potwierdzeń i logowania. Decyzja o fingerprint jest prezentowana na wątku UI, podczas gdy handshake czeka poza nim. Timeout/anulowanie zamyka nieaktualny dialog.

## Etap 5 — kolejka i drag-and-drop

TransferQueue w Core ma pojedynczy worker FIFO, snapshoty stanu, osobne tokeny anulowania i callback konfliktu wywoływany tuż przed transferem. I/O raportuje bajty i fazę przez IProgress<TransferProgress>; UI odświeża tylko panel kolejki co 200 ms. Pliki są kopiowane ograniczonym buforem 128 KiB, bez danych pliku w modelu kolejki. Limity: 10000 aktywnych zadań, do 61 widocznych wierszy, historia do końca sesji lub wyczyszczenia.

TransferPanel zarządza kolejką niezależnie od kart. Zamknięte sesje są utrzymywane do końca zadań przez referencje endpointów; po zakończeniu są zwalniane. Operacje zmieniające używany endpoint są blokowane, zaś nawigacja SFTP czeka na koniec pracy sesji. Zwykłe operacje CRUD/łączenia nadal używają osobnego tokenu operacji okna.

FileDragDrop korzysta z IDataTransfer/DataTransfer, DoDragDropAsync i natywnych IStorageItem Avalonia 11.3.22. Losowy token wewnętrzny mapuje do snapshotu ścieżek i endpointu; lokalne pliki dodają natywny format File. Upuszczanie przekazuje kopie do kolejki. Źródło nie jest usuwane na podstawie efektu native drag; Move nie jest oferowany. Zdalne wirtualne pliki do aplikacji zewnętrznych nie są implementowane.
