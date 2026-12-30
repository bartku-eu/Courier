<p align="center">
  <img src="assets/images/courier.png" width="128" alt="Courier" />
</p>

<h1 align="center">Courier</h1>

<p align="center">
  A multi-tab local and SFTP file manager for Windows — dual panes, transfer queue, saved locations and secure connections.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230057</strong> · Windows 11 x64 (desktop + Surface Go 2 at 150%); first RTM: <strong>1.0.0</strong>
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

| Settings — general | Settings — appearance |
| --- | --- |
| ![Settings](docs/screenshots/05-settings-dark.png) | ![Settings appearance](docs/screenshots/14-settings-appearance-dark.png) |

More: [saved locations](docs/screenshots/04-locations-dark.png) · [settings — shortcuts](docs/screenshots/15-settings-shortcuts-dark.png) · [settings — connections](docs/screenshots/16-settings-connections-dark.png) · [settings — about](docs/screenshots/17-settings-about-dark.png) · [settings — about (light)](docs/screenshots/20-settings-about-light.png) · [settings — light](docs/screenshots/18-settings-light.png) · [new SFTP location](docs/screenshots/07-new-location-sftp-dark.png) · [new tab](docs/screenshots/12-new-tab-dark.png) · [many tabs / overflow arrows](docs/screenshots/13-many-tabs-dark.png) · [split — per-pane tabs](docs/screenshots/19-split-tabs-dark.png) · [light theme](docs/screenshots/08-start-light.png). How they are generated and rendering limitations: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Features

- **Two independent panes:** each with its own tab strip (own tabs, active tab, overflow scrolling and `+`), history, filter, sort order, hidden-file setting and selection; drag a tab to the right half of the tab bar or use the tab context menu to split; closing the last right-pane tab collapses the split; supports local disks/folders and SFTP.
- **File operations:** create folders, copy files and folders, move, rename, delete to the Windows Recycle Bin; conflict handling (ask, skip, new name, overwrite file).
- **Tabs and shortcuts:** fixed 180×36 DIP tabs with an accent underline, overflow arrows that step by 180 DIP (disabled at the ends), mouse-wheel and horizontal-gesture scrolling, and automatic scrolling to the active tab; `Ctrl+T` / `Ctrl+W` / `Ctrl+Tab`, internal clipboard `Ctrl+C/X/V`, `F2` rename, `Delete` to trash, `F5` refresh.
- **Appearance and settings:** flat non-transparent title bar with native Windows 11 DWM rounded window and dialog corners (drag, resize, snap, shadow and maximize/restore preserved), plus 1 DIP hairline radii on tabs, menus, popups and tooltips; 4 DIP cards with 16 DIP padding; redesigned settings with cards, custom 44×24 DIP switches, theme preview tiles and six sections (General, Appearance, Transfers, Connections, Shortcuts, About); the two-pane About panel shows separate Version and Build fields, creator BARTKU.EU and website/GitHub links (Facebook/X coming soon); Polish/English UI with light, dark and system themes.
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
| Build | `YYMMDDNNN` in `build-state.json`; current `RC · Build 261230057`; first RTM `1.0.0` |

## Getting started

Requires the .NET 10 SDK. Run `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release` (unit tests plus headless Avalonia UI tests in `tests/Courier.UiTests`) and `dotnet run --project src/Courier.Desktop`. The build allocates a new Build ID automatically. In the app choose a folder, drive or type a path; files can also be dragged between panes. Documentation screenshots: `dotnet run --project tools/Courier.Screenshots -c Release -- docs/screenshots`.

Manual allocation: `python3 tools/allocate_build_id.py --phase RC`. Isolated test profile: `Courier.Desktop.exe --data-dir <folder>`.

## Releases

Current RC candidate: **RC · Build 261230057** — [GitHub Releases](https://github.com/bartku-eu/Courier/releases/tag/rc-261230057).

| Package | Platform | Deployment | Requirements |
| --- | --- | --- | --- |
| [`Courier-RC-261230057-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/Courier-RC-261230057-windows-x64-framework-dependent.zip) | Windows 11 x64 | Framework-dependent | Requires .NET 10 Desktop Runtime (x64) |
| [`Courier-RC-261230057-windows-x64-self-contained.zip`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/Courier-RC-261230057-windows-x64-self-contained.zip) | Windows 11 x64 | Self-contained | No .NET runtime installation required |

Checksums: [`SHA256SUMS.txt`](https://github.com/bartku-eu/Courier/releases/download/rc-261230057/SHA256SUMS.txt). All packages are attached to the [GitHub Release](https://github.com/bartku-eu/Courier/releases/tag/rc-261230057).

Extract the ZIP and run `Courier.Desktop.exe`. These are RC test packages: no installer and no code signing yet. RC is a candidate and does not replace the future 1.0.0 RTM release.

## Limitations

- Windows 11 x64 only; Linux is deferred until after RTM. Native drag and drop with a separate Explorer window still needs manual verification. Automated UI checks are headless; real Windows 11 rendering, DWM corners, touch, screen reader and 125–200% DPI scaling on the Surface Go 2 still require manual verification. SFTP has no trash, pause, resume or automatic retry; overwriting a remote file requires `posix-rename@openssh.com`. Folders are never merged or overwritten. This is an RC candidate (Windows 11 x64) published as framework-dependent and self-contained ZIP packages in GitHub Releases; no installer or code signing yet.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/PROGRESS.md](docs/PROGRESS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) · [docs/TEST_PLAN.md](docs/TEST_PLAN.md)

## License

MIT — see [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
