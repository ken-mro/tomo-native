---
name: dotnet-maui
description: >-
  Develop cross-platform .NET MAUI apps from the command line — environment
  setup, project scaffolding, building/running/debugging on iOS, Android, and
  Mac Catalyst, and MVVM best practices. Use this skill whenever the user is
  working with .NET MAUI: creating a MAUI app or page, running `dotnet new maui`,
  building or launching a MAUI project on a simulator/emulator/device, writing
  XAML or ViewModels, setting up data binding/DI/navigation, or installing and
  troubleshooting the MAUI workload and platform SDKs (Xcode, Android SDK, JDK).
  Trigger on phrases like "MAUI app", "クロスプラットフォームアプリ", "iOS/Android で動かす",
  "XAML", "ViewModel", "dotnet workload install maui" — even when the user does
  not say "MAUI" explicitly but is clearly building a .NET cross-platform app.
---

# .NET MAUI development

.NET MAUI builds native iOS, Android, macOS (Mac Catalyst), and Windows apps from
a single C#/XAML codebase. This skill covers the full CLI workflow so you can work
without Visual Studio: install the toolchain, scaffold projects, build/run on each
platform, and structure the app well with MVVM.

This machine uses a user-local .NET install. The current SDK is **.NET 10 (LTS)**,
so the default target framework monikers (TFMs) are `net10.0-android`,
`net10.0-ios`, `net10.0-maccatalyst`, and `net10.0-windows`. On **macOS the
buildable targets are Android, iOS, and Mac Catalyst** (Windows targets only build
on Windows).

## Before running any dotnet command

The SDK was installed via the official script into `~/.dotnet`, which is not on the
default PATH. Always run dotnet through an environment that includes it. Prefer a
one-shot prefix so it works in any shell:

```bash
export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
dotnet --version   # confirm it resolves (expect 10.x)
```

If `dotnet` is not found, the install or PATH is the problem — see
[references/setup.md](references/setup.md). To make this permanent the user must add
those two `export` lines to `~/.zshrc` themselves (editing shell profiles is left to
the user).

## Choosing what to do

Read the reference file that matches the task. Each is self-contained; load only
what you need to keep context lean.

- **Environment / install / "dotnet not found" / missing platform SDK** →
  [references/setup.md](references/setup.md). Installing the .NET SDK and `maui`
  workload, plus Android (JDK + Android SDK + emulator) and Apple (Xcode) setup,
  and how to diagnose with `dotnet workload list`.

- **Create a new app or add a page/control** →
  [references/scaffolding.md](references/scaffolding.md). `dotnet new maui` and its
  variants, the generated project layout, multi-targeting in the `.csproj`, and
  recommended folder structure (Views/ViewModels/Models/Services).

- **Build, run, debug, deploy** →
  [references/build-run.md](references/build-run.md). Per-platform `dotnet build`
  commands and TFMs, launching on simulators/emulators/devices, selecting a specific
  device, Release builds, and common build-error fixes.

- **Architecture, MVVM, XAML, data binding, DI, navigation** →
  [references/best-practices.md](references/best-practices.md). CommunityToolkit.Mvvm
  (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`), dependency injection
  in `MauiProgram.cs`, Shell navigation, and XAML binding patterns.

## Fast paths

Common end-to-end tasks. Always use the env prefix above first.

**Create and run a new app on iOS (macOS):**

```bash
dotnet new maui -n MyMauiApp
cd MyMauiApp
dotnet build -t:Run -f net10.0-maccatalyst   # fastest desktop loop, no simulator boot
# or for the iOS simulator:
dotnet build -t:Run -f net10.0-ios
```

**Run on Android** (needs JDK + Android SDK — see setup.md):

```bash
dotnet build -t:Run -f net10.0-android
```

Mac Catalyst is the quickest inner loop on a Mac because it runs as a native desktop
app with no simulator to boot — prefer it for verifying logic and UI quickly, then
confirm on iOS/Android before declaring something works.

## Verifying your work

Don't claim a build "works" from a clean compile alone — MAUI apps can build and then
fail to launch (missing simulator, signing, entitlements). Run the app with
`-t:Run`, and for non-trivial changes confirm the screen actually renders. When you
change XAML bindings, a successful build does not prove the binding resolves at
runtime, so launch and look.
