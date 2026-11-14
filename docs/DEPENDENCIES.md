# Zależności SFTP — 2026-11-14

## SSH.NET 2026.0.0

Przypięta stabilna wersja NuGet, licencja MIT. Używamy SftpClient: weryfikacja HostKeyReceived przed uwierzytelnieniem, ConnectAsync, niezależne sesje paneli, zwykłe pliki i katalogi oraz strumienie SftpFileStream. Operacje synchroniczne protokołu są izolowane poza wątkiem UI, z timeoutem i anulowaniem przez zamknięcie połączenia. Connect/handshake ma limit 90 s (obejmuje czas decyzji o kluczu hosta), operacje SFTP 30 s. Nie włączamy algorytmów SHA-1 dla wygody.

Źródła pierwotne: [pakiet i licencja MIT](https://www.nuget.org/packages/SSH.NET/2026.0.0), [API SftpClient](https://sshnet.github.io/SSH.NET/api/Renci.SshNet.SftpClient.html), [kod przypiętej wersji](https://github.com/sshnet/SSH.NET/tree/2026.0.0).

Nadpisywanie pliku na SFTP wymaga rozszerzenia posix-rename@openssh.com. Jeżeli serwer go nie obsługuje, aplikacja odmawia nadpisania i pozostawia istniejący cel. Nie ma niebezpiecznego zastąpienia usunięciem starego pliku.

NuGet pobrał zależności przechodnie BouncyCastle.Cryptography 2.7.0 i Microsoft.Extensions.Logging.Abstractions 8.0.3 (z DI.Abstractions 8.0.2). Pakiety nie są commitowane. Nie konfigurujemy logowania treści protokołu ani sekretów. Zmiany wersji wymagają ponownego testu handshake i transferów.

## Testowy serwer

Paramiko 5.1.0, CPython 3.13, wyłącznie do izolowanych testów loopback. Nie jest zależnością aplikacji. Fixture generuje klucze i sekrety w runtime; nie zapisuje ich w repo ani nie wypisuje. Komenda: uv run --with paramiko==5.1.0 --python 3.13 python tests/sftp_fixture.py.

Testowano hasło oraz szyfrowany klucz ECDSA; host fixture używa RSA. Pierwsza próba uwierzytelnienia prywatnym RSA w fixture Paramiko zakończyła się brakiem wspólnej metody. Nie włączano słabszych algorytmów jako obejścia. Prywatne klucze RSA/Ed25519 i rzeczywisty OpenSSH wymagają osobnej weryfikacji integracyjnej.
