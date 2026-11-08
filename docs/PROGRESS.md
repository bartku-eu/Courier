# Postęp — 0.1.0-preview.1

2026-11-08. Wykonano podstawy etapu 0 i pierwszy interaktywny prototyp etapu 1. Nie rozpoczęto etapu 2.

Build Release: sukces, 0 błędów i ostrzeżeń w końcowym buildzie. Publish Windows x64 framework-dependent: sukces. Testy: 4/4 przeszły (xUnit). Faktycznie uruchomiono aplikację na dostępnym Windows x64 i obejrzano Start oraz eksplorator. Nie wykonano pełnego testu DPI, dotyku ani wszystkich ekranów; nie potwierdzono konkretnej edycji Windows 11.

Paczka: artifacts/Courier-0.1.0-preview.1-win-x64-framework-dependent.zip. Nie zawiera runtime .NET.

Działa prototyp kart, lokalizacji demo, niezależnych historii paneli, Split, formularza z walidacją, motywów i demonstracyjnych transferów. Brak rzeczywistych połączeń, transferów i trwałego zapisu.

Ograniczenia: odwzorowanie makiety przybliżone; ikony plików zastępcze; lokalizacja angielska częściowa i obecnie w kodzie; część ustawień to kontrolki poglądowe; brak pełnej listy lokalizacji CRUD; wybór i sortowanie nie są jeszcze osobnym trwałym stanem każdego panelu; brak testu pełnego UI i DPI. Refaktoryzacja widoków i pełne zasoby językowe wymagane przed rozwojem funkcji.

Repo: prywatne baciany/Courier, branch main. CLI gh nie jest zalogowane; zwykła próba połączenia Git nie powiodła się. Historia lokalna i wynik ponowienia publikacji są raportowane w rozmowie. CI przygotowane, nie uruchomione.

Audyt NuGet online nie był dostępny (NU1900). Do końcowego przywracania użyto lokalnego cache z wyłączonym audytem wyłącznie w poleceniu; nie jest to pozytywny wynik audytu bezpieczeństwa.

Następny krok: ocena wyglądu przez użytkownika i uzupełnienie braków etapu 1; prawdziwe I/O dopiero po akceptacji.

## Aktualizacja 0.1.0-preview.2

Belka i karty wzorowane na D:/PROJECTS/Termsy/UI.png oraz implementacji belki Termsy. Niebieski akcent, skalowane ikony wektorowe, AcrylicBlur/Blur z fallbackiem. Przeciąganie wolnej belki i zamiana kart myszą sprawdzone w uruchomionym UI; Debian przeniesiony przed Start. Build bez ostrzeżeń i błędów; testy 5/5. Pełna macierz DPI i dotyk nadal nieprzetestowane. Publikacja GitHub nadal oczekuje na odrębną zgodę z poprzedniej rozmowy; brak próby obejścia blokady.

## Aktualizacja 0.1.0-preview.3

Poprawione ikony systemowe i ustawień, wspólna oś pionowa przycisku + oraz przycisków okna. Aktywne karty mają dolne wklęsłe łuki. TransientScrollBars obsługuje paski w całym oknie, także wewnętrzne listy i formularze. Pasek pojawia się przy kursorze w odległości do 10 jednostek od toru lub podczas przewijania; znika po 950 ms z przejściem 160 ms. Sprawdzono w działającej aplikacji domyślne ukrycie, pojawienie przy krawędzi i ukrycie po przewijaniu.
