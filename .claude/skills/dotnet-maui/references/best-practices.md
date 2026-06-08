# MVVM, XAML, DI & navigation best practices

How to structure a MAUI app so it stays testable and maintainable. The core idea is
**MVVM**: keep UI (View) separate from presentation state/logic (ViewModel) separate
from data (Model). The View knows the ViewModel; the ViewModel knows the Model;
neither inner layer reaches back out. That separation is what makes logic unit-testable
without spinning up UI, and lets the UI be redesigned without touching logic.

Microsoft's reference guidance: https://learn.microsoft.com/dotnet/architecture/maui/

## Use CommunityToolkit.Mvvm

Hand-writing `INotifyPropertyChanged` and `ICommand` is boilerplate-heavy and
error-prone. The community MVVM toolkit generates it from attributes at compile time
(source generators), so you write a fraction of the code. Add it once:

```bash
dotnet add package CommunityToolkit.Mvvm
```

A ViewModel then looks like this:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public partial class CounterViewModel : ObservableObject
{
    // generates a Count property that raises PropertyChanged
    [ObservableProperty]
    private int count;

    // generates an IncrementCommand (ICommand) bound to this method
    [RelayCommand]
    private void Increment() => Count++;

    // async work → AsyncRelayCommand, keeps the UI thread free
    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try { /* await service call */ }
        finally { IsBusy = false; }
    }

    [ObservableProperty]
    private bool isBusy;
}
```

The `partial` keyword is required — the generator emits the other half of the class.
`[ObservableProperty]` on a field `count` generates a public `Count` property;
`[RelayCommand]` on `Increment()` generates `IncrementCommand`. Bind to the generated
names, not the fields.

Why this matters: the generated `PropertyChanged` plumbing follows the rules that keep
bindings correct — it only raises when the value actually changes, and it raises after
the setter completes. Async commands (`AsyncRelayCommand`) keep I/O off the UI thread,
which is the single biggest perceived-performance win on mobile.

## Wire ViewModels to Views with DI

Register pages and ViewModels in `MauiProgram.cs` (the composition root) and let the
constructor inject dependencies. This keeps Views and ViewModels loosely coupled and
testable — no `new ViewModel(...)` scattered through code-behind.

```csharp
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Services
        builder.Services.AddSingleton<IDataService, DataService>();

        // ViewModels + their Pages (transient pages, scoped/singleton VMs as needed)
        builder.Services.AddSingleton<CounterViewModel>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddTransient<DetailViewModel>();
        builder.Services.AddTransient<DetailPage>();

        return builder.Build();
    }
}
```

The page receives its ViewModel through the constructor and assigns the
`BindingContext`:

```csharp
public partial class MainPage : ContentPage
{
    public MainPage(CounterViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
```

Prefer **view-first composition** like this (page resolves its VM via DI). It aligns
with MAUI's navigation system, which constructs pages, and keeps VMs free of any view
dependency. Avoid instantiating VMs declaratively in XAML for anything beyond a trivial
design-time stub, because that forces a parameterless constructor and blocks DI.

## Bind in XAML

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             x:Class="MyMauiApp.Views.MainPage">
    <VerticalStackLayout Padding="24" Spacing="12">
        <Label Text="{Binding Count, StringFormat='Count: {0}'}" />
        <Button Text="Increment" Command="{Binding IncrementCommand}" />
        <Button Text="Load"
                Command="{Binding LoadCommand}"
                IsEnabled="{Binding IsBusy, Converter={StaticResource InvertedBool}}" />
        <ActivityIndicator IsRunning="{Binding IsBusy}" IsVisible="{Binding IsBusy}" />
    </VerticalStackLayout>
</ContentPage>
```

Bind UI state to ViewModel properties rather than toggling controls in code-behind —
e.g. enable/disable via `IsBusy`, not by reaching for the button in C#. For lists, bind
to `ObservableCollection<T>` so add/remove updates the UI automatically.

### Compiled bindings (recommended)

Bindings are resolved by reflection at runtime by default, so a typo fails silently.
Opt into **compiled bindings** for type-safety and speed by declaring the binding's
data type:

```xml
<ContentPage ...
    xmlns:vm="clr-namespace:MyMauiApp.ViewModels"
    x:DataType="vm:CounterViewModel">
```

With `x:DataType` set, binding errors become build errors and bindings run faster.

## Navigation with Shell

`AppShell` defines the app's navigation structure and named routes. Register routes,
then navigate by route from a ViewModel command using `Shell.Current.GoToAsync` —
passing parameters as a dictionary keeps the VM independent of page types.

```csharp
// Register a detail route (e.g. in AppShell constructor)
Routing.RegisterRoute("detail", typeof(DetailPage));

// Navigate from a ViewModel command, passing a parameter
[RelayCommand]
private async Task GoToDetailAsync(Item item) =>
    await Shell.Current.GoToAsync("detail", new Dictionary<string, object>
    {
        ["Item"] = item
    });
```

Receive the parameter on the target ViewModel with `[QueryProperty]`:

```csharp
[QueryProperty(nameof(Item), "Item")]
public partial class DetailViewModel : ObservableObject
{
    [ObservableProperty]
    private Item item;
}
```

Use `GoToAsync("..")` to go back, and absolute routes (`"//main"`) to reset the stack.

## Keep it healthy

- **ViewModels reference no UI types.** No `Button`, `Page`, `Application.Current`
  navigation calls buried in VMs beyond `Shell.Current.GoToAsync`. If a VM needs
  platform behavior, inject an interface and implement it in a service.
- **Thin code-behind.** `InitializeComponent()` plus genuinely visual logic only.
- **Services behind interfaces.** Inject `IDataService`, not a concrete class — swap a
  fake in tests.
- **Async for I/O.** Use `AsyncRelayCommand` and `await`; never block the UI thread.
- **One ViewModel per View.** A page's VM owns that page's state and commands; share
  data between pages through services, not by reaching across VMs.
