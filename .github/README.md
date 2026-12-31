<p align="center">
  <a href="https://github.com/skuldgerry/fx-unleashed-enhanced/releases/tag/v0.8.12"><img src="../assets/brand/lockup-enhanced.png" alt="FX Unleashed Enhanced" width="460"></a>
</p>

<p align="center">
  <strong>SimHub plugin for the Simagic FX Pro, GT Neo and FX</strong><br>
  Custom lights, dashboard tools and settings backups, built on FX Unleashed.
</p>

<p align="center">
  <a href="https://github.com/skuldgerry/fx-unleashed-enhanced/releases/download/v0.8.12/FXUnleashed-v0.8.12.zip"><strong>Download Enhanced 0.8.12</strong></a>
  &nbsp; · &nbsp;
  <a href="https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.1.0/all-dashes-1.1.0.zip"><strong>Download FX Pro dashes 1.1.0</strong></a>
</p>

<p align="center">
  <a href="#install">Install</a> &nbsp; · &nbsp;
  <a href="https://github.com/skuldgerry/fx-unleashed-dashes#dashboards">iRacing dashboard gallery</a> &nbsp; · &nbsp;
  <a href="#iracing-gt3-rev-lights">iRacing rev lights</a> &nbsp; · &nbsp;
  <a href="../CHANGES-ENHANCED.md">Changelog</a>
</p>

> [!IMPORTANT]
> **Use the original FX Unleashed.** It is ziadkadry99's work, and the project to use and support:
> [fxunleashed/fx-unleashed](https://github.com/fxunleashed/fx-unleashed) and [fxunleashed.com](https://fxunleashed.com).
> This edition is just my own changes for my own use case; I decided to make it public in case someone finds them
> helpful. See the [iRacing dashboard catalogue](https://github.com/skuldgerry/fx-unleashed-dashes#catalogue) for individual downloads.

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

## FX Pro dashboards

The [companion pack](https://github.com/skuldgerry/fx-unleashed-dashes) adds five iRacing GT3
dashboards and a general GT layout. [Install Enhanced](#install), then select the
[dash ZIP](https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.1.0/all-dashes-1.1.0.zip)
under **Dashes → Import a file…** and assign each screen to its car. Importing the pack leaves your light preset alone.

The screens request 60 updates per second. [Per-field sampling](../docs/dash-format.md#sampling-in-enhanced)
lets tyre temperatures update less often while gears and warnings stay responsive. Actual redraws
depend on telemetry and wheel load. See [car features and official plugin compatibility](https://github.com/skuldgerry/fx-unleashed-dashes#compatibility)
before choosing a version. The four-page Huracán needs picture memory.

## iRacing GT3 rev lights

**FX Pro · Unleashed mode · Enhanced 0.8.12.** The plugin drives the 15 lamps along the top of
the wheel. Eight iRacing GT3 cars have dedicated patterns. They follow the car's own RPM data
and the selected gear. You can use them with any dashboard.

1. In the built-in lights editor, turn on **Use the car's real rev lights when known**.
2. Under **Pit limiter**, enable **Use each car's own limiter lights from the game's data**.
   A saved car override or a whole-wheel pit effect can change the result.
3. For the optional effects below, use **Pit limiter** for the M4, 296 and 720S and **While driving**
   for the Temerario and 911. [ABS by car](#abs-lights-by-car) has its own controls.
   Side alerts such as ABS and TC take priority.

![Two recorded stages per car on the 15-lamp FX Pro row. Dark circles mark unused positions. The table gives gear coverage.](../docs/enhanced/iracing-gt3-shift-lights.png)

Each row shows two snapshots of the **iRacing** shift sequence. Colours are illustrative.
**6/6 means 100% gear coverage** for the pictured shift pattern in the recorded LED commands.
We counted a gear only after it had been engaged for at least 100 ms. This avoids counting
a lingering flash immediately after an upshift. It measures coverage of the six forward gears. It cannot
certify every RPM threshold or guarantee that a brief pulse was visible on the physical wheel.

| iRacing car | Gears logged | Shift sequence | PIT and optional effects |
| --- | :---: | --- | --- |
| BMW M4 GT3 | **6/6** | Five green and five light blue, then red, then two white centre lamps | Optional red and magenta pair on the right in PIT |
| Lamborghini Huracán GT3 EVO | **6/6** | Ten lamps with two gaps. All ten hold cyan at the final step | Six central PIT lamps. Uses the preset's side alerts |
| Mercedes-AMG GT3 | **6/6** | Ten lamps fill inwards, then flash red | Six alternating PIT lamps. Optional ABS on the bar with preset sides |
| Porsche 911 GT3 R (992) | **6/6** | The car's 16 positions map to 15. The bar flashes blue | RPM stays visible in PIT. Optional high-beam flash on the upper side pair |
| Ferrari 296 GT3 | **5/6** | Six adjacent lamps at positions 5–10. Green, yellow and red pairs turn solid red, then flash | Full white PIT row with optional white sides in sync |
| Ford Mustang GT3 | **5/6** | Four green pairs lead to a ten-lamp blue flash | White PIT pulses with two blue lamps in neutral. Optional ABS on the bar and lower sides |
| Lamborghini Temerario GT3 | **5/6** | Eight shift lamps with distinct blue shift and red limiter flashes | Optional white at rest, blue or red at high RPM and magenta in PIT |
| McLaren 720S GT3 EVO | **5/6** | Ten lamps keep their gaps through blue and red/blue. The centre pair stays red in the last stage | Ten green PIT lamps with optional white side flashes twice per second |

All eight profiles cover six gears. On the 296, Mustang and 720S the recorded laps ended
below the last sixth-gear threshold. The Temerario crossed its blue threshold for one sample
in sixth, too briefly to confirm a matching command. Other cars can still use the regular
FX Unleashed light data and presets.

**Car tuning** can add a steady or blinking colour, alternating colours or a centre pair
past the shift point. Set the offset in RPM or light steps.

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
