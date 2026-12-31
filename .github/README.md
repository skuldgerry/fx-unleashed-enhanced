<p align="center">
  <img src="../assets/brand/lockup-enhanced.png" alt="FX Unleashed Enhanced" width="460">
</p>

<p align="center">
  An enhanced edition of <a href="https://github.com/fxunleashed/fx-unleashed"><b>FX Unleashed</b></a>, the free SimHub
  plugin for the Simagic FX Pro, GT Neo and FX: more ways to see your lights on the wheel while you set them up, alerts on
  single buttons, buttons and encoders in colours of their own, a driver number screensaver, measured shift lights for
  some iRacing cars, and a backup of your settings.
</p>

> [!IMPORTANT]
> **Use the original FX Unleashed.** It is ziadkadry99's work, and the project to use and support:
> [fxunleashed/fx-unleashed](https://github.com/fxunleashed/fx-unleashed) and [fxunleashed.com](https://fxunleashed.com).
> This edition is just my own changes for my own use case; I decided to make it public in case someone finds them
> helpful. My dashes and my lights profile are in [fx-unleashed-dashes](https://github.com/skuldgerry/fx-unleashed-dashes).

> **An independent community project.** FX Unleashed Enhanced is a modified version of FX Unleashed by ziadkadry99. It
> is not made or supported by the FX Unleashed project, and neither is affiliated with, endorsed by or supported by
> Simagic. Simagic, FX Pro and SimPro Manager are trademarks of their owners, used only to say which hardware this works
> with. The software is provided "as is", without warranty of any kind. Use it at your own risk.

## Built on FX Unleashed

All the real work behind this plugin is **[FX Unleashed](https://github.com/fxunleashed/fx-unleashed)** by
**ziadkadry99** and its contributors: the plugin itself, Unleashed mode and its custom firmware, the dash format and
designer, the library, the lights engine and everything else. Its website is **[fxunleashed.com](https://fxunleashed.com)**.
This edition follows each FX Unleashed release. **Enhanced 0.8.12** is based on **FX Unleashed 0.8.1**.
The last digit identifies the Enhanced revision.

For setup, the custom firmware, dashes, the library and everything not listed here, the original documentation applies:
its **[README](../README.md)**, its **[setup guide](../docs/setup.md)** and its website. Every change of this edition is
listed in [CHANGES-ENHANCED.md](../CHANGES-ENHANCED.md).

## [Dashes and tools](https://github.com/skuldgerry/fx-unleashed-dashes)

The wheel can check for changes 60 times a second. Enhanced adds optional [per-field sampling](../docs/dash-format.md#sampling-in-enhanced)
for expensive readouts. Gear changes, warning visibility and colour thresholds can still respond on the next tick.
The actual rate depends on SimHub's data, the dash and the wheel.

[Download the FX Pro dash pack](https://github.com/skuldgerry/fx-unleashed-dashes/releases/tag/dashes-v1.1.0) for the
GT default, R8, M4, Z06, Huracán and Temerario. Each file can be imported separately.
The plugin's GT3 light profiles also work with other dashboards.

## What's added

### See it on the wheel, right where you edit it

Every part of the lights editor has a **play** button. Press it and the wheel stays in that state (driving, a menu, the
engine off, the start-up, the pit limiter...) with your lights, and **follows every change you make**: pick another effect,
colour or brightness and the wheel shows it at once. Press **stop**, leave the tab or start a game to give the wheel back.
An info mark next to each one says what you should see.

- **Show on the wheel**, top right of the preview, holds the state picked under "Preview as".
- Each **rev bar extra** (pit speed, refuelling, brake bias, launch aid...), the **encoder levels** and **every alert in
  turn** play their scripted scenario.

![The lights editor: "Your lights" with its play button and links, and a section with play and info](../docs/enhanced/play-buttons.png)

### Try any alert

Each alert has its own play button: the wheel shows it as if its moment had come, over the driving lights, and follows its
colour, lights, rhythm and style as you change them. No need to wait for a blue flag to see what it looks like.

![The alerts list with a play button on each alert, the button picker open, and a custom alert that stays on](../docs/enhanced/alerts.png)

### Alerts on single buttons

An alert can light **single buttons' own lights**, next to or instead of the light groups: press the alert's buttons icon
and pick them on a drawing of the wheel (click their lights, or press the buttons on the wheel). And a custom alert can
**stay on** for a number of seconds after its condition was last true, for values that only flicker on for an instant.

The example this was made for: the button you flash your headlights with lights up when the car really flashes. In
iRacing, `DataCorePlugin.GameRawData.Telemetry.dcHeadlightFlash` is true for only about 70 ms per press; with
**Stays on: 2.5 s** the button lights for the whole flash. Another: two buttons blinking while the pit limiter is on (a
custom alert on `pitLimiter`, with those two buttons picked).

![The headlight button lights up for the whole flash in iRacing](../docs/enhanced/flash.gif)

The FX Pro comes with its **usual button map**, so a button's light works without mapping the buttons first (map them
yourself if one lights the wrong light). The Button lights card now says what the map is for, separately from the colour
of "Light a button while it's pressed".

![The Button lights card](../docs/enhanced/button-lights.png)

### Buttons and encoders in colours of their own

Under **Buttons** and **Encoders** in "Your lights", pick lights on the drawing of the wheel (click them, or press their
buttons) and give them a colour that stays theirs while you drive: the pit limiter button always red, the TC encoder
always blue, easy to find. Each row either keeps **the group's effect in that colour** (a plasma ripples, a breath fades,
in shades of that one colour; on the encoders' setting levels, dim for a low setting and full for a high one) or gets
**an effect of its own** in it: steady, breathing, heartbeat, strobes, sparkle or twinkling stars. Alerts and the pit
limiter still show over them, and so does an encoder's blink when its setting changes.

![Your lights, Buttons: a plasma, and the pit limiter button in red of its own](../docs/enhanced/own-colours.png)

### Alerts: no colour, a note, long conditions

- An alert's colour can be **No colour**: its lights keep the colour they have (the effect's, or one of their own) and
  just blink or pulse in the alert's rhythm.
- Each custom alert has a **note** for what it's for, under its row and on its name.
- The pencil next to **On while** opens the condition in a bigger box, to paste and read a long formula.

The example these were made for: the voice button keeps its colour and blinks while someone is talking on iRacing's radio,
so you know even with the sound muted or on the wrong device. A custom alert with No colour, the voice button picked, and
this condition:

```
[DataCorePlugin.GameRawData.Telemetry.RadioTransmitCarIdx] >= 0 && [DataCorePlugin.GameRawData.Telemetry.RadioTransmitCarIdx] != [DataCorePlugin.GameRawData.Telemetry.PlayerCarIdx]
```

![Two custom alerts: the headlight flash with its note, and the voice button with no colour](../docs/enhanced/alert-note.png)

![The condition in the bigger box](../docs/enhanced/alert-condition.png)

### Any colour

Every colour field opens the ready colours and a picker for any other: a square of saturation and brightness over a strip
of hues. An alert's also offers No colour.

![The colour picker: no colour, ready colours, and any colour](../docs/enhanced/colour-picker.png)

### Driver number screensaver

Your racing number and your name, each switched on on its own and each in its colour, like the Lovely Dashboard's idle
screen: built in (Idle & sleep tab) instead of a picture to make and upload. It can have a light running along a line
under the number, or that line breathing. With neither the number nor the name, it shows the FX Unleashed Enhanced logo.

![The driver number screensaver: a number and a name, and the logo](../docs/enhanced/driver-number.png)

### Dashes from a zip

The Dashes tab's **Import a file…** (and dropping onto the tab) takes a zip of dashes too, such as the all-dashes pack in
my dashes' releases: each dash in it is checked like a dash file of its own.

### iRacing GT3 lights on the FX Pro

In Unleashed mode, choose the car's own lights in the built-in editor. Saved overrides for a car
or a whole-wheel pit effect can change what you see. Keep your preset or make a copy to try the
optional signals. Side alerts such as ABS and TC take priority over the extra effects.

| Car | Shift lights | Optional signal |
| --- | --- | --- |
| BMW M4 GT3 | Five green, five light blue, red, then two white centre lamps | Right red and magenta pair in PIT |
| Ferrari 296 GT3 | Six adjacent lamps, then solid and flashing red | White sides in time with the white PIT row |
| Lamborghini Huracán GT3 EVO | Ten lamps with two gaps, all cyan at the last step | Uses the profile's alerts |
| Lamborghini Temerario GT3 | Separate blue shift and red limiter flashes per gear | White at rest, blue or red at high rpm, magenta in PIT |
| McLaren 720S GT3 | Blue followed by red and blue with the gaps preserved | Both sides flash white twice per second in PIT |
| Mercedes-AMG GT3 | Ten lamps in two banks, six in PIT | ABS on the top row with optional side alerts |
| Mustang GT3 | Four green pairs and a ten-lamp blue flash | ABS on the top row and lower sides |
| Porsche 911 GT3 R (992) | Shift pattern stays visible with the limiter on | Blue headlight signal on the upper side pair |

Enable the M4, 296 and 720S switches under **Pit limiter**. The Temerario and 911 switches are under
**While driving**. The car's gear, available telemetry and wheel timing affect the result. A very short
flash can pass between updates. The upper gears of some cars still need visual confirmation on the FX Pro.

Car tuning also supports extra stages past the shift point. Pick a steady or blinking colour, alternating
colours or just the centre pair, and choose an offset in rpm or light steps.

### ABS lights by car

On the FX Pro, open the built-in lights editor and expand **ABS active → iRacing ABS lights by car**.
Choose **Car lights** for each car you want to change. **Profile** keeps the usual alert and is the default.

- The **Mercedes-AMG GT3** uses cyan and magenta on the top row. Choose **Car + profile sides** to keep
  the preset's side alert as well.
- The **911 GT3 R (992)** shows magenta and amber on the sides.
- The **Mustang GT3** uses magenta on the top row and amber at the bottom of both sides.
- The **720S GT3** uses the bottom green lamp on each side.
- The **Temerario GT3** uses the top and bottom lamps on both sides in yellow.

The live ABS signal applies to the whole car, so both sides light together. The display can differ from the
cockpit when only one wheel slips. The setting belongs to the preset. Other cars keep the profile alert.

### 911 headlight flash

On the FX Pro, open the built-in lights editor and turn on **911 GT3 R headlight flash (iRacing)** under
**While driving**. Each press in the 992 flashes the upper lamp on each side blue four times. The rev
bar stays available. ABS and traction control take priority. If an alert uses either of those lamps, the
pair skips that part of the flash sequence. The switch is off by default and is saved per preset.

A compatible dashboard hides its duplicate flash while the built-in lights handle the signal. Older
dashboards can still show their own flash.

### A clearer lights editor

- "Your lights" says it is the look **while driving**, with links to every other part of the editor (not driving, engine
  start and stop, pit limiter, while driving, rev bar extras, alerts).
- The encoders' **setting levels** (ABS, TC, brake bias, DIFF, map) are a switch of their own, not one more effect in the
  list.
- An effect that **Hold still** or **Side lights dark** changes on track says so where you pick it.
- The two actions that move a car's shift lights earlier or later from a wheel button can be bound right in the rev lights
  editor.

### Backup and move your settings

**About > Backup**: export your lights, alerts, dashes per car, car tuning, buttons and options to one file, with your
dash and screensaver files in a zip if you like, and import them on this PC or another. What belongs to one PC and one wheel
(firmware and screen state, presets captured from SimPro, where updates come from) is never exported or imported. An
import is applied the next time SimHub starts, after a copy of your current settings is kept.

![About > Backup: export and import settings](../docs/enhanced/backup.png)

## Install

Enhanced 0.8.12 uses **SimHub 9.11 or newer**. For Unleashed mode on the FX Pro, see the
[original setup guide](https://fxunleashed.com/start/) for firmware build 9 or newer.
Export your current settings under **About > Backup** before updating. You can update from the
About tab or [download the plugin](https://github.com/skuldgerry/fx-unleashed-enhanced/releases/tag/v0.8.12) to install it manually.

1. Close SimHub.
2. Copy `User.FXProRpmSync.dll` from a release zip of this repository into your SimHub folder (normally
   `C:\Program Files (x86)\SimHub\`), replacing the one there. It is the same file name as the official plugin: **use one
   or the other**, not both.
3. Start SimHub. The plugin shows as **FX Unleashed Enhanced**; your settings, dashes and bindings are kept.

Updates come from this repository's releases (About tab). Settings from the official plugin are pointed here on the first
start, so an official update doesn't replace this edition by surprise.

**Going back to the official plugin:** install its DLL the same way, and in About > More set "Releases from" back to
`fxunleashed/fx-unleashed`. Your settings load there too; it ignores what it doesn't know (single-button alerts and their
hold time, colours of their own, the driver number and alerts' notes are dropped the next time it saves). Export a backup
first.

## License and credits

- **[FX Unleashed](https://github.com/fxunleashed/fx-unleashed)** by ziadkadry99 and contributors, GPL-3.0 or later.
  **This edition** by [skuldgerry](https://github.com/skuldgerry), under the same licence: see
  [LICENSE](../LICENSE), [NOTICE](../NOTICE) and [CHANGES-ENHANCED.md](../CHANGES-ENHANCED.md).
- Car rev light data, dashes and other credits: as listed in the [NOTICE](../NOTICE).
- No Simagic software is in this repository or its releases. The custom firmware for Unleashed mode is FX Unleashed's,
  from [fx-unleashed-firmware](https://github.com/fxunleashed/fx-unleashed-firmware).
