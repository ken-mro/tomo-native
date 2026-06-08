using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;

namespace Tomo.Services;

/// <summary>
/// Schedules a single local notification at the interval's end time — the reliable
/// alert when the app is backgrounded or the screen is off (replaces the web app's
/// Web-Audio scheduling in src/lib/alarmScheduler.ts). Only one is ever pending;
/// each schedule replaces the last, and pause/reset cancels it.
/// (Named <c>INotifier</c> to avoid clashing with the plugin's own INotificationService.)
/// </summary>
public interface INotifier
{
    Task<bool> RequestPermissionAsync();
    Task ScheduleEndAsync(DateTime endLocal, string title, string body);
    void Cancel();
}

public sealed class NotificationService : INotifier
{
    private const int NotificationId = 1001;

    public Task<bool> RequestPermissionAsync() =>
        LocalNotificationCenter.Current.RequestNotificationPermission();

    public async Task ScheduleEndAsync(DateTime endLocal, string title, string body)
    {
        Cancel();
        // Don't schedule in the past (e.g. a near-instant interval).
        if (endLocal <= DateTime.Now.AddMilliseconds(500)) return;

        var request = new NotificationRequest
        {
            NotificationId = NotificationId,
            Title = title,
            Description = body,
            Schedule = new NotificationRequestSchedule { NotifyTime = endLocal },
        };
        await LocalNotificationCenter.Current.Show(request);
    }

    public void Cancel() => LocalNotificationCenter.Current.Cancel(NotificationId);
}
