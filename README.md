<p align="center">
  <img src="assets/images/courier.png" width="128" alt="Courier" />
</p>

<h1 align="center">Courier</h1>

<p align="center">
  A multi-tab local and SFTP file manager for Windows — dual panes, transfer queue, saved locations and secure connections.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261225003</strong> · Windows 11 x64 (desktop + Surface Go 2 at 150%); first RTM: <strong>1.0.0</strong>
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Screenshots

| Start — dark | Explorer |
| --- | --- |
| ![Start](docs/screenshots/01-start-dark.png) | ![Explorer](docs/screenshots/02-explorer-dark.png) |

| Split view | Transfer queue |
| --- | --- |
| ![Split](docs/screenshots/03-split-dark.png) | ![Transfer queue](docs/screenshots/06-transfer-queue-dark.png) |

More: [saved locations](docs/screenshots/04-locations-dark.png) · [settings](docs/screenshots/05-settings-dark.png) · [new SFTP location](docs/screenshots/07-new-location-sftp-dark.png) · [light theme](docs/screenshots/08-start-light.png). How they are generated and rendering limitations: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Features

- **Two independent panes:** each with its own history, filter, sort order, hidden-file setting and selection; supports local disks/folders and SFTP.
- **File operations:** create folders, copy files and folders, move, rename, delete to the Windows Recycle Bin; conflict handling (ask, skip, new name, overwrite file).
- **Tabs and shortcuts:** `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, internal clipboard `Ctrl+C/X/V`, `F2` rename, `Delete` to trash, `F5` refresh.
- **Drag and drop:** drag selected files to the other pane (copies into the folder shown in its path bar, including SFTP↔local and SFTP↔SFTP); local files use native Windows drag and drop to/from Explorer.
- **SFTP:** saved profiles, password or key authentication, host-key verification on first connection (a changed key blocks the connection), a separate session per pane and reconnect/disconnect.
- **Transfer queue:** shared FIFO queue with actual bytes, average speed, phase, source/destination and errors; cancel individual items or the whole queue.
- **Data and security:** passwords and passphrases never go into JSON; optional remembering uses Windows Credential Manager; state lives in `%APPDATA%/Courier/state.json` with atomic writes and a `.bak` copy.

## Tech stack

| Area | Details |
| --- | --- |
| Language | C# / .NET 10 |
| UI | Avalonia 11.3.22, Windows 11 x64 |
| SFTP | SSH.NET, Windows Credential Manager |
| Build | `YYMMDDNNN` in `build-state.json`; current `Beta · Build 261225003`; first RTM `1.0.0` |

## Getting started

Requires the .NET 10 SDK. Run `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release`, `dotnet run --project src/Courier.Desktop`. The build allocates a new Build ID automatically. In the app choose a folder, drive or type a path; files can also be dragged between panes.

Manual allocation: `python3 tools/allocate_build_id.py --phase Beta`. Isolated test profile: `Courier.Desktop.exe --data-dir <folder>`.

## Limitations

- Windows 11 x64 only; Linux is deferred until after RTM. Native drag and drop with a separate Explorer window still needs manual verification. SFTP has no trash, pause, resume or automatic retry; overwriting a remote file requires `posix-rename@openssh.com`. Folders are never merged or overwritten. Milestone packages require owner approval; no installer or code signing yet.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/PROGRESS.md](docs/PROGRESS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) · [docs/TEST_PLAN.md](docs/TEST_PLAN.md)

## License

MIT — see [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
