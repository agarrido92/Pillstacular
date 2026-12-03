using Pillstacular.Models;

#if ANDROID
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Maui.ApplicationModel;
#endif

namespace Pillstacular.Services;

public sealed class AndroidNotificationService
{
    private readonly DatabaseService _database;
    private readonly ScheduledDoseService _scheduledDoses;

    private readonly HashSet<string> _sentReminders = new();
    private readonly object _sync = new();

    private CancellationTokenSource? _cancellation;
    private Task? _reminderTask;

    public AndroidNotificationService(
        DatabaseService database,
        ScheduledDoseService scheduledDoses)
    {
        _database = database;
        _scheduledDoses = scheduledDoses;
    }

    public void Initialize()
    {
#if ANDROID
        var context = Android.App.Application.Context;

        var manager = context.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (manager is null)
            return;

        manager.CreateNotificationChannel(
            new NotificationChannel(
                MedicationReminderReceiver.ChannelId,
                "Medication Reminders",
                NotificationImportance.High)
            {
                Description = "Reminders for scheduled medications."
            });
#endif
    }

    public async Task StartAsync()
    {
#if ANDROID
        Initialize();

        await RequestNotificationPermissionAsync();

        lock (_sync)
        {
            if (_reminderTask is { IsCompleted: false })
                return;

            _cancellation?.Dispose();
            _cancellation = new CancellationTokenSource();

            _reminderTask = RunReminderLoopAsync(
                _cancellation.Token);
        }
#endif
        await Task.CompletedTask;
    }

    public void Stop()
    {
        lock (_sync)
        {
            _cancellation?.Cancel();
        }
    }

    public async Task RestartAsync()
    {
        Task? previousTask;

        lock (_sync)
        {
            _cancellation?.Cancel();
            previousTask = _reminderTask;
        }

        if (previousTask is not null)
        {
            try
            {
                await previousTask;
            }
            catch (System.OperationCanceledException)
            {
            }
        }

        lock (_sync)
        {
            _reminderTask = null;
            _cancellation?.Dispose();
            _cancellation = null;
            _sentReminders.Clear();
        }

        await StartAsync();
    }

    private async Task RunReminderLoopAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await CheckRemindersAsync(cancellationToken);

            using var timer = new PeriodicTimer(
                TimeSpan.FromSeconds(30));

            while (await timer.WaitForNextTickAsync(
                cancellationToken))
            {
                await CheckRemindersAsync(cancellationToken);
            }
        }
        catch (System.OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Android reminder loop failed: {ex}");
        }
    }

    private async Task CheckRemindersAsync(
        CancellationToken cancellationToken)
    {
#if ANDROID
        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTime.Now;

        var pendingDoses =
            await _scheduledDoses.GetPendingDosesAsync(now);

        foreach (var dose in pendingDoses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (dose.ScheduledAt > now)
                continue;

            if (!_scheduledDoses.CanOpenScheduledIntake(
                dose, now))
                continue;

            string key =
                $"{dose.ScheduleId}_{dose.ScheduledAt.Ticks}";

            lock (_sync)
            {
                if (_sentReminders.Contains(key))
                    continue;
            }

            bool sent = ShowNotification(dose);

            if (sent)
            {
                lock (_sync)
                {
                    _sentReminders.Add(key);
                }
            }
        }
#endif
    }

    private bool ShowNotification(
        PendingScheduledDose dose)
    {
#if ANDROID
        var context = Android.App.Application.Context;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu &&
            context.CheckSelfPermission(
                Android.Manifest.Permission.PostNotifications)
                != Permission.Granted)
        {
            return false;
        }

        int notificationId = HashCode.Combine(
            dose.ScheduleId,
            dose.ScheduledAt.Ticks) & int.MaxValue;

        var reminderIntent = new Intent(
            context,
            typeof(MedicationReminderReceiver));

        reminderIntent.PutExtra(
            MedicationReminderReceiver.MedicationNameExtra,
            dose.DisplayName);

        reminderIntent.PutExtra(
            MedicationReminderReceiver.QuantityExtra,
            dose.QuantityDisplay);

        reminderIntent.PutExtra(
            MedicationReminderReceiver.NotificationIdExtra,
            notificationId);

        reminderIntent.PutExtra(
            MedicationReminderReceiver.ScheduleIdExtra,
            dose.ScheduleId);

        reminderIntent.PutExtra(
            MedicationReminderReceiver.ScheduledAtExtra,
            dose.ScheduledAt.Ticks);

        context.SendBroadcast(reminderIntent);

        return true;
#else
        return false;
#endif
    }

#if ANDROID
    private static async Task RequestNotificationPermissionAsync()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return;

        var activity = Platform.CurrentActivity;

        if (activity is null)
            return;

        if (activity.CheckSelfPermission(
            Android.Manifest.Permission.PostNotifications)
            == Permission.Granted)
        {
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            activity.RequestPermissions(
                new[]
                {
                    Android.Manifest.Permission.PostNotifications
                },
                1001);
        });
    }
#endif
}