# Weryfikacja etapu 2

## Wykonane

18 testów automatycznych: 5 testów modelu kart/paneli i 13 testów providera na plikach tymczasowych. Listowanie, tworzenie/zmiana nazw, zagnieżdżone kopie, pomijanie/nowa nazwa/nadpisanie/anulowanie konfliktu, anulowanie tokenem, błąd zablokowanego pliku, sprzątanie .partial, niedozwolony cel w źródle, przeniesienie na jednym dysku, data modyfikacji, zmiana wielkości liter i blokada junction. Test junction tworzy wyłącznie dowiązanie w izolowanym katalogu tymczasowym i usuwa samo dowiązanie.

Ręczny smoke Windows x64: Start, lokalna ścieżka, Split, niezależna ścieżka celu, zaznaczenie klawiaturą i kopiowanie do drugiego panelu; odczyt i zgodność treści kopii.

## Pozostałe testy integracyjne

Kosz Windows i anulowanie jego dialogu, przenoszenie między dyskami, dyski sieciowe, brak uprawnień i miejsca, duże katalogi, równoległe zmiany źródła, DPI 100–200%, dotyk, mały ekran. Testy zmian plików zawsze w odrębnym katalogu tymczasowym.

Nie uruchamiać testów destrukcyjnych na danych użytkownika. Brak paczek ZIP, publish i releases do ukończenia projektu.
