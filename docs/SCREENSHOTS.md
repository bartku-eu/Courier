# Zrzuty ekranu

Obrazy w katalogu `docs/screenshots` zostały wyrenderowane poza ekranem przez **Avalonia Headless** (Skia, skala 100%) w fazie RC (Build ID `YYMMDDNNN`). W oknach znajdują się wyłącznie dane syntetyczne — żadne pliki ani profile użytkownika nie są używane.

## Galeria

### Start — motyw ciemny

![Start](screenshots/01-start-dark.png)

Ulubione lokalizacje lokalne i SFTP, ostatnio otwierane foldery, wyszukiwarka i skróty.

### Eksplorator — pojedynczy panel

![Eksplorator](screenshots/02-explorer-dark.png)

Pasek ścieżki, wybór dysku, filtr, ukryte pliki, pasek operacji na ikonach oraz zaznaczenie wielu plików.

### Split — dwa niezależne panele

![Split](screenshots/03-split-dark.png)

Dwa panele z własną ścieżką, historią i zaznaczeniem; każdy panel ma osobny pasek zakładek, aktywny panel ma niebieski akcent, uchwyt ma 15 px.

### Zapisane lokalizacje

![Lokalizacje](screenshots/04-locations-dark.png)

Profile lokalne i SFTP, ulubione, wyszukiwanie oraz akcje otwórz/edytuj/duplikuj/usuń.

### Ustawienia — ogólne

![Ustawienia](screenshots/05-settings-dark.png)

Nowy panel ustawień: lewa nawigacja, karty 4 DIP, język, domyślny Split, ukryte pliki, potwierdzenia i polityka konfliktów nazw.

### Ustawienia — wygląd

![Ustawienia — wygląd](screenshots/14-settings-appearance-dark.png)

Wybór motywu w trzech kafelkach z podglądem: Ciemny, Jasny i Systemowy.

### Ustawienia — skróty

![Ustawienia — skróty](screenshots/15-settings-shortcuts-dark.png)

Skróty klawiaturowe w czytelnych wierszach z klawiszami.

### Ustawienia — połączenia

![Ustawienia — połączenia](screenshots/16-settings-connections-dark.png)

Zarządzanie lokalizacjami oraz informacje o bezpieczeństwie SFTP.

### Ustawienia — o aplikacji

![Ustawienia — o aplikacji](screenshots/17-settings-about-dark.png)

Dwuczęściowy panel: logo, nazwa, opis, osobne pola Wersja i Build; po prawej Twórca BARTKU.EU z linkami Strona internetowa/GitHub i nieaktywnymi slotami Facebook/X; pod panelem System i Dane aplikacji.

### Ustawienia — o aplikacji (motyw jasny)

![Ustawienia — o aplikacji (jasny)](screenshots/20-settings-about-light.png)

Panel O aplikacji w jasnym motywie.

### Ustawienia — motyw jasny

![Ustawienia — motyw jasny](screenshots/18-settings-light.png)

Panel ustawień w jasnym motywie.

### Kolejka transferów

![Kolejka](screenshots/06-transfer-queue-dark.png)

Panel kolejki po zakończonej kopii lokalnej: ścieżki źródła i celu, stan, pasek postępu i licznik transferów.

### Nowa lokalizacja SFTP

![Nowa lokalizacja SFTP](screenshots/07-new-location-sftp-dark.png)

Formularz profilu SFTP: host, port, użytkownik, metoda uwierzytelniania i folder początkowy. Sekret podaje się przy połączeniu.

### Wyszukiwanie w belce

![Wyszukiwanie w belce](screenshots/09-search-open-dark.png)

Pole szukania jest ukryte pod ikoną lupy (lub `Ctrl+F`) i filtruje listę aktywnego panelu.

### Ukryte pliki

![Ukryte pliki](screenshots/10-hidden-files-dark.png)

Ikona oka w pasku adresu jest niebieska z promieniami, gdy ukryte pliki są widoczne.

### Nowa karta — dwa paski Start

![Nowa karta](screenshots/12-new-tab-dark.png)

### Menu wyboru lokalizacji

![Menu wyboru lokalizacji](screenshots/11-location-menu-dark.png)

Menu folderu/serwera: bieżąca lokalizacja oznaczona ✓, dodawanie i zarządzanie lokalizacjami.

### Wiele kart — strzałki przewijania

![Wiele kart](screenshots/13-many-tabs-dark.png)

Stałe karty 180×36 DIP; strzałki pojawiają się po prawej tylko przy nadmiarze.

### Split — osobne zakładki paneli

![Split — osobne zakładki](screenshots/19-split-tabs-dark.png)

Dwa niezależne paski zakładek 180×36 DIP wyrównane do paneli; aktywny panel ma akcent.

### Start — motyw jasny

![Start w jasnym motywie](screenshots/08-start-light.png)

Ten sam pulpit startowy w jasnym wariancie motywu.

## Ponowne wygenerowanie

Z katalogu repozytorium:

```powershell
dotnet run --project tools/Courier.Screenshots -c Release -- docs/screenshots
```

Narzędzie `tools/Courier.Screenshots`:

- używa `Avalonia.Headless` 11.3.22 z `UseHeadlessDrawing = false`, czyli prawdziwego renderowania Skia bez okna systemowego;
- buduje izolowane dane demonstracyjne (foldery `Dokumenty` i `Projekty`, cztery profile, historia) w `/home/courier` na systemach uniksowych lub w katalogu tymczasowym na Windows; katalog nadpisuje tylko wtedy, gdy zawiera plik znacznika `.courier-screenshot-demo`;
- pozwala wskazać inny katalog danych przez `COURIER_SCREENSHOT_ROOT`;
- nie jest częścią `Courier.slnx` ani CI i nie jest zależnością aplikacji.

## Ograniczenia renderowania

- Belka i dialogi są płaskie i nieprzezroczyste (bez Acrylic/Mica/Glass); zrzut pokazuje kolory i układ, ale nie weryfikuje efektów pulpitu.
- Headless renderuje samą zawartość okna: brak natywnej ramki, cienia i systemowego zaokrąglenia DWM (na Windows 11 okna zaokrągla DWM natywnie, jak w Noteixie).
- Obrazy powstały na Linuksie z czcionką DejaVu Sans (brak Segoe UI), więc metryki tekstu różnią się nieznacznie od Windows.
- Skala 100%. Macierz DPI 125–200%, dotyk, czytnik ekranu i okno 600×440 nadal wymagają ręcznej weryfikacji na Windows.
- Zrzuty nie zastępują testów manualnych opisanych w [TEST_PLAN.md](TEST_PLAN.md).
