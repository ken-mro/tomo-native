# Build, run, debug, deploy

CLI commands for compiling and launching a MAUI app per platform. Always export the
SDK env first (`export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"`)
and run from the project directory.

## Target framework monikers (TFMs)

On .NET 10 / macOS the buildable TFMs are:

| TFM                  | Platform     | Builds on macOS? |
| -------------------- | ------------ | ---------------- |
| `net10.0-maccatalyst`| macOS desktop| ✅ (fastest loop) |
| `net10.0-ios`        | iOS          | ✅                |
| `net10.0-android`    | Android      | ✅                |
| `net10.0-windows...` | Windows      | ❌ Windows only   |

A multi-targeted project requires `-f <TFM>` for build/run commands so MSBuild knows
which head to produce.

## Build

```bash
dotnet build -f net10.0-maccatalyst                 # compile one target
dotnet build -f net10.0-ios -c Release              # Release config
dotnet build                                        # all TargetFrameworks (slow)
```

A clean build is necessary but **not sufficient** — MAUI apps compile and then can
still fail to launch (no simulator, signing, entitlements). Don't report success on
build alone; run it.

## Run

The `Run` MSBuild target builds and launches in one step:

```bash
dotnet build -t:Run -f net10.0-maccatalyst          # native desktop window, no sim boot
dotnet build -t:Run -f net10.0-ios                  # default iOS simulator
dotnet build -t:Run -f net10.0-android              # default Android emulator/device
```

**Use Mac Catalyst for the inner loop.** It launches a native window instantly with
no simulator/emulator boot, so it's the quickest way to see a change. Verify on iOS
and Android before claiming cross-platform correctness.

### Pick a specific device / simulator

iOS — target a specific simulator by UDID (`xcrun simctl list devices` to find it):

```bash
dotnet build -t:Run -f net10.0-ios -p:_DeviceName=:v2:udid=SIMULATOR_UDID
```

Boot a simulator first if none is running:

```bash
xcrun simctl boot "iPhone 16"      # or any name from `xcrun simctl list devices`
open -a Simulator
```

Android — start an emulator, then run:

```bash
emulator -list-avds
emulator -avd maui-api35 &         # boots the AVD
adb devices                        # confirm it shows up
dotnet build -t:Run -f net10.0-android
```

Deploy to a physical Android device: enable USB debugging, plug it in, confirm with
`adb devices`, then the same `-t:Run` command targets it.

## Hot Reload while debugging

`dotnet watch` rebuilds and applies XAML/C# Hot Reload on save — fast iteration
without restarting the app:

```bash
dotnet watch -f net10.0-maccatalyst
```

XAML changes apply live; many C# edits apply via Hot Reload, but structural changes
(new types, changed method signatures) trigger a rebuild.

## Release builds & packaging

```bash
# Android APK/AAB
dotnet publish -f net10.0-android -c Release

# iOS (needs provisioning profile + signing identity for device/store)
dotnet publish -f net10.0-ios -c Release \
  -p:RuntimeIdentifier=ios-arm64 \
  -p:CodesignKey="Apple Distribution: ..." \
  -p:CodesignProvision="Your Provisioning Profile"

# Mac Catalyst
dotnet publish -f net10.0-maccatalyst -c Release
```

Artifacts land under `bin/<Config>/<TFM>/`. iOS/Mac store submissions need an Apple
Developer Program account and matching provisioning — check
https://learn.microsoft.com/dotnet/maui/ios/deployment/ before a real release.

## Common build/run errors

- **`error NETSDK1147: ... install the missing workload`** — run
  `dotnet workload install maui` (see [setup.md](setup.md)).
- **iOS: `No installed simulators found`** — open Xcode → Settings → Components and
  install a simulator runtime, or `xcrun simctl list runtimes`.
- **Android: `INSTALL_FAILED_INSUFFICIENT_STORAGE` / no device** — start an AVD or
  plug in a device; confirm with `adb devices`.
- **`The name 'InitializeComponent' does not exist`** — the XAML didn't compile;
  there's an earlier XAML error in the build output — fix that first.
- **Binding shows nothing at runtime but build is clean** — bindings resolve at
  runtime, not compile time (unless you opt into compiled bindings). Check the
  `BindingContext` is set and property names match; see
  [best-practices.md](best-practices.md).
- **Stale errors after big changes** — `dotnet clean` then rebuild, or delete
  `bin/` and `obj/`.
