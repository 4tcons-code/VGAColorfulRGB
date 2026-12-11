# VGAColorfulRGB

**Colorful RGB** is a small, lightweight tool to control the RGB lighting on **Colorful iGame** graphics cards, replacing the vendor's iGame Center / iGC.Lite software.

- One installer of about 200 KB. No ads, no heavy background apps, nothing extra to install (it uses the .NET Framework 4 that ships with Windows 10/11).
- **Applies your color as soon as the PC boots**, even before the login screen, through a tiny Windows service. The service also re-applies the color after the PC wakes from sleep.
- You only open the app when you want to change something: pick a color, set the brightness, or turn the lights off.

> This is a community project. It is **not official software and is not affiliated with or endorsed by Colorful**. The Colorful and iGame names and the iGame emblem used in the icon are trademarks of Colorful Group; they are used here only to identify the supported cards. The control protocol was worked out by analyzing the official software, for interoperability only. Use at your own risk.

## Supported cards

| Card ID | Lighting | Tested card | Status |
|---|---|---|---|
| `0x5501` | 1 zone | iGame RTX 5070 White | ✅ Verified on real hardware |
| `0x5502` | 50 LEDs | — | ⚠️ Implemented from the vendor software, untested |
| `0x6602` | 80 LEDs | — | ⚠️ Implemented from the vendor software, untested |

Using a different Colorful card? Open the app: the status line shows **your card's ID**. Please post that ID and your card's model in [Issues](../../issues) so support can be added (see **Contributing** below).

## Installation

1. Download `ColorfulRGB-Setup-x.y.z.exe` from [Releases](../../releases).
2. Run it and click **Yes** when Windows asks for administrator rights. They are needed to create the service that applies the color at boot.
3. **Uninstall iGame Center / iGC.Lite** if it is still installed. It keeps writing colors to the card and will override this tool.

The installer is signed with a self-issued **4tcons** certificate. Because that certificate is not issued by a certificate authority, Windows SmartScreen may still show a warning. Click **More info → Run anyway**. If you prefer, build it yourself from source (see below).

**Uninstall:** *Settings → Apps → Colorful RGB → Uninstall*.

## How it works

| Component | Location |
|---|---|
| App and service | `C:\Program Files\ColorfulRGB\ColorfulRGB.exe` |
| Service | `ColorfulRGB` (runs `ColorfulRGB.exe --service`, starts automatically) |
| Settings | `C:\ProgramData\ColorfulRGB\config.ini` |
| Service log | `C:\ProgramData\ColorfulRGB\service.log` |

The card does not remember its color when the PC is powered off, so the service re-applies it at boot, after sleep, and at login. Commands are sent over the GPU's I2C bus through NVAPI, which is part of the regular NVIDIA driver, so no extra driver is needed.

## Building from source

All you need is Windows. No Visual Studio or SDK:

```bat
build.bat
```

The output goes to `dist\`. The compiler is the `csc.exe` that comes with .NET Framework 4 in Windows.

```
src/ColorfulRGB.cs   app, service, NVAPI I2C, card protocol
src/Common.cs        shared code: paths, service, UI styling
src/Setup.cs         installer (embeds ColorfulRGB.exe)
assets/              icon, admin manifest for the installer
docs/PROTOCOL.md     I2C protocol and how to add a new card
```

## Contributing

Support for more Colorful cards is very welcome.

- **You have a card but don't code:** open an Issue with your card's model and the ID shown in the app. Attaching `service.log` helps too.
- **You code:** read [docs/PROTOCOL.md](docs/PROTOCOL.md). Adding a card usually only means changing `Card.Find()` and `Card.SetColor()` in `src/ColorfulRGB.cs`. Then open a Pull Request and say which card you tested on.

Open ideas: effects (breathing, rainbow), older cards that use I2C address `0x58`, and Colorful's AMD/Intel cards.

## License

[MIT](LICENSE) © 2026 4tcons
