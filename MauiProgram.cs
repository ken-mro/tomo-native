using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;
using Plugin.LocalNotification;
using Tomo.Services;
using Tomo.ViewModels;
using Tomo.Views;

namespace Tomo;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseLocalNotification()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("Fredoka-Regular.ttf", "Fredoka");
				fonts.AddFont("Fredoka-Medium.ttf", "FredokaMedium");
				fonts.AddFont("Fredoka-SemiBold.ttf", "FredokaSemiBold");
				fonts.AddFont("Quicksand-Regular.ttf", "Quicksand");
				fonts.AddFont("Quicksand-Medium.ttf", "QuicksandMedium");
				fonts.AddFont("Quicksand-SemiBold.ttf", "QuicksandSemiBold");
				fonts.AddFont("Quicksand-Bold.ttf", "QuicksandBold");
			});

		// --- services ---
		builder.Services.AddSingleton(AudioManager.Current);
		builder.Services.AddSingleton<IDispatcher>(sp => Application.Current!.Dispatcher);
		builder.Services.AddSingleton<IClock, SystemClock>();
		builder.Services.AddSingleton<ITimerTicker, DispatcherTimerTicker>();
		builder.Services.AddSingleton<IPreferencesStore, PreferencesStore>();
		builder.Services.AddSingleton<IThemeService, ThemeService>();
		builder.Services.AddSingleton<ICustomSoundStore, CustomSoundStore>();
		builder.Services.AddSingleton<IAudioService, AudioService>();
		builder.Services.AddSingleton<INotifier, NotificationService>();
		builder.Services.AddSingleton<IAlarmCoordinator, AlarmCoordinator>();
		builder.Services.AddSingleton<ITimerEngine, TimerEngine>();

		// --- view models + pages ---
		builder.Services.AddSingleton<MainViewModel>();
		builder.Services.AddSingleton<MainPage>();
		builder.Services.AddTransient<SettingsViewModel>();
		builder.Services.AddTransient<SettingsPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
