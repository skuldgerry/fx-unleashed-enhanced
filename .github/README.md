<p align="center">
  <a href="https://github.com/skuldgerry/fx-unleashed-enhanced/releases/tag/v0.8.12"><img src="../assets/brand/lockup-enhanced.png" alt="FX Unleashed Enhanced" width="460"></a>
</p>

<p align="center">
  <strong>SimHub plugin for the Simagic FX Pro, GT Neo and FX</strong><br>
  Custom lights, dashboard tools and settings backups, built on FX Unleashed.
</p>

> [!IMPORTANT]
> **Please use the official [FX Unleashed](https://fxunleashed.com/).** Follow the
> [official setup guide](https://fxunleashed.com/start/) and support
> [ziadkadry99 and the other contributors on GitHub](https://github.com/fxunleashed/fx-unleashed).
>
> Enhanced is my personal project. I built it for my own sim racing setup and decided to make it public
> in case anyone else finds the changes useful. — [Skuldgerry](https://github.com/skuldgerry)

**Enhanced 0.8.12** is an independent fork of [FX Unleashed 0.8.1](https://github.com/fxunleashed/fx-unleashed/releases/tag/v0.8.1).
It supports all 12 dashboards and adds [iRacing GT3 light profiles](#iracing-gt3-rev-lights),
live previews on the wheel and settings backups.

<p align="center">
  <a href="https://github.com/skuldgerry/fx-unleashed-enhanced/releases/download/v0.8.12/FXUnleashed-v0.8.12.zip"><strong>Download Enhanced 0.8.12</strong></a>
  &nbsp; · &nbsp;
  <a href="https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.2.0/all-dashes-1.2.0.zip"><strong>Download 12 FX Pro dashboards · 1.2.0</strong></a>
</p>

<p align="center">
  <a href="#install">Install</a> &nbsp; · &nbsp;
  <a href="https://github.com/skuldgerry/fx-unleashed-dashes#dashboards">iRacing dashboard gallery</a> &nbsp; · &nbsp;
  <a href="#iracing-gt3-rev-lights">iRacing rev lights</a> &nbsp; · &nbsp;
  <a href="../CHANGES-ENHANCED.md">Changelog</a>
</p>

## FX Pro dashboards

The [1.2.0 pack](https://github.com/skuldgerry/fx-unleashed-dashes/releases/tag/dashes-v1.2.0) covers **11 iRacing GT3 cars and one general GT layout**.
Open a car guide to compare race, qualifying and pit displays, check telemetry limits
and download a single dashboard.

| [Lamborghini Temerario GT3](https://github.com/skuldgerry/fx-unleashed-dashes/blob/main/docs/temerario-gt3.md) | [Porsche 911 GT3 R (992)](https://github.com/skuldgerry/fx-unleashed-dashes/blob/main/docs/911-gt3-r.md) |
| :---: | :---: |
| [![Temerario RACE1 with tyre data and lap timing](https://raw.githubusercontent.com/skuldgerry/fx-unleashed-dashes/dashes-v1.2.0/docs/images/lamborghini-temerario-gt3-iracing.png)](https://github.com/skuldgerry/fx-unleashed-dashes/blob/main/docs/temerario-gt3.md) | [![Porsche RACE 2 with gear and brake bias](https://raw.githubusercontent.com/skuldgerry/fx-unleashed-dashes/dashes-v1.2.0/docs/images/porsche-911-gt3-r-iracing.png)](https://github.com/skuldgerry/fx-unleashed-dashes/blob/main/docs/911-gt3-r.md) |

Set the FX Pro to [Unleashed mode](../docs/setup.md). In SimHub, open **Dashes → Import a file…**
and choose the pack for your plugin.

| Plugin | Dashboard pack | What to import |
| --- | --- | --- |
| [Official FX Unleashed 0.8.1](https://fxunleashed.com/start/) | [7 dashboards · 30 Hz](https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.2.0/fx-unleashed-0.8.1-dashes-30hz-1.2.0.zip) | Extract the ZIP and select the JSON files. |
| [Enhanced 0.8.12](#install) | [12 dashboards · up to 60 Hz](https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.2.0/all-dashes-1.2.0.zip) | Select the ZIP directly. |

Assign each screen to its car. Enable picture memory for the four-page Huracán on either plugin.
Importing dashboards preserves your light preset.

Enhanced’s [per-field sampling](../docs/dash-format.md#sampling-in-enhanced)
lets gear and warning updates take priority over slower readings such as tyre temperature.
Actual refresh depends on telemetry and the connection to the wheel.

[All 12 guides and downloads](https://github.com/skuldgerry/fx-unleashed-dashes#catalogue) · [Compatibility with official FX Unleashed](https://github.com/skuldgerry/fx-unleashed-dashes#compatibility)

## iRacing GT3 rev lights

**FX Pro · Unleashed mode · Enhanced 0.8.12.** The plugin drives the 15 lamps along the top of
the wheel. Eight iRacing GT3 cars have dedicated patterns. They follow the car’s own RPM data
and the selected gear. You can use them with any dashboard.

1. In the built-in lights editor, turn on **Use the car's real rev lights when known**.
2. Under **Pit limiter**, enable **Use each car's own limiter lights from the game's data**.
   A saved car override or a whole-wheel pit effect can change the result.
3. For the optional effects below, use **Pit limiter** for the M4, 296 and 720S and **While driving**
   for the Temerario and 911. [ABS by car](#abs-lights-by-car) has its own controls.
   Side alerts such as ABS and TC take priority.

![Two recorded stages per car on the 15-lamp FX Pro row. Dark circles mark unused positions. The table gives gear coverage.](../docs/enhanced/iracing-gt3-shift-lights.png)

**6/6 means 100% gear coverage** for the pictured shift pattern in recorded iRacing LED
commands. A gear counts after 100 ms in gear to exclude a flash from the previous shift.
The colours are illustrative. This measure covers gear selection only. Individual RPM
thresholds and short flashes on the physical wheel still depend on timing.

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

### Live previews on the wheel

Press **Play** in the lights editor to hold a preview while you change colours, effects and
brightness. **Show on the wheel** uses the state selected under **Preview as**. Rev bar extras,
encoder levels and individual alerts each have their own preview. Press **Stop**, switch tabs
or start a game to return to live control.

![Play and information controls in the lights editor](../docs/enhanced/play-buttons.png)

### Try any alert

Play an alert over the driving lights to check button selection, colour, rhythm and duration.
You can test a blue flag or an ABS warning while parked.

![Alert previews and the button picker](../docs/enhanced/alerts.png)

### Alerts on single buttons

Select the buttons icon on an alert. Pick lamps on the wheel diagram or press the corresponding
buttons on your wheel. You can combine individual buttons with light groups. The FX Pro includes
a default button map. Adjust it under **Button lights** if a press selects the wrong lamp.

For a headlight reminder, set a custom alert on `DataCorePlugin.GameRawData.Telemetry.dcHeadlightFlash`
and select the flash button. The iRacing signal can last only about 70 ms. Set **Stays on** to
**2.5 s** to keep the indicator active for the whole sequence.

![Headlight button lit during an iRacing flash](../docs/enhanced/flash.gif)

![FX Pro button mapping](../docs/enhanced/button-lights.png)

### Button and encoder colours

Under **Your lights**, open **Buttons** or **Encoders**, select lamps and assign a colour.
Keep the group animation or choose a separate effect such as breathing, heartbeat, strobes,
sparkle or twinkling stars. Encoder brightness can reflect the current setting. Alerts, pit
effects and setting changes take priority.

![Red pit limiter button with the group animation](../docs/enhanced/own-colours.png)

### Custom conditions

Choose **No colour** to pulse or blink a lamp in its existing colour. Use the note field to
describe a custom alert. Open the pencil next to **On while** to edit longer expressions.

To blink the voice button when **another driver** transmits in iRacing, select that button,
choose **No colour** and enter this condition.

```
[DataCorePlugin.GameRawData.Telemetry.RadioTransmitCarIdx] >= 0 && [DataCorePlugin.GameRawData.Telemetry.RadioTransmitCarIdx] != [DataCorePlugin.GameRawData.Telemetry.PlayerCarIdx]
```

![Custom headlight and radio alerts](../docs/enhanced/alert-note.png)

![Expanded condition editor](../docs/enhanced/alert-condition.png)

### Colour picker

Choose a preset or set hue, saturation and brightness directly.

![Colour presets and picker](../docs/enhanced/colour-picker.png)

### Driver number screensaver

Under **Idle & sleep**, show your name, number or both. Set each colour separately and choose
a travelling light or breathing line. Switch both fields off to display the Enhanced logo.

![Number, name and logo screensavers](../docs/enhanced/driver-number.png)

### Dashes from a ZIP

Drop a [dashboard archive](https://github.com/skuldgerry/fx-unleashed-dashes/releases/download/dashes-v1.2.0/all-dashes-1.2.0.zip) onto **Dashes** or use **Import a file…**.
Enhanced validates each dashboard separately and skips identical copies.

### Lights editor shortcuts

**Your lights** links to startup, shutdown, PIT, driving, rev bar extras and alerts.
Encoder setting levels have a separate switch. The effect picker marks effects affected by
**Hold still** and **Side lights dark**. Bind earlier and later shift points directly in
the rev lights editor.

### Backup and move your settings

Use **About → Backup** to export lighting, alerts, car assignments, tuning, buttons and
options. Include dashboards and screensavers in the ZIP to move them to another PC.
SimHub applies imports on the next launch after saving the current setup. Firmware,
screen state, presets captured from SimPro and the update source stay with the original PC.

![Export and restore in the Backup panel](../docs/enhanced/backup.png)

## Install

Use **SimHub 9.11 or newer**. For FX Pro Unleashed mode, follow the
[original setup guide](https://fxunleashed.com/start/) for firmware build 9 or newer.
If you already use Enhanced, back up your setup under **About → Backup** before updating.
The **About** tab can update the plugin directly.

### Manual installation

1. [Download Enhanced 0.8.12](https://github.com/skuldgerry/fx-unleashed-enhanced/releases/download/v0.8.12/FXUnleashed-v0.8.12.zip) and close SimHub.
2. Extract `User.FXProRpmSync.dll` to your SimHub folder, normally
   `C:\Program Files (x86)\SimHub\`. Both plugins use the same DLL name. Use one version at a time.
3. Start SimHub. Open **FX Unleashed Enhanced** and check your car assignments and light preset.
4. For the FX Pro, [import the iRacing dashboards](#fx-pro-dashboards) and
   [choose your shift light settings](#iracing-gt3-rev-lights).

### Return to official FX Unleashed

The first Enhanced launch switches the update source to this repository. Before switching back,
export an Enhanced backup. Install the [official DLL](https://github.com/fxunleashed/fx-unleashed/releases/latest) and set **About → More → Releases from**
to `fxunleashed/fx-unleashed`. The official plugin can discard Enhanced-only settings on save,
including button alerts, hold times, custom colours, driver number and notes.

## License and credits

The original [FX Unleashed](https://github.com/fxunleashed/fx-unleashed) by **ziadkadry99 and contributors** provides the
plugin, Unleashed mode, the dashboard format and designer, the library and the lighting engine.
See the [original README](../README.md) for shared features and
[FX Unleashed firmware](https://github.com/fxunleashed/fx-unleashed-firmware) for the custom firmware.

Enhanced by [Skuldgerry](https://github.com/skuldgerry) uses the same GPL-3.0-or-later licence.
See the [licence](../LICENSE), [credits and third-party data](../NOTICE) and
[changes](../CHANGES-ENHANCED.md).

This independent fork receives no support from the original project or Simagic. Simagic,
FX Pro and SimPro Manager are trademarks of their respective owners. Releases contain
no Simagic software and come without warranty.
