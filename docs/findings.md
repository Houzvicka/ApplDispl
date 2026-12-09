# Findings

What we have actually verified, and what is still only reported by other projects. Date of the tests: December 2026.

## Test hardware

One Apple **LED Cinema Display (24-inch)**, USB vendor `0x05AC`, product `0x9236`, connected to a Windows 11 PC.
Nothing else was tested.

## The display's USB layout (as seen by Windows)

The display is a USB hub with several functions behind it:

| Function | Product ID | Windows driver |
|---|---|---|
| HID: brightness control | `0x9236` | in-box HID |
| Apple USB audio device (speakers and microphone) | `0x2912` | in-box USB Audio |
| iSight camera | `0x8508` | in-box camera driver (one sub-interface showed an error) |
| Internal hubs | `0x9136`, `0x9137`, `0x1006` | in-box hub |

## Brightness (verified)

`appldispl probe` on this display reports one HID interface with these feature values:

```text
page 0x0080 usage 0x0002 report 0x02  8-bit x128  range 0..255
page 0x0082 usage 0x0010 report 0x10  8-bit x1    range 0..255   <== brightness
page 0xFF92 usage 0x00E1 report 0xE1  16-bit x1   range 0..1
page 0xFF92 usage 0x00FC report 0xFC  16-bit x4   range 0..1
page 0xFF92 usage 0x00FD report 0xFD  16-bit x7   range 0..1
```

* Brightness is **HID usage page `0x0082`, usage `0x0010`, report `0x10`, an 8-bit value from 0 to 255**.
  The Studio Display family is reported to use a 32-bit value from 400 to 60000, so the width must come from the
  report descriptor and not be assumed.
* The largest feature report is 129 bytes, and `HidD_GetFeature` needs a buffer of exactly that length.
* The same display also answers **DDC/CI** over its video cable (PowerToys PowerDisplay controls it that way,
  VCP code `0x10`, maximum 255). So on this old generation the USB HID path is one of two ways to set brightness.
  The newer USB-C displays have no DDC/CI.

## Stuttering USB audio (verified workaround, cause unknown)

Symptom: audio played through the display's speakers cuts out roughly every ten seconds. Audio through the PC's own
speakers is fine at the same time.

| Test | Result |
|---|---|
| Nothing holding the display's HID interface open | Stutters. |
| A process holds the HID interface open and does nothing else (no reads, no writes) | **Audio is fine.** |
| No handle held, USB selective suspend set to Disabled (plugged in and battery), cable not re-plugged | Stutters, same as before. |
| PowerToys PowerDisplay running | No effect. It uses DDC/CI and never opens the HID interface. |

So an open HID handle fixes it and the global USB selective-suspend setting does not. The mechanism is **not
understood**. A possible explanation is that the Windows HID class driver treats an unopened interface differently
(power or idle handling) and the display's audio function, which shares the same USB device, is affected. We have
not shown that. Re-plugging the cable after changing the power setting was not tested.

`appldispl hold` implements the workaround and was confirmed on this display: with the prototype stopped and
`hold` running, the audio stayed clean. The earlier `HidKeepAlive` prototype behaved the same way.

## Reported by other projects, not verified here

Product IDs and brightness ranges for the Studio Display (`0x1114`), Studio Display gen 2 (`0x1118`),
Studio Display XDR (`0x1116`) and Pro Display XDR (`0x9243`), and the product IDs in the legacy list other than
`0x9236`, come from the projects credited in the README. The catalogue marks each entry with how we know it.
