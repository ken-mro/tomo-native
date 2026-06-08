# CLAUDE.md — tomo-native

Native **.NET MAUI** port of the `tomo` Pomodoro web app (Android / iOS / Mac Catalyst).
For general MAUI workflow (environment, scaffolding, build/run, MVVM), use the **vendored
skill** at `.claude/skills/dotnet-maui/` — it ships with this repo, so you don't need it
installed personally. This file records only what's specific to *this* project.

## Environment (export before any `dotnet`/`adb` command)

```bash
export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home"
export ANDROID_HOME="$HOME/Library/Android/sdk"
```

## Project shape

- **`Tomo.Core/`** — net10.0 class library, **no MAUI dependency**: the drift-free timer
  engine (`Services/TimerEngine.cs`), models, and service interfaces. Unit-tested in isolation.
- **`Tomo.Core.Tests/`** — xUnit tests for the engine (`dotnet test Tomo.Core.Tests`).
- **`Tomo` app** (repo root `Tomo.csproj`) — MVVM UI: `Views/`, `ViewModels/`, `Services/`
  (audio, notifications, theme, localization, preferences), `Resources/`, `Platforms/`.
- No `.sln`; three `.csproj`. `ApplicationId` = `dev.tomo.app`, title `tomo`.
- TFMs: `net10.0-android` always; `+net10.0-ios;net10.0-maccatalyst` off Linux; `+windows` on Windows.

## Build / run / test

```bash
dotnet test Tomo.Core.Tests/Tomo.Core.Tests.csproj          # engine unit tests

dotnet build Tomo.csproj -t:Run -f net10.0-maccatalyst       # fastest inner loop (desktop)
dotnet build Tomo.csproj -t:Run -f net10.0-android           # boot the emulator first (see below)
dotnet build Tomo.csproj -f net10.0-ios                      # then install/launch via simctl (see gotchas)
```

## Gotchas (this repo's hard-won lessons)

- **Android emulator** is the AVD `maui-api36`. Launch it with **`-gpu host`** for smooth
  interactive use:
  `"$ANDROID_HOME/emulator/emulator" -avd maui-api36 -gpu host &`.
  The software renderer (`-gpu swiftshader_indirect`) is laggy/glitchy on macOS — that's the
  "emulator misbehaving" symptom, *not* an app bug.
- **Stale fast-deploy**: if a launch crashes with "No assemblies found … Fast Deployment", or the
  app doesn't reflect your changes, the incremental deploy is stale →
  `adb uninstall dev.tomo.app` and rebuild with `-t:Run`. Don't install the APK directly.
- **iOS launch hangs**: `dotnet build -t:Run -f net10.0-ios` (mlaunch) hangs. Build without
  `-t:Run`, then install/launch directly:
  `xcrun simctl install booted <…/bin/Debug/net10.0-ios/iossimulator-*/Tomo.app>` then
  `xcrun simctl launch booted dev.tomo.app`.
- **Icon/splash SVG changes** aren't picked up until you clear the resizetizer cache:
  `rm -rf obj/**/resizetizer`. A sub-2s build means assets weren't regenerated.
- **Do not delete** `Platforms/Android/Resources/values/styles.xml`. It re-parents
  `Widget.Design.BottomNavigationView` onto `Widget.MaterialComponents.BottomNavigationView`;
  without it the MAUI Shell crashes at startup on a clean build
  (`IllegalArgumentException: … requires … Theme.MaterialComponents`).
- **Orientation / landscape**: read orientation from `DeviceDisplay.Current.MainDisplayInfo`,
  not `OnSizeAllocated` (which reports stale dimensions right after a rotation). The page
  `ScrollView` is set to `ScrollOrientation.Neither` in landscape so the reflowed layout never
  scrolls — see `Views/MainPage.xaml.cs` `ApplyOrientation`.
- **Ring dial vs ScrollView**: the ring is a drag-to-adjust dial (`GraphicsView`
  Start/Drag/EndInteraction). To stop the surrounding `ScrollView` stealing the drag, it calls
  `RequestDisallowInterceptTouchEvent` (Android) / toggles `UIScrollView.ScrollEnabled` (iOS).
- **i18n**: strings live in `Services/Localization/Strings.cs` (in-code tables, not `.resx`).
  `LocalizationManager.SetLanguage` raises `PropertyChanged(string.Empty)` because MAUI doesn't
  reliably re-evaluate indexer bindings on the `"Item[]"` signal.
- **Testing on the iOS simulator**: rotating it or injecting touches via `osascript` needs
  macOS **Accessibility / Screen-Recording** permission for the terminal/automation process
  (else error 1002). Android is fully scriptable via `adb`.
