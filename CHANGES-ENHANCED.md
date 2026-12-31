# FX Unleashed Enhanced: what is changed

A modified version of [FX Unleashed](https://github.com/fxunleashed/fx-unleashed) by ziadkadry99, kept in step with its
releases. Changed by [skuldgerry](https://github.com/skuldgerry) from 2026-10-12 on, under the same licence
(GPL-3.0 or later, see [LICENSE](LICENSE) and [NOTICE](NOTICE)). The DLL (`User.FXProRpmSync.dll`) and the plugin class keep
their names, so SimHub keeps its activation and control bindings; only the name it shows changes.

Based on FX Unleashed 0.8.1. The last digit of the version identifies the Enhanced revision.

## 0.8.12

This release also includes the changes listed under 0.8.10 and 0.8.11 below. Both were local builds.

- On the FX Pro, enable **720S GT3 pit lights (iRacing)** under **Pit limiter** for a profile to flash both sides white twice a second while the McLaren's ten green lights stay on. Speed warnings, ABS, TC and flags retain priority.

- On the FX Pro, **296 GT3 pit lights (iRacing)** under **Pit limiter** flashes all six side LEDs with the Ferrari's white limiter bar. Enable it per profile. ABS, TC and other alerts take priority.

- The optional **Temerario GT3 side lights (iRacing)** setting on the FX Pro follows the blue shift flash, red cut and magenta pit pattern. White pulses indicate a stopped car. Existing alerts take priority. The separate ABS option mirrors yellow on both sides when the global signal is active.

- New Temerario dashboard bindings read short high-beam and wiper inputs on telemetry updates. Gain/loss can use a valid session-optimal sector before the first timed lap. The predicted time uses the matching best-lap reference.

- A popup watch can specify its own value font. A decimal brake-bias reading can now share the popup with the original TC and ABS digits.

- The optional **M4 GT3 pit lights (iRacing)** switch under **Pit limiter** adds the right red and magenta pair to the FX Pro. It follows the stock M4 blink and shows four yellow lamps between two red ones just over pit speed. Side alerts keep priority.

- An iRacing Mustang GT3 dashboard can use the local fuel history for the selected layout to estimate remaining laps before the first timed lap. Only dashboards requesting the new fuel property use this feature.

- The FX Pro can show iRacing 911 GT3 R (992) headlight flashes on the upper side pair. Turn on the option under **While driving** in a built-in light preset. Compatible dashboards can use `headlightFlashOnScreen` to avoid displaying the same signal twice.

- USB dashboards track changes to watched settings behind a full-screen startup or standby mask. An opaque mask above the popup now hides it, and the adjustment stays dismissed when the mask goes away.

- The FX Pro can show a different ABS pattern for each of five iRacing cars. In **ABS active**, select the AMG GT3, 911 GT3 R (992), Mustang GT3, 720S GT3 or Temerario GT3. The AMG can also keep the profile's side alert. Both sides use the global ABS signal. Existing presets keep their current behaviour.

- In USB mode the iRacing Huracán GT3 EVO keeps ten shift lamps with both gaps and six central pit lights. At the final step all ten stay cyan. With car data selected, generic rev alerts and the brake bias pointer leave active shift lamps visible. Side and button alerts remain available.

- USB dashboards can bind a time field to `predictedLapOrBest` to show the session best while the live prediction is unavailable. The field stays empty in pit lane. Existing `predictedLap` fields keep their usual behaviour.

- With iRacing car lights selected, a brake bias adjustment gives way to the first active shift lamp, including the 992’s projected row. The Mustang ignores momentary neutral between forward gears for up to 150 ms while moving, with immediate neutral indication at rest and in the pit lane.

- In USB mode the iRacing Temerario uses eight distinct shift lamps. Two separated positions on the top row represent the outer banks during the blue and red flashes and in the pits. Both flash thresholds follow the current gear. The side LEDs remain available for independent alerts.

- In USB mode the iRacing Porsche 911 GT3 R (992) and Mercedes-AMG GT3 EVO keep their per-gear shift flash through both halves of the cycle. The generic rev limiter alert still works on other targets. The AMG keeps ten shift lamps with both gaps, and six alternating lamps in the pits. With game lights selected the 992 continues to show RPM on the FX Pro under the pit limiter. Saved per-car and whole-wheel limiter effects take priority.

- The iRacing Mustang GT3 uses four pairs of green shift lights and a ten-lamp blue flash in USB mode. Its per-gear flash takes priority over the generic rev limiter alert on the rev bar. Neutral keeps the two inner blue lamps between the white pit pulses. Side and button alerts remain available.

- In iRacing, the McLaren 720S GT3 keeps ten shift lamps and both gaps through the solid blue and red/blue stages in USB mode. Each gear uses the two separate thresholds from a complete game record. The centre pair stays red in the final pattern. Side alerts and the pit limiter keep their own mappings.

- The BMW M4 GT3 in iRacing uses ten shift lights in USB mode, with the two gaps on the car's display. The five green and five light blue lights turn solid red, then only the two centre lights turn white. Each gear has its own four thresholds, including the first two gears. A complete game record takes priority over the built-in thresholds. The pit limiter and side alerts remain independent.

- In USB mode the iRacing Ferrari 296 GT3 uses the six central shift lights from its car data. Green, yellow and red pairs give way to a solid red row and then a red flash at the thresholds for each gear. The limiter flashes the full top row white. The side lights keep their configured signals.
- On that profile the first shift light takes priority over the brake bias pointer, even when it comes on before the generic shift warning.
- A shared notification strip can use `lastAdjustmentBias`, `lastAdjustmentTc` and `lastAdjustmentAbs`. Only the most recent control stays highlighted, for 1.5 s. Existing brake bias arrows keep their own timing.
- Dashes can use `pitSpeedDelta` for the unrounded difference between speed and the pit limit in km/h. Negative values mean the car is below the limit. The value is empty when the limit is unknown.

- In USB mode the iRacing Temerario GT3 now plays both the gear-specific shift flash and the later rev limiter flash. Both use the game's cycle times. Offsets and per-gear calibration move both thresholds together.
- With car data in use the measured limiter cycle takes precedence over the generic rev limiter warning on the rev bar. Other alert targets, manual alert previews and the side LEDs keep their settings.
- With the matching game pit lights selected, the pit limiter switch selects the magenta pattern on the same lamps as the shift lights. The generic pit lane speed pointer yields to the car's own display.
- The iRacing demo treats headlight flash and both wiper commands as switches. Their lamps stay off until the corresponding preview is selected.

## 0.8.11

- Dashes that drop to 30 Hz under load can retry the requested rate once they run steadily again. Repeated slowdowns increase the wait between attempts.
- New [timed screensavers](docs/timed-savers.md) can use a 30 or 60 Hz clock. The driver number's animated line now draws only the edges that move during a sweep.
- GIF imports preserve short frame delays. Best fit tries the original speed at the same size when the screen can keep up and the animation fits in memory.
- The local designer reports scheduling delays for timed animations, including dependent patches that must be drawn in order even when late.
- The iRacing demo distinguishes the power steering selector from engine power and waits for lap fuel data before showing consumption.
- A dash can show the latest brake bias adjustment with `brakeBiasChanged`, `brakeBiasForward` and `brakeBiasRearward`. Changing direction cancels the previous arrow immediately.
- A logo over a solid panel can use its cached picture even when the panel covers a live bar.
- Blinking captions now clear back to the warning panel when it covers an opaque number.
- Animation timing starts after the last file transfer. The designer reports live data separately from its simulated lap.
- Dashes with full-screen page changes can request `WideTiles` to restore the background from two or four pictures when they fit. Existing dashes keep their original grid.
- Demo fuel pressure has its own signal, independent of the amount of fuel in the tank.
- The new `pitSpeedLimit`, `pitSpeedExcess` and `pitSpeeding` readings use the current speed sample. The warning compares unrounded speeds, including limits converted from mph. An unknown limit leaves all three fields empty.
- The screen cache keeps at most 120 files and defaults to 320 KiB including overhead. Oversized caches left by older versions are rebuilt on connection. A dash with `NativeBackground` restores its base layer using screen fills, independently of cached pictures.

## 0.8.10

- Merged [FX Unleashed 0.8.1](https://github.com/fxunleashed/fx-unleashed/commit/0c1afc837ae774a80c0ba4ad464e1198a13b52c4), including the USB button fixes, dash rates up to 60 Hz, arc gauges, support for the faster link, the FX 24 dash and script folder lookup.
- Added optional `UpdateHz` for values and bars. The renderer groups slower readouts and keeps gear and warning transitions responsive. Existing dashes need no conversion.
- The designer's frame counters distinguish update ticks from ticks with drawing commands. The wheel status reports the active dash, game input, RAM loading and automatic rate reduction.
- Settings backups carry frame rate preferences. Link speed, fast link and screen gate settings stay with the local wheel.
- The release script defaults to the Enhanced repository, SimHub 9.11 and wheel patch build 9.

## 0.7.62

- **Update notes in colour**: when an update is offered, the About tab shows only the release's changes, each kind in a
  band of its colour (new green, fixed amber, changed blue). The release notes on GitHub list only the changes too.
- A custom alert's delete button sits on its second row (with its name and condition): on the alert's own row it went
  past the width and dropped under the arrows.
- The own colours' effect box is wide enough for "The group's effect, in this colour".
- Settings from the first test builds, which looked for releases in a repository that doesn't exist, are pointed at this
  edition's releases.

## 0.7.61

- **Buttons and encoders in colours of their own** while driving: picked on the drawing of the wheel under Buttons or
  Encoders; the group's effect in that colour (on the encoders' setting levels, dim low and full high) or an effect of
  their own in it. Over the group's effect, under the pit limiter, the rev bar's extras and the alerts; an encoder's blink
  after a change shows whatever they do.
- **Alerts with no colour**: their lights keep the colour they have and just blink or pulse in the alert's rhythm.
- **Custom alerts**: a note on what each is for; the condition in a bigger box (the pencil), to paste a long formula.
- **Any colour**: colour fields open the ready colours and a picker (saturation and brightness, hue).
- **Driver number screensaver**: a number and a name, each switched on and in its colour, a line under it that a light
  runs along or that breathes; the FX Unleashed Enhanced logo with neither. Painted savers' art is cached by what it
  shows, not only by its kind.
- **Dashes from a zip**: Import a file and dropping onto the Dashes tab take a zip of dashes, each checked like a file.
- A text box's text can start at the top (the theme pinned it to the middle).

## Lights

- **Play on the wheel, from where you edit.** Every part of the "Your lights" editor (driving, not driving, engine start and
  stop, pit limiter, while driving) has a play button that keeps the wheel in that state, following every change, until you
  press stop, leave the tab or start a game. "Show on the wheel", top right of the preview, does the same for the state picked
  under "Preview as". Each rev bar extra, the encoders' levels and the alerts play their scenario. An info mark next to each
  says what to look for.
- **Try one alert.** Each alert has a play button: the wheel shows it as if it were on, over the driving lights, and follows
  its colour, lights and rhythm as you change them.
- **An alert on a single button.** An alert can light one button's own light (or several), picked on a drawing of the wheel (click the lights, or press the buttons), next to or instead
  of the groups.
- **An alert that stays on.** A custom alert can stay on for a number of seconds after its condition was last true: for
  values that are only true for an instant, like iRacing's headlight flash (`dcHeadlightFlash`, about 70 ms a press).
- **A usual button map for the FX Pro**, so single-button alerts and "light a button while it's pressed" work without mapping
  first. The Button lights card now says what the map is for, apart from the pressed-button colour.
- **Clearer editor.** "Your lights" says it is the look while driving, with links to the other parts; the encoders' setting
  levels are a switch of their own instead of one more effect; an effect that "Hold still" or "Side lights dark" changes on
  track says so where it is picked; the two actions that move a car's lights from the wheel can be bound in the rev lights
  editor.

## Rev lights in 0.7.6

The profiles below describe the first Enhanced release. See [0.8.12](#0812) for the current gear thresholds and pit patterns.

- **Measured cars use measured data.** For the cars measured in the sim, this edition's own data comes before the game
  data FX Unleashed 0.7.6 reads from iRacing's files (which keeps only each light's first colour; on the BMW M4 GT3 the
  red and the white dots never showed):
  - **BMW M4 GT3**: its own profile, per gear (5 green together, 5 light blue, all red, steady), then two white dots in
    the middle 350 rpm past the red;
  - **McLaren 720S GT3**: Lovely Car Data's lights (checked against the sim), then red and blue on every other light one
    step of the car's light spacing past the all-blue.
  The game's own pit limiter lights are kept.
- **Stages past the shift point** for any car, in Car tuning: the whole bar in one colour, two colours on every other
  light, or only the middle lights, steady or blinking, each starting so many rpm (or light steps) past the shift point.

## Settings

- **Backup** (About tab): export the settings to a file, with the dash and screensaver files in a zip if wanted, and import
  them on this PC or another. What belongs to one PC and one wheel (firmware and screen state, SimPro's captured presets,
  where updates come from) is never exported or imported. An import is checked whole and applied at the next start, after a
  copy of the current settings.

## Updates

- The in-plugin updater looks for this edition's releases (`skuldgerry/fx-unleashed-enhanced`), not the official ones, which would
  replace it. Settings from the official plugin are pointed here on the first start.
