using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Pillstacular;

[BroadcastReceiver(Enabled = true, Exported = false)]
public class MedicationReminderReceiver : BroadcastReceiver
{
    public const string ChannelId = "pillstacular_medications";
    public const string MedicationNameExtra = "medication_name";
    public const string QuantityExtra = "quantity";
    public const string NotificationIdExtra = "notification_id";
    public const string ScheduleIdExtra = "schedule_id";
    public const string ScheduledAtExtra = "scheduled_at_ticks";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
            return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu &&
            context.CheckSelfPermission(
                Android.Manifest.Permission.PostNotifications) != Permission.Granted)
            return;

        var manager = context.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (manager is null)
            return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            manager.CreateNotificationChannel(
                new NotificationChannel(
                    ChannelId,
                    "Medication Reminders",
                    NotificationImportance.High)
                {
                    Description = "Reminders for scheduled medications."
                });
        }

        string medicationName =
            intent.GetStringExtra(MedicationNameExtra) ?? "your medication";

        string quantity =
            intent.GetStringExtra(QuantityExtra) ?? "1";

        int notificationId =
            intent.GetIntExtra(NotificationIdExtra, 1000);

        int scheduleId =
            intent.GetIntExtra(ScheduleIdExtra, -1);

        long scheduledAtTicks =
            intent.GetLongExtra(ScheduledAtExtra, 0L);

        var launchIntent = new Intent(context, typeof(MainActivity));

        launchIntent.SetFlags(
            ActivityFlags.SingleTop |
            ActivityFlags.ClearTop);

        launchIntent.PutExtra(
            MainActivity.OpenScheduledIntakeExtra, true);

        launchIntent.PutExtra(ScheduleIdExtra, scheduleId);
        launchIntent.PutExtra(ScheduledAtExtra, scheduledAtTicks);

        var pendingIntent = PendingIntent.GetActivity(
            context,
            notificationId,
            launchIntent,
            PendingIntentFlags.UpdateCurrent |
            PendingIntentFlags.Immutable);

        var builder = Build.VERSION.SdkInt >= BuildVersionCodes.O
            ? new Notification.Builder(context, ChannelId)
            : new Notification.Builder(context);

        var notification = builder
            .SetContentTitle("Medication Reminder")
            .SetContentText(
                $"Time to take {medicationName}.")
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent)
            .Build();

        manager.Notify(notificationId, notification);
    }
}