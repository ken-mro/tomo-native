# Scaffolding: creating apps, pages, and project structure

How to generate MAUI projects and items with the CLI, what the template produces,
and how to organize a codebase that will stay maintainable as it grows.

## Templates

Verified installed template short names (`dotnet new list maui`):

| Short name             | What it creates                                            |
| ---------------------- | ---------------------------------------------------------- |
| `maui`                 | Standard XAML app (the default starting point)             |
| `maui-blazor`          | Blazor Hybrid app (web UI in a native shell)               |
| `maui-blazor-web`      | Blazor Hybrid + shared web app                             |
| `mauilib`              | Class library multi-targeted across MAUI platforms         |
| `maui-multiproject`    | Head-per-platform multi-project layout                     |
| `maui-page-xaml`       | ContentPage (XAML + code-behind) — **item** template       |
| `maui-page-csharp`     | ContentPage (C# only) — item template                      |
| `maui-view-xaml`       | ContentView (XAML) — item template                         |
| `maui-window-xaml`     | Window (XAML) — item template                              |
| `maui-dict-xaml`       | ResourceDictionary (XAML) — item template                  |

Default for a new app is XAML (`maui`). Choose `maui-blazor` only when the user wants
to reuse web/Razor UI; it has a different mental model (HTML/CSS instead of XAML).

## Create a project

```bash
dotnet new maui -n MyMauiApp        # creates ./MyMauiApp/
cd MyMauiApp
```

Useful options:

- `-o <dir>` output directory (defaults to the project name).
- `-f net10.0` pin the framework version (defaults to the installed SDK's, .NET 10).

To target a subset of platforms, edit `<TargetFrameworks>` in the `.csproj` after
creation (see below) — there is no CLI flag that prunes platforms at creation time.

## Add items to an existing project

From the project directory:

```bash
dotnet new maui-page-xaml -n DetailPage -o Views
dotnet new maui-view-xaml -n CardView   -o Views/Controls
dotnet new maui-dict-xaml -n Colors     -o Resources/Styles
```

Item templates wire up the XAML + code-behind pair and the right namespaces. After
adding a page you still register its route/navigation yourself — see
[best-practices.md](best-practices.md).

## What the `maui` template generates

```
MyMauiApp/
├── MyMauiApp.csproj          # multi-targets net10.0-android/ios/maccatalyst/windows
├── MauiProgram.cs            # app builder + DI registrations (composition root)
├── App.xaml / App.xaml.cs    # Application object, app-wide resources
├── AppShell.xaml / .cs       # Shell: navigation + routes
├── MainPage.xaml / .cs       # the first page
├── Platforms/                # per-platform entry points & native config
│   ├── Android/  iOS/  MacCatalyst/  Windows/  Tizen/
└── Resources/
    ├── AppIcon/  Splash/     # icon & splash source (SVG → generated per platform)
    ├── Fonts/  Images/  Raw/
    └── Styles/Colors.xaml, Styles.xaml
```

`MauiProgram.cs` is the composition root — register fonts, services, pages, and
ViewModels in DI here. `AppShell` defines navigation. `Platforms/` holds the native
heads; you rarely edit these except for platform-specific config (permissions,
Info.plist, AndroidManifest).

## Multi-targeting in the `.csproj`

The key line controls which platforms build. To restrict to mobile + Mac on macOS:

```xml
<PropertyGroup>
  <TargetFrameworks>net10.0-android;net10.0-ios;net10.0-maccatalyst</TargetFrameworks>
  <!-- Windows head only builds on Windows; guard it: -->
  <TargetFrameworks Condition="$([MSBuild]::IsOSPlatform('windows'))">$(TargetFrameworks);net10.0-windows10.0.19041.0</TargetFrameworks>
  <OutputType>Exe</OutputType>
  <ApplicationTitle>MyMauiApp</ApplicationTitle>
  <ApplicationId>com.example.mymauiapp</ApplicationId>
  <ApplicationDisplayVersion>1.0</ApplicationDisplayVersion>
  <ApplicationVersion>1</ApplicationVersion>
</PropertyGroup>
```

Trimming the target list to what you actually build speeds up restore and build a
lot. `ApplicationId` must be a reverse-DNS string and is hard to change later, so set
it deliberately up front.

## Recommended folder structure

A clean separation pays off quickly. Add these folders to the generated project:

```
MyMauiApp/
├── Models/        # plain data + domain types (POCOs, DTOs)
├── Services/      # data access, HTTP, persistence — interfaces + implementations
├── ViewModels/    # one per view; presentation state + commands (no UI types)
├── Views/         # XAML pages & controls; thin code-behind
└── Resources/Styles/
```

The rule that keeps this healthy: **ViewModels never reference View types** (no
`Button`, `Page`, etc.). That's what makes them unit-testable and what
[best-practices.md](best-practices.md) builds on. Keep code-behind limited to
`InitializeComponent()` and genuinely visual logic (animations) — business logic
belongs in the ViewModel.

Add the MVVM toolkit early so new ViewModels can use it:

```bash
dotnet add package CommunityToolkit.Mvvm
dotnet add package CommunityToolkit.Maui     # optional: behaviors, converters, controls
```
