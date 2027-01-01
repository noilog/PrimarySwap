# PrimarySwap 1.3.5

[日本語](README.md) · English · [Privacy](PRIVACY.md) · [Build](BUILD.md)

**Launch games on a preferred monitor from your usual launcher.** PrimarySwap runs in the Windows notification area and helps when a game always opens on the primary display. All features are free for personal and commercial use by individuals and organizations.

**[Download for Windows (PrimarySwap-win.zip)](https://github.com/noilog/PrimarySwap/releases/latest/download/PrimarySwap-win.zip)** · [Latest release and SHA-256](https://github.com/noilog/PrimarySwap/releases/latest) · [All releases](https://github.com/noilog/PrimarySwap/releases)

When a registered game starts, PrimarySwap temporarily makes its chosen display primary for Windows. By default it restores the previous primary display after the game covers the target display for two seconds. It cannot move a running game. If the game remembers its monitor, use that setting first.

![Monitor 2 selected for a game](screenshots/main-en.png)

## Install

**Recommended setup** · Windows 11 x64, .NET Framework 4.8 or later, and at least two displays in extended mode.

1. Download `PrimarySwap-win.zip` above. The GitHub “Source code” archives are for developers.
2. Right-click the ZIP and choose **Extract All**.
3. Run `PrimarySwap.exe` from the folder containing `README.txt`. Administrator rights are normally unnecessary.

Official version 1.3.5 is unsigned. If Windows warns you, check the source and SHA-256 on the release page. Do not run a file you cannot verify.

## Set up once

1. Launch your game normally. Click **Add** and choose the game window. Selecting the launcher monitors the launcher instead.
2. If missing, browse for an executable or drop an .exe or a direct .lnk shortcut.
3. Use **Identify displays** and select a monitor in the diagram. Changes save automatically.
4. Exit the game and launch it again. For future sessions, keep PrimarySwap running and launch games as usual.

![Selecting a running game](screenshots/picker-en.png)

Images show the actual forms rendered with fictional data. Closing the window keeps monitoring active. Double-click the tray icon to reopen or right-click and choose Exit. You can change language and theme or enable startup at sign-in.

## Troubleshooting

Switching affects Windows globally. Displays may flicker and other windows may move. Detection can be too late for some games. Check History. If restoration happens too early, right-click the game and open Game settings to select a delay or wait for exit. The default mode attempts restoration after at most 90 seconds.

A crash cannot restore the display immediately. Restart PrimarySwap and review the recovery prompt, or select the original monitor in Windows Settings → System → Display and make it primary again.

## Update or uninstall

![Example prompt using fictional version 1.4.0](screenshots/update-en.png)
*The update prompt shows a fictional version (1.4.0) for illustration.*


Release-channel builds check GitHub about 15 seconds after startup and every 24 hours. Turn off automatic checks in About. Use Check for updates in About or the tray menu for a manual check. Automatic notices wait for 60 quiet seconds after registered games or full-screen activity. Pending notices survive restarts. Each release is announced once and remains accessible via Update ready. Later dismisses the dialog. Skip this version hides automatic notices for that release.

Only Update now downloads the ZIP. Manual updates are available during games and full-screen activity. If a display change is pending, confirm to restore the primary monitor first. This may affect the game display. A failed restoration cancels the update. Monitoring pauses briefly during restart. An open window returns with the new version shown for five seconds. Tray updates show a notification instead. The app attempts rollback if installation or startup fails. Do not power off during installation. If recovery fails, exit, preserve the .previous backups in the indicated folder and extract a fresh official ZIP elsewhere.

For a manual upgrade, exit the old version from the tray, extract the new ZIP in a separate folder and run PrimarySwap.exe. On first launch, v1.3.5 copies registrations, settings and history from %LOCALAPPDATA%\ScreenLaunch to %LOCALAPPDATA%\PrimarySwap without replacing existing files. The old startup shortcut is migrated too. Use the new version from then on.

To uninstall, disable startup, exit via the tray and remove the extracted files. Review both data folders before deleting any settings or history.

## Transparency and terms

Inspect [source](src/) and [tests](tests/) to verify process detection, display changes and data handling. See [build instructions](BUILD.md) and [differences from the official build](docs/DIFFERENCES.md).

[Official terms](docs/利用規約.txt) · [Source Available License v1.0](LICENSE)

Unmodified official releases may be shared within the same organization. Internal distribution of source or custom builds requires prior permission.

Inspection, private modification and builds for your own use, and forks under GitHub’s terms are allowed. Unauthorized reuse and redistribution are prohibited. Do not sell the software. Custom builds are unsupported.

[Contact and permissions](https://midnight-online.com/toiawae/) · [Optional support via OFUSE](https://ofuse.me/noilog)

Donations do not unlock features. Redact paths, names and timestamps before sharing reports.

© 2026 Noilog
