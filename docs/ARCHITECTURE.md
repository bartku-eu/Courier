# Architektura

Etap 1: jeden projekt Desktop, model stanu ShellViewModel, TabState i PanelState oddzielony od kontrolek Avalonia. Widoki są budowane w C#, bez generowania XAML. To uproszczony fundament MVVM; DI i warstwa providerów zostaną dodane wraz z rzeczywistym I/O.

Każda karta ma własne dwa stany paneli i historie nawigacji. Wyłączenie Split zachowuje aktywny panel. Zamknięcie ostatniej karty odtwarza Start.

Przyszłe IFileProvider: asynchroniczne listowanie i operacje ze strumieniami i CancellationToken. LocalFileProvider i SftpFileProvider poza widokami. SSH.NET wymaga osobnej weryfikacji wersji i licencji przed etapem 4; nie jest zależnością prototypu.

Preferencje: docelowo wersjonowany JSON z atomowym zapisem w AppData/XDG. Sekrety wyłącznie w magazynie systemowym, bez plaintext fallbacku. Zaufanie do kluczy hosta wymaga świadomej decyzji przy pierwszym połączeniu.

Avalonia 11.3.22 jest przypięta dla powtarzalnego prototypu. Źródło pakietu i licencji: https://www.nuget.org/packages/Avalonia/11.3.22 .
