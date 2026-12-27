# Timed screensavers in Enhanced 0.8.11

An animated picture can specify `ClockHz` alongside `Frames`. Leave it out to retain legacy playback with a
30 ms minimum dwell. A still fallback works without the screen's RAM drive. Only timed animations and animated
driver lines request a faster wake-up timer while playing.

| ClockHz | Use | Duration |
| --- | --- | --- |
| 30 | Authored 30 Hz animation | Nearest whole tick, at least one |
| 60 | Authored 60 Hz animation | Nearest whole tick, at least one |
| 100 | Imported GIF centiseconds | Nearest centisecond, at least two, at most 50 steps per second |

For 60 Hz, set `Ms` to 17 for one tick, 33 for two or 100 for six. Rounding happens in ticks. A sequence of 384
single ticks runs for 6.4 seconds. The initial background gets time to draw before the first short change.
Prefer small native fills and reserve JPEG patches for areas that need them. Each patch depends on the previous
state. Supply a `Wrap` that restores the first state exactly and obey the same RAM and file limits as a GIF.
The player sends at most one timed change per turn and skips ahead only when the target is self-contained.

Best fit first chooses a size using the original baseline of up to ten steps per second. It also tries the
source timing at that size and quality. The faster result must keep all source frames, improve the number of
distinct changes and use at most 95% of the estimated drawing time. A slow source needs new artwork to gain
intermediate frames.

## Checking playback

Read `GET /api/wheel/gif` without query parameters twice while the same animation is active. The counters cover
the plugin session, excluding previews. Divide the increase in `timedSteps` by elapsed seconds for the rate of
timed drawing steps. Holds intentionally lower that average. Compare with the animation's own steps per loop
and duration.

- `stepsDrawn` and `stepsSkipped` also include legacy GIFs.
- `timedBehind` counts timed sends when at least two changes were already due. Dependent changes can be late
  without being skipped.
- `totalDelayUs` counts microseconds past the scheduled send times. Divide its increase by the increase in
  `timedSteps` to get mean delay when that count is positive.
- `peakDelayUs` is the maximum delay in the plugin session. It is cumulative, so do not subtract two peaks.

These are sender measurements. Physical LCD presentation timing requires a separate measurement.
