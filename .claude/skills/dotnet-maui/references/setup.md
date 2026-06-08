# Environment setup & troubleshooting

Everything needed to go from "nothing" (or a broken toolchain) to building MAUI apps
on macOS. Most of this is already installed on this machine; use the **Diagnose
first** section to check before reinstalling anything.

## Table of contents

- [Diagnose first](#diagnose-first)
- [.NET SDK](#net-sdk)
- [MAUI workload](#maui-workload)
- [Android prerequisites](#android-prerequisites)
- [Apple (iOS / Mac Catalyst) prerequisites](#apple-ios--mac-catalyst-prerequisites)
- [Common problems](#common-problems)

## Diagnose first

Run these before installing anything. Always export the env first because the SDK
lives in `~/.dotnet`, which is not on the default PATH:

```bash
export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
dotnet --version            # expect 10.x
dotnet workload list        # expect "maui" listed
dotnet new list maui        # expect the MAUI templates
xcode-select -p             # Apple builds: expect a path
echo "$JAVA_HOME"           # Android builds: expect a JDK 17 path
echo "$ANDROID_HOME"        # Android builds: expect an SDK path
```

Interpret the output before acting: if `maui` already shows in `workload list`, do
not reinstall it. Only fix what's actually missing.

## .NET SDK

Installed here via the official script into `~/.dotnet` (user-local, no sudo needed):

```bash
curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
chmod +x /tmp/dotnet-install.sh
/tmp/dotnet-install.sh --channel LTS --install-dir "$HOME/.dotnet"
```

`--channel LTS` gives the long-term-support release (currently .NET 10). Use
`--channel STS` for the latest standard-term release if you specifically need it.

**Make dotnet permanent (user action):** the install script does not edit shell
profiles. To avoid prefixing every command, the user should add these to `~/.zshrc`:

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
```

Editing shell profiles is left to the user — don't modify `~/.zshrc` on their behalf
without being asked. Until they do, use the one-shot `export` prefix.

## MAUI workload

```bash
dotnet workload install maui     # user-local install → no sudo
```

If `dotnet` was installed system-wide (e.g. `/usr/local/share/dotnet`), the workload
install needs `sudo dotnet workload install maui` because that directory is
root-owned. With the `~/.dotnet` install used here, **sudo is not needed** — avoid it
so you don't get a password prompt.

Keep it current with `dotnet workload update`. Verify with `dotnet workload list`;
you should see the `maui` workload ID and its version.

## Android prerequisites

Android builds need a JDK (Microsoft OpenJDK 17) and the Android SDK + a platform +
an emulator or device. The least-effort path is the MSBuild target that installs the
SDK for you against a throwaway project:

```bash
dotnet new maui -n TmpAndroid && cd TmpAndroid
dotnet build -t:InstallAndroidDependencies \
  -f net10.0-android \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:AcceptAndroidSDKLicenses=True
```

Install JDK 17 — on this machine via Homebrew (formula, no sudo):
`brew install openjdk@17`. (The `--cask microsoft-openjdk@17` variant needs sudo to
run its installer, which fails in a non-interactive shell; the formula installs into
the user-owned Homebrew prefix instead.)

Then point the environment at the tools (the user should add these to `~/.zshrc` to
persist):

```bash
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home"
export ANDROID_HOME="$HOME/Library/Android/sdk"
export PATH="$ANDROID_HOME/platform-tools:$ANDROID_HOME/emulator:$ANDROID_HOME/cmdline-tools/latest/bin:$PATH"
```

`InstallAndroidDependencies` installs the SDK, platform-tools, build-tools, and the
matching `platforms;android-<API>` (currently API 36). Create and list emulators
(Apple Silicon uses `arm64-v8a`; Intel uses `x86_64`):

```bash
yes | sdkmanager --licenses >/dev/null     # accept licenses once
sdkmanager --install emulator "system-images;android-36;google_apis;arm64-v8a"
avdmanager create avd -n maui-api36 -k "system-images;android-36;google_apis;arm64-v8a" --device pixel_7
emulator -list-avds            # confirm it exists (expect: maui-api36)
```

If `sdkmanager` reports unaccepted licenses: `./sdkmanager --licenses` and accept.

## Apple (iOS / Mac Catalyst) prerequisites

> Installing full Xcode **cannot be automated** — every route (App Store, `xcodes`,
> direct Apple Developer download) requires Apple ID authentication and a ~10 GB+
> download. This is a manual, user-driven step. Note that the Homebrew `xcodes`
> formula builds from source and itself needs a full Xcode to compile, so it can't
> bootstrap Xcode — use the App Store, or `Xcodes.app`/the prebuilt `xcodes` binary.
> Until full Xcode is installed, only Android builds work; `xcode-select -p` pointing
> at `/Library/Developer/CommandLineTools` means **Command Line Tools only**, which is
> not enough for MAUI Apple targets.

1. Install **Xcode** from the App Store (the version must match the MAUI release —
   see https://github.com/dotnet/maui/wiki/Release-Versions).
2. Install the command-line tools and accept the license:

   ```bash
   xcode-select --install
   sudo xcodebuild -license accept
   xcode-select -p            # should print the Xcode path
   ```

3. Launch Xcode once so it finishes component install, then confirm a simulator
   runtime is present:

   ```bash
   xcrun simctl list devices available | head
   ```

Mac Catalyst needs no simulator — it runs as a native macOS app, which makes it the
fastest target for an inner dev loop. See [build-run.md](build-run.md).

## Common problems

- **`zsh: command not found: dotnet`** — PATH doesn't include `~/.dotnet`. Re-run the
  `export` prefix; for a permanent fix the user adds it to `~/.zshrc`.
- **`Workload ID maui isn't supported`** — SDK too old or feature band mismatch. Run
  `dotnet --version` and `dotnet workload update`.
- **iOS build: "Could not find a valid Xcode"** — run `xcode-select --install`, then
  `sudo xcode-select -s /Applications/Xcode.app/Contents/Developer`.
- **Android build: "Could not determine Android SDK location"** — `ANDROID_HOME`
  isn't set or points nowhere. Re-check the export above and that the dir has
  `platform-tools`, `cmdline-tools`, `build-tools` subfolders.
- **`JAVA_HOME` wrong version** — MAUI on .NET 10 expects JDK 17. `java -version`
  must report 17.x.
