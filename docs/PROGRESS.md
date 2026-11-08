# Stan projektu — 2026-11-08

## Etap 2 · 0.2.0-preview.1

Wdrożono rzeczywisty LocalFileProvider za interfejsem IFileProvider w nowym projekcie Courier.Core. Warstwa nie zależy od Avalonia.

Działa listowanie dysków i folderów, pasek ścieżki, wstecz/dalej/w górę/odśwież, wybór folderu, filtrowanie, sortowanie kolumn, ukryte pliki, zaznaczenie i menu kontekstowe. Stan lewego i prawego panelu jest niezależny. Zamknięcie Split zachowuje cały aktywny stan panelu.

Operacje: nowy folder, kopiowanie/przenoszenie plików i katalogów, zmiana nazwy, kosz Windows. Schowek Ctrl+C/X/V jest wewnętrzny. Konflikt nazw wymaga jawnego wyboru; folder nie jest nadpisywany ani scalany. Przenoszenie i usuwanie wymagają potwierdzenia.

Kopiowanie strumieniowe do unikalnego .partial w katalogu docelowym, dopiero potem zatwierdzenie celu; sprzątanie po anulowaniu lub błędzie. Przenoszenie na jednym dysku używa File.Move/Directory.Move. Między dyskami: kopia, weryfikacja metadanych źródła i kosz; jeśli końcowy krok się nie powiedzie, kopia w celu zostaje. Brak atomowości całej partii i brak wznowienia. Dowiązania i operacje przez nie są blokowane. Zamykanie okna w trakcie operacji najpierw ją anuluje i pozwala dokończyć sprzątanie.

## Weryfikacja

- Windows x64: kompilacja .NET 10 Release bez błędów i ostrzeżeń. Nie generowano paczek ani publish.
- 18 testów: model kart i paneli, listowanie/metadane, tworzenie i zmiana nazw, kopiowanie zagnieżdżonych katalogów, konflikty, anulowanie, sprzątanie po blokadzie pliku, blokada celu w źródle, przenoszenie, zachowanie dat i zmiana wielkości liter i blokada dowiązania junction.
- Faktyczny test UI: uruchomienie, wejście po ścieżce do izolowanego artifacts/stage2-smoke/source, Split, niezależny cel destination, zaznaczenie pliku i kopiowanie między panelami. Treść kopii odczytana i zgodna.
- Kosza Windows, przenoszenia między różnymi dyskami, uprawnień odmowy dostępu, DPI i dotyku nie sprawdzano w integracyjnym UI. Nie wykonano operacji niszczących na danych użytkownika.
- Zależności przywrócone z lokalnego cache; audyt podatności online nie jest potwierdzony.

## Ograniczenia i dalsza praca

SFTP nie jest aktywne, dashboard nie pokazuje fałszywych połączeń. Operacje lokalne są rzeczywiste. Brak trwałego zapisu lokalizacji i preferencji (etap 3), pełnej kolejki z prędkością/progresem bajtowym (etap 5), integracji schowka systemowego i drag-and-drop plików. Język angielski jest częściowy.

Repo lokalne: main. Wysyłanie do baciany/Courier pozostaje wstrzymane po poprzedniej odmowie automatycznej kontroli — brak nowej zgody na push. Bez paczek ZIP i bez releases do ukończenia projektu; CI ograniczone do build/test.

Po ocenie etapu 2 następny jest etap 3: trwałe lokalizacje, ulubione, historia i preferencje.

## Kompaktowy eksplorator

Ukończono zmiany w dwóch krokach kompilowanych osobno: rolka zamyka kartę, kompaktowe ikony zastępują opisy operacji i nawigacji, Split przeniesiony do panelu, przezroczysty separator, zaokrąglone pola i ComboBox. Menu Nowy oferuje folder i pusty plik z dowolną poprawną nazwą i rozszerzeniem; brak edytora. 19/19 testów przeszło, w tym utworzenie pliku i blokada nadpisania/traversal. W uruchomionym UI obejrzano paski i menu Nowy oraz skutecznie zamknięto dodatkową kartę środkowym przyciskiem. Bez paczek i releases.

## Odstępy paska poleceń

Pola ikon operacji poszerzone z 32 do 48 jednostek (50%). Dodano pionowe separatory grup, dolną linię paska narzędzi i delikatnie zabarwiony nagłówek kolumn z odstępem od listy. Lokalna kompilacja Desktop bez błędów i ostrzeżeń; bez paczek i releases.

## Wyszukiwanie i dyski

Pole wyszukiwania ma jaśniejsze tło, promień 9 i większy odstęp od wyboru dysku. ComboBox wskazuje dysk bieżącego folderu; dla ścieżek UNC dodaje odpowiedni katalog główny. Wstępne ustawienie zaznaczenia nie wywołuje nawigacji. Lokalna kompilacja bez błędów i ostrzeżeń; brak paczek i releases.
