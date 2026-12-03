using Microsoft.Maui.Storage;

namespace Pillstacular.Services;

public enum ScheduledReminderStatus
{
    Pending,
    NotYet,
    Recorded,
    Dismissed,
    Expired
}

public sealed class ScheduledReminderStateService
{
    private static readonly TimeSpan ReminderWindow =
        TimeSpan.FromHours(4);

    private readonly HashSet<string> _shownThisSession = new();

    private bool _appInForeground = true;

    public ScheduledReminderStatus GetStatus(
        int scheduleId,
        DateTime scheduledAt,
        DateTime? currentTime = null)
    {
        DateTime now = currentTime ?? DateTime.Now;

        if (now < scheduledAt ||
            now >= scheduledAt.Add(ReminderWindow))
        {
            return ScheduledReminderStatus.Expired;
        }

        string key = GetKey(scheduleId, scheduledAt);

        string saved = Preferences.Default.Get(
            key,
            string.Empty);

        return saved switch
        {
            "NotYet" => ScheduledReminderStatus.NotYet,
            "Recorded" => ScheduledReminderStatus.Recorded,
            "Dismissed" => ScheduledReminderStatus.Dismissed,
            _ => ScheduledReminderStatus.Pending
        };
    }

    public bool CanOpenScheduledIntake(
        int scheduleId,
        DateTime scheduledAt,
        DateTime? currentTime = null)
    {
        var status = GetStatus(
            scheduleId,
            scheduledAt,
            currentTime);

        return status is
            ScheduledReminderStatus.Pending or
            ScheduledReminderStatus.NotYet;
    }

    public bool ShouldPromptInApp(
        int scheduleId,
        DateTime scheduledAt,
        DateTime? currentTime = null)
    {
        if (!_appInForeground)
            return false;

        string key = GetKey(scheduleId, scheduledAt);

        return CanOpenScheduledIntake(
                   scheduleId,
                   scheduledAt,
                   currentTime)
               && !_shownThisSession.Contains(key);
    }

    public void MarkPromptShown(
        int scheduleId,
        DateTime scheduledAt)
    {
        _shownThisSession.Add(
            GetKey(scheduleId, scheduledAt));
    }

    public void MarkNotYet(
        int scheduleId,
        DateTime scheduledAt)
    {
        string key = GetKey(scheduleId, scheduledAt);

        Preferences.Default.Set(key, "NotYet");

        _shownThisSession.Add(key);
    }

    public void MarkRecorded(
        int scheduleId,
        DateTime scheduledAt)
    {
        string key = GetKey(scheduleId, scheduledAt);

        Preferences.Default.Set(key, "Recorded");

        _shownThisSession.Add(key);
    }

    public void MarkDismissed(
        int scheduleId,
        DateTime scheduledAt)
    {
        string key = GetKey(scheduleId, scheduledAt);

        Preferences.Default.Set(key, "Dismissed");

        _shownThisSession.Add(key);
    }

    public void OnAppPaused()
    {
        _appInForeground = false;
    }

    public void OnAppResumed()
    {
        if (_appInForeground)
            return;

        _appInForeground = true;
        _shownThisSession.Clear();
    }

    private static string GetKey(
        int scheduleId,
        DateTime scheduledAt)
    {
        return $"scheduled_reminder_{scheduleId}_{scheduledAt.Ticks}";
    }
}
