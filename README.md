# ApplDispl

Control **Apple displays from Windows**: brightness and workarounds, across display generations.

Apple displays have no DDC/CI brightness control on the USB-C models, and Windows has no built-in way to drive
them. Several small projects solved that for the newest displays. ApplDispl aims to put the best ideas of those
projects in one place and extend them to the **older Cinema and Thunderbolt Displays** that they skip.

> **Status: early.** Only the 24-inch LED Cinema Display (USB PID `0x9236`) has been verified on real hardware.
> Everything else in the catalogue is taken from other people's work and marked as such. See
> [docs/findings.md](docs/findings.md).

## Goals

| Generation | Examples | Status |
|---|---|---|
| Legacy USB HID | Cinema Display, LED Cinema Display, Thunderbolt Display | Brightness read/write works on the 24" LED Cinema Display. Other PIDs are untested. |
| Studio Display family | Studio Display (gen 1 and 2), Studio Display XDR | Planned. Same HID brightness protocol, per the projects below. Untested here. |
| Pro Display XDR | | Planned. Windows' HID driver refuses it, so it needs a WinUSB driver step. |

Planned beyond brightness, taken from the projects credited below: sensor-driven auto-brightness, auto-rotate,
colour presets, a tray app, and an installer.

## What works today

A core library (`ApplDispl.Core`) and a command-line tool:

```text
appldispl probe        List Apple HID interfaces and their feature capabilities (read-only)
appldispl get          Show each display's brightness (read-only)
appldispl set <0-100>  Set brightness (writes to the display)
appldispl hold         Keep each display's HID interface open until Ctrl+C
```

Brightness is decoded by the Windows HID parser from the device's own report descriptor, so the field width (8, 16
or 32 bit) is not hard-coded. The 24" LED Cinema Display uses an 8-bit value (0 to 255); the Studio Display family
reportedly uses 32 bits (400 to 60000).

`hold` works around a real problem: on the 24" LED Cinema Display the display's USB speakers stutter unless some
program has the display's HID interface open. Confirmed on that display. See [docs/findings.md](docs/findings.md)
for what we tested.

## Download

* **Releases:** versioned, ready-to-run `appldispl-win-x64.exe` and `appldispl-win-arm64.exe` (self-contained, no .NET
  install needed) with SHA-256 checksums, on the [Releases page](../../releases).
* **Latest build:** every push to `main` also uploads the exes as an artifact of the
  [CI run](../../actions/workflows/ci.yml) (open a run, scroll to *Artifacts*; kept for 30 days).

The exes are not code-signed yet, so Windows SmartScreen may warn on first run.

## Building

```text
dotnet build ApplDispl.sln -c Release
dotnet test  ApplDispl.sln -c Release
dotnet run --project src/ApplDispl.Cli -- probe
```

Requires the .NET 8 SDK and Windows 10 or later. CI runs the same build and tests on every push and pull request
(`.github/workflows/ci.yml`). Pushing a tag like `v0.1.0` builds x64 and arm64 binaries and publishes a GitHub
release (`.github/workflows/release.yml`).

## Layout

```text
src/ApplDispl.Core   HID access, model catalogue, brightness control, handle keeper
src/ApplDispl.Cli    the appldispl command-line tool
tests/               unit tests for the logic that does not need hardware
docs/                findings and protocol notes
HidKeepAlive/        the original throwaway prototype of `appldispl hold`
```

## Credits and inspiration

This project stands on other people's work. **No third-party source code has been copied so far.** The code in this
repository is original; what we took from the projects below is knowledge of the protocol and design ideas. If we
later port code, the files concerned will say so and keep the original licence notices.

### Brightness Controller by HolstSchumacher.dk (original project, now offline)

The first Windows program to control Apple Cinema Displays over USB HID. Its Bitbucket repository
(`Gensplejs/brightnesscontroller`) is no longer online. We recovered the installers for **version 1.4.4** and
**version 1.5.7 Beta**, extracted them, and read the .NET assemblies to learn how it works: the brightness control
is HID usage page `0x0082` / usage `0x0010` (report `0x10`), the value width differs by display (8 or 16 bit), the
list of legacy product IDs it recognised, and that it re-opens displays after sleep, lock and unplug.

We do not redistribute those binaries (they are listed in `.gitignore`), we found no licence for them, and we copied
no code. If the author sees this and wants something changed, please open an issue.

### Studio-Brightness-PlusPlus by LitteRabbit-37

<https://github.com/LitteRabbit-37/Studio-Brightness-PlusPlus> (MPL-2.0). A feature-rich tray utility for the Studio
Display and Pro Display XDR: auto-brightness, auto-rotate, colour presets, HDR handling, multi-display. Its
`docs/hid-map.md` and its read-only `hid_probe` tool document Apple's HID interfaces, and its design (descriptor-driven
brightness lookup, keeping the device handle open, re-scan on device changes) shaped ours.

It is itself a fork of **studio-brightness by Sam Johnson (sfjohnson)**,
<https://github.com/sfjohnson/studio-brightness> (MPL-2.0), and credits these contributors: **FluorescentHallucinogen**
(sensor and driver work), **sse1234** (XDR support) and **oskarjiang** (Studio Display gen 2 / XDR product IDs).
**tulushev** contributed the Pro Display XDR support.

### NitTray by LinkaiQi

<https://github.com/LinkaiQi/NitTray> (GPL-3.0). A focused, polished Windows app for the Studio Display and Pro
Display XDR. Its documented detection strategy, its handling of sign-extended 32-bit HID ranges, and its approach
to the Pro Display XDR (installing WinUSB with libwdi behind one admin prompt, verifying the helper before
running it elevated) are the model for the parts of ApplDispl that are still to come.

### Others

* **PowerToys PowerDisplay** (Microsoft): our test machine showed that the 24" LED Cinema Display also answers
  DDC/CI over its video cable, which is why PowerToys can control its brightness.

## Licence

GPL-3.0-or-later. See [LICENSE](LICENSE). Chosen so that code from the GPL and MPL projects above can be combined
with ours; MPL-licensed files keep their own notices.

Apple, Cinema Display, Thunderbolt Display, Studio Display and Pro Display XDR are trademarks of Apple Inc.
ApplDispl is an independent project, not affiliated with or endorsed by Apple.
