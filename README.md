# tomo-native

**English** · [日本語](README.ja.md)

A native **.NET MAUI** port of the [tomo](../tomo) Pomodoro timer web app (React/TS).
Same friendly tomato mascot, drift-free timer, work/break theming, alarm sounds,
custom sound upload, local notifications, daily stats, and four languages — running
natively on **Android, iOS, and Mac Catalyst**.

It also brings over the web app's tactile touches: a **drag-to-adjust ring** (spin the
ring like a dial while paused), a compact **landscape layout**, and **tap-anywhere** alarm
dismissal.

## Status

- ✅ Android — built and runtime-verified (timer, completion/cycle, alarm sound,
  notification, settings persistence, light/dark theme, live language switch,
  drag-to-adjust ring, landscape reflow, tap-to-dismiss alarm).
- ✅ Mac Catalyst — builds and launches.
- ✅ iOS — builds and runs on the simulator (portrait verified; landscape/touch on the
  simulator need macOS Accessibility permissions to drive automatically).

## Features

- **Drift-free timer** with Work / Short Break / Long Break, auto-start options, and a
  daily pomodoro count with long-break cycle dots.
- **Drag-to-adjust ring** — while paused, drag around the ring like a dial to set the time.
  One full turn = 60 minutes, snapped to whole minutes, clamped to 1–180.
- **Landscape layout** — in short landscape the card reflows to two columns (ring on the
  left; tabs, banner, and controls on the right) and fits without scrolling.
- **Alarm** — when an interval ends the banner blinks; **tap anywhere on the card** to stop
  it ("Tap anywhere to stop blinking"), mirroring the web app.
- **Sounds** — four bundled alarm sounds, optional ticking while working, volume, and
  custom sound upload.
- **Theming** — light/dark with a work=tomato / break=leaf accent tint.
- **i18n** — English / 日本語 / 中文 / Español, switchable live without restart.

## Architecture

MVVM with a framework-agnostic core, so the timer logic is unit-tested without any UI.

```
Tomo.Core/            net10.0 class library (no MAUI dependency)
  Models/             Mode, Settings, Stats, SoundOption, IntervalEnd
  Services/           IClock, ITimerTicker, IPreferencesStore,
                      ITimerEngine + TimerEngine  ← drift-free state machine
Tomo.Core.Tests/      xUnit tests for the timer engine
Tomo (app)/
  Services/           PreferencesStore, ThemeService, AudioService,
                      NotificationService, AlarmCoordinator, CustomSoundStore,
                      DispatcherTimerTicker, Localization/*
  ViewModels/         MainViewModel, SettingsViewModel
  Views/              MainPage, SettingsPage, Controls/RingDrawable
  Resources/          Fonts (Fredoka, Quicksand), Raw (alarm WAVs), Styles
```

Key design points:
- **Drift-free timer** (`TimerEngine`): remaining time is always derived from an
  absolute end timestamp, never accumulated — a faithful port of `useTimer.ts`.
- **Theming**: `ThemeService` swaps resource-dictionary colors at runtime (light/dark
  palette + work/break mode-tint accent), the native analogue of the web app's CSS
  variable swapping. Everything consumes them via `DynamicResource`.
- **Ring**: drawn with the built-in `Microsoft.Maui.Graphics` `GraphicsView` (no
  SkiaSharp), and doubles as an interactive **dial** — `MainPage.xaml.cs` maps drag angle
  to minutes via the engine's `AdjustRemaining`.
- **Orientation**: `MainPage.xaml.cs` `ApplyOrientation` reflows the card between portrait
  and a compact two-column landscape layout, driven by `DeviceDisplay.MainDisplayInfo`.
- **Audio**: `Plugin.Maui.Audio` plays the four bundled royalty-free WAVs (generated
  by the source repo's `gen-sounds.mjs`), previews, ticking, and custom uploads.
- **Background alert**: `Plugin.LocalNotification` schedules a notification at the
  interval's end time, reliable when backgrounded / screen-off.
- **i18n**: an in-code string table (`Strings.cs`) + `LocalizationManager` indexer
  with a `{Translate}` markup extension; language switches live without a restart.

## Build & run

Requires the .NET 10 SDK + MAUI workload. Set the env first:

```bash
export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home"
export ANDROID_HOME="$HOME/Library/Android/sdk"

dotnet test Tomo.Core.Tests/Tomo.Core.Tests.csproj          # run unit tests

# Mac Catalyst (fastest inner loop):
dotnet build Tomo.csproj -t:Run -f net10.0-maccatalyst

# Android (boot the emulator first — use the host GPU for a smooth window):
"$ANDROID_HOME/emulator/emulator" -avd maui-api36 -gpu host &
dotnet build Tomo.csproj -t:Run -f net10.0-android

# iOS (boot a simulator, then build — see the launch note below):
dotnet build Tomo.csproj -f net10.0-ios
```

### Troubleshooting

- **Stale Android deploy**: if a launch crashes with *"No assemblies found … Fast
  Deployment"*, or the app doesn't reflect your changes, run `adb uninstall dev.tomo.app`
  and rebuild. Always deploy via `dotnet build -t:Run`, not by installing the APK directly.
- **Laggy/glitchy emulator window**: launch the emulator with `-gpu host` (hardware/Metal).
  The software renderer (`swiftshader`) looks broken on macOS — it's the emulator, not the app.
- **iOS launch hangs** under `-t:Run` (mlaunch): build without `-t:Run`, then install/launch
  directly — `xcrun simctl install booted <…/bin/Debug/net10.0-ios/iossimulator-*/Tomo.app>`
  then `xcrun simctl launch booted dev.tomo.app`.
- **Android startup crash on a clean build** (`requires … Theme.MaterialComponents`): the fix
  lives in `Platforms/Android/Resources/values/styles.xml` (re-parents the Shell bottom-nav
  style onto MaterialComponents) — don't remove it.

## Skills

This repo ships a Claude Code skill at **`.claude/skills/dotnet-maui/`** covering MAUI
environment setup, scaffolding, build/run, and MVVM best practices. Anyone who opens the repo
in Claude Code gets it automatically — no personal install needed. Project-specific commands
and gotchas live in [`CLAUDE.md`](CLAUDE.md).

## Not yet ported (deferred from the web app)

Picture-in-Picture / floating mini-window and the fullscreen alarm view.

## License

[MIT](LICENSE).
