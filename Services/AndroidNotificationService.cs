using Pillstacular.Models;

#if ANDROID
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Maui.ApplicationModel;
#endif

namespace Pillstacular.Services;

public class AndroidNotificationService
{
    private const string ChannelId = "pillstacular_medications";
    private const string ChannelName = "Medication Reminders";
    private const string ChannelDescription =
        "Reminders for scheduled medications.";

    private readonly DatabaseService _database;

    private CancellationTokenSource? _cancellationTokenSource;

    private readonly HashSet<string> _sentReminders = new();

    private int _notificationId = 1000;

    public AndroidNotificationService(DatabaseService database)
    {
        _database = database;
    }

    public void Initialize()
    {
#if ANDROID
        CreateNotificationChannel();
        RequestNotificationPermission();
#endif
    }

    public void ShowNotification(string title, string message)
    {
#if ANDROID
        var context = Android.App.Application.Context;

        var manager = context.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (manager == null)
            return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu &&
            context.CheckSelfPermission(
                Android.Manifest.Permission.PostNotifications) !=
            Permission.Granted)
        {
            return;
        }

        var intent = new Intent(
            context,
            typeof(Microsoft.Maui.MauiApplication));

        intent.SetFlags(
            ActivityFlags.SingleTop |
            ActivityFlags.ClearTop);

        var pendingIntent = PendingIntent.GetActivity(
            context,
            0,
            context.PackageManager?
                .GetLaunchIntentForPackage(context.PackageName!) ??
            intent,
            PendingIntentFlags.UpdateCurrent |
            PendingIntentFlags.Immutable);

        var builder = new Notification.Builder(context, ChannelId)
            .SetContentTitle(title)
            .SetContentText(message)
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent);

        manager.Notify(
            Interlocked.Increment(ref _notificationId),
            builder.Build());
#endif
    }

    public Task StartAsync()
    {
        Stop();

        Initialize();

        _cancellationTokenSource = new CancellationTokenSource();

        _ = RunReminderLoopAsync(
            _cancellationTokenSource.Token);

        return Task.CompletedTask;
    }

    public void Stop()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
    }

    public Task RestartAsync()
    {
        return StartAsync();
    }

    private async Task RunReminderLoopAsync(
        CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(30));

        try
        {
            await CheckRemindersAsync(DateTime.Now);

            while (await timer.WaitForNextTickAsync(
                cancellationToken))
            {
                await CheckRemindersAsync(DateTime.Now);
            }
        }
        catch (System.OperationCanceledException)
        {
            // Reminder loop stopped normally.
        }
    }

    private async Task CheckRemindersAsync(DateTime now)
    {
        try
        {
            var medications =
                await _database.GetMedicationsAsync();

            foreach (var medication in medications)
            {
                if (!medication.IsActive ||
                    medication.IsAsNeeded)
                {
                    continue;
                }

                var schedules =
                    await _database.GetSchedulesAsync(
                        medication.Id);

                foreach (var schedule in schedules)
                {
                    if (!IsScheduledToday(
                        schedule.DaysOfWeek,
                        now.DayOfWeek))
                    {
                        continue;
                    }

                    DateTime scheduledAt =
                        now.Date.Add(schedule.ScheduledTime);

                    if (now < scheduledAt ||
                        now >= scheduledAt.AddMinutes(1))
                    {
                        continue;
                    }

                    string reminderKey =
                        $"{medication.Id}:" +
                        $"{schedule.Id}:" +
                        $"{scheduledAt:yyyyMMddHHmm}";

                    if (!_sentReminders.Add(reminderKey))
                        continue;

                    string name =
                        string.IsNullOrWhiteSpace(
                            medication.Nickname)
                            ? medication.Name
                            : medication.Nickname;

                    ShowNotification(
                        "Medication Reminder",
                        $"Time to take {name}. " +
                        $"Quantity: {schedule.Quantity:G}");
                }
            }

            _sentReminders.RemoveWhere(key =>
            {
                var parts = key.Split(':');

                return parts.Length != 3 ||
                    !DateTime.TryParseExact(
                        parts[2],
                        "yyyyMMddHHmm",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out var reminderTime) ||
                    reminderTime.Date < now.Date;
            });
        }
        catch (Exception)
        {
            // Keep the reminder loop running if a database
            // operation temporarily fails.
        }
    }

    private static bool IsScheduledToday(
        string daysOfWeek,
        DayOfWeek today)
    {
        if (string.IsNullOrWhiteSpace(daysOfWeek))
            return false;

        return daysOfWeek.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Contains(
                today.ToString(),
                StringComparer.OrdinalIgnoreCase);
    }

#if ANDROID
    private static void CreateNotificationChannel()
    {
        var context = Android.App.Application.Context;

        var manager = context.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (manager == null)
            return;

        var channel = new NotificationChannel(
            ChannelId,
            ChannelName,
            NotificationImportance.High)
        {
            Description = ChannelDescription
        };

        manager.CreateNotificationChannel(channel);
    }

    private static void RequestNotificationPermission()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return;

        var activity = Platform.CurrentActivity;

        if (activity == null)
            return;

        if (activity.CheckSelfPermission(
            Android.Manifest.Permission.PostNotifications) ==
            Permission.Granted)
        {
            return;
        }

        activity.RequestPermissions(
            new[]
            {
                Android.Manifest.Permission.PostNotifications
            },
            1001);
    }
#endif
}
