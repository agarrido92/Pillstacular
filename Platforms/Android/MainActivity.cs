using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Pillstacular.Services;

namespace Pillstacular;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges =
        ConfigChanges.ScreenSize |
        ConfigChanges.Orientation |
        ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    public const string OpenScheduledIntakeExtra =
        "open_scheduled_intake";

    private int _pendingScheduleId = -1;
    private long _pendingScheduledAtTicks;
    private bool _openingNotification;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        ReadNotificationIntent(Intent);
        base.OnCreate(savedInstanceState);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);

        if (intent is null)
            return;

        ReadNotificationIntent(intent);

        _ = OpenPendingNotificationAsync();
    }

    protected override void OnPause()
    {
        GetService<ScheduledDoseService>()?.OnAppPaused();

        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();

        GetService<AndroidNotificationService>()?.Initialize();
        GetService<ScheduledDoseService>()?.OnAppResumed();

        _ = OpenPendingNotificationAsync();
    }

    private static T? GetService<T>() where T : class
    {
        return IPlatformApplication.Current?
            .Services.GetService<T>();
    }

    private void ReadNotificationIntent(Intent? intent)
    {
        if (intent is null ||
            !intent.GetBooleanExtra(OpenScheduledIntakeExtra, false))
            return;

        _pendingScheduleId = intent.GetIntExtra(
            MedicationReminderReceiver.ScheduleIdExtra, -1);

        _pendingScheduledAtTicks = intent.GetLongExtra(
            MedicationReminderReceiver.ScheduledAtExtra, 0L);

        intent.RemoveExtra(OpenScheduledIntakeExtra);
    }

    private async Task OpenPendingNotificationAsync()
    {
        if (_openingNotification ||
            _pendingScheduleId < 0 ||
            _pendingScheduledAtTicks <= 0)
            return;

        _openingNotification = true;

        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var doses = GetService<ScheduledDoseService>();
                var navigation =
                    GetService<ScheduledIntakeNavigationService>();

                if (doses is null || navigation is null)
                    return;

                var pending = await doses.GetPendingDosesAsync();

                var dose = pending.FirstOrDefault(d =>
                    d.ScheduleId == _pendingScheduleId &&
                    d.ScheduledAt.Ticks == _pendingScheduledAtTicks);

                if (dose is null)
                {
                    _pendingScheduleId = -1;
                    _pendingScheduledAtTicks = 0;
                    return;
                }

                bool opened = await navigation.OpenAsync(dose);

                if (opened)
                {
                    _pendingScheduleId = -1;
                    _pendingScheduledAtTicks = 0;
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Notification navigation failed: {ex}");
        }
        finally
        {
            _openingNotification = false;
        }
    }
}