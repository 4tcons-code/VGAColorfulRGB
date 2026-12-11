# VGAColorfulRGB

Project name: **VGAColorfulRGB** (GitHub repo). The app itself is still named "Colorful RGB" (`ColorfulRGB.exe`, service `ColorfulRGB`) so new installers upgrade existing installs.

A small replacement for iGame Center / iGC.Lite that controls the RGB lighting on Colorful iGame cards.
Written in C# (.NET Framework 4, WinForms) and built with the `csc.exe` that ships with Windows. No SDK or NuGet.
Protocol details and how to add a new card: see `docs/PROTOCOL.md`.

## Layout

- `src/ColorfulRGB.cs`: NVAPI I2C (`Nv`), card protocol (`Card`), settings (`Settings`), Windows service (`Svc`), color window (`MainForm`), uninstall.
- `src/Common.cs`: code shared by the app and the installer: paths, service management, shortcuts, dark UI styling.
- `src/Setup.cs`: the installer. Embeds `ColorfulRGB.exe` as resource `app.exe` and runs elevated.
- `assets/icon.ico`: RGB ring with the iGame emblem in the middle (taken from the vendor logo, text removed). The author chose to use it for the public release too; the README states that the logo belongs to Colorful.
- `assets/admin.manifest`: `requireAdministrator`, attached to the installer only.
- `build.bat` → `dist/ColorfulRGB-Setup-<VER>.exe`. Bumping the version touches 4 places: `VER` in build.bat, `App.Version` in Common.cs, `AssemblyVersion`/`AssemblyFileVersion` in ColorfulRGB.cs and Setup.cs.
- The author is **4tcons**: `AssemblyCompany`, `Publisher` in the uninstall entry, LICENSE (MIT).
- Repo: https://github.com/4tcons-code/VGAColorfulRGB. The installer is published as a GitHub Release asset (`gh release create`), never committed. Commits use the GitHub noreply email.

## Runtime architecture

- **Service `ColorfulRGB`** (LocalSystem, automatic start): `ColorfulRGB.exe --service`. Applies the color:
  - at boot (up to 60 retries, 2 seconds apart),
  - after waking from sleep (`ResumeAutomatic`, 3-second delay),
  - at login (`SessionLogon`, 2-second delay).

  Log: `C:\ProgramData\ColorfulRGB\service.log`.
- **App** (normal user rights, no tray icon): open it, change the color, settings are saved, closing the window exits. Only one window at a time (EventWaitHandle `ColorfulRGB_show`). A card with an unsupported ID is shown with its ID (`Card.Leds == 0`).
- **Settings**: `C:\ProgramData\ColorfulRGB\config.ini` (`color=RRGGBB`, `brightness=0-100`, `off=0/1`). The installer grants `BUILTIN\Users: Modify` on this folder so the non-elevated app can write it.
- **Install location**: `C:\Program Files\ColorfulRGB`. Shortcuts in the common Start Menu and Desktop. Uninstall entry under `HKLM\...\Uninstall\ColorfulRGB`.
- **Uninstall**: `ColorfulRGB.exe --uninstall`. Requests UAC if not elevated. Stops and deletes the service, removes shortcuts, registry and ProgramData, then deletes the install folder via `cmd`.
- The installer cleans up the old 1.0 version (per-user install, autostart via HKCU Run) and migrates its settings to ProgramData.

## Verified cards

- ID `0x5501` (RTX 5070 White, subsystem `7377:1501`): command `0x0312`, verified on real lights.
- `0x5502` and `0x6602` (command `0x0401`) are implemented from the vendor software only, untested.

## Verified facts / things to remember

- NVAPI I2C works from a LocalSystem service in session 0 (before login) and from a normal user app.
- The HKCU `Run` key is **not reliable**: on a test reboot Windows skipped the entry. Do not go back to it; the service replaced it.
- The card does not store the color in flash, so it must be re-applied at every boot.
- iGame Center / iGC.Lite writes colors 30 times per second and overrides this tool. It must be uninstalled.
- When calling `csc` from bash, a path like `src/x.cs` is parsed as the option `/x.cs`. Call it through PowerShell or build.bat with `\` paths.
- The installer runs elevated, so UI automation (UIPI) cannot click it; the user has to. Check the result through the service status and `service.log`.
- PowerShell 5.1 shows `service.log` (UTF-8 without BOM) as garbled text. Read it with `Get-Content -Encoding UTF8`.
- Code signing: a self-issued `CN=4tcons` code signing certificate in `Cert:\CurrentUser\My`, signed with `Set-AuthenticodeSignature` plus a timestamp (done by build.bat when the certificate exists). Never commit a `.pfx` file.
- `gh` may fail with "connection was aborted by the software in your host machine" while AdGuard VPN is on; turn it off temporarily.
