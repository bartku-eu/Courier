# Architektura

- Courier.Core: IFileProvider, FileEntry, LocalFileProvider, walidacja ścieżek i operacje asynchroniczne; brak zależności UI.
- Courier.Desktop: ShellViewModel, niezależne PanelState/TabState, FileExplorer jako widok i koordynator dialogów, MainWindow i osobny WindowChrome.
- Courier.Tests: testy na izolowanych katalogach tymczasowych oraz testy stanu kart.

Operacje dyskowe wykonują się poza wątkiem UI. Wyniki listowania mają numer generacji, aby starsza odpowiedź nie zastąpiła nowej ścieżki. Anulowanie przy zamykaniu okna przerywa I/O; zamknięcie podczas operacji czeka na anulowanie i wymaga ponownego użycia przycisku zamknięcia.

Kopia jest zatwierdzana z tymczasowego pliku/katalogu docelowego. Bezpieczeństwo dowiązań: odrzucamy reparse points w źródle, celu, przodkach i drzewie kopiowanym. Nie zastępuje to systemowych ACL ani ochrony przed wrogim procesem zmieniającym ścieżki równolegle.

Kosz: Microsoft.VisualBasic.FileIO z RecycleOption.SendToRecycleBin, systemowe dodatkowe potwierdzenia i zgłaszanie anulowania. Na innych platformach jawny brak implementacji kosza, bez trwałego fallbacku.

Przenoszenie na jednym dysku jest systemową zmianą ścieżki. Przenoszenie między dyskami używa zatwierdzonej kopii i kosza źródła po sprawdzeniu metadanych; błąd pozostawia źródło i cel. Cała partia nie jest transakcyjna.

Przyszłe etapy: wersjonowany JSON w AppData/XDG z atomowym zapisem; SftpFileProvider i magazyny sekretów bez plaintext; pełna kolejka transferów. SSH.NET nie jest jeszcze zależnością i wymaga osobnej weryfikacji.
