using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Pillstacular;

[BroadcastReceiver(
    Enabled = true,
    Exported = false)]
public class MedicationReminderReceiver : BroadcastReceiver
{
    public const string ChannelId = "pillstacular_medications";

    public const string MedicationNameExtra = "medication_name";
    public const string QuantityExtra = "quantity";
    public const string NotificationIdExtra = "notification_id";

    public override void OnReceive(
        Context? context,
        Intent? intent)
    {
        if (context == null || intent == null)
            return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu &&
            context.CheckSelfPermission(
                Android.Manifest.Permission.PostNotifications) !=
            Permission.Granted)
        {
            return;
        }

        var manager = context.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (manager == null)
            return;

        var channel = new NotificationChannel(
            ChannelId,
            "Medication Reminders",
            NotificationImportance.High)
        {
            Description = "Reminders for scheduled medications."
        };

        manager.CreateNotificationChannel(channel);

        string medicationName =
            intent.GetStringExtra(MedicationNameExtra)
            ?? "your medication";

        string quantity =
            intent.GetStringExtra(QuantityExtra)
            ?? "1";

        int notificationId =
            intent.GetIntExtra(NotificationIdExtra, 1000);

        var launchIntent = context.PackageManager?
            .GetLaunchIntentForPackage(context.PackageName!);

        PendingIntent? pendingIntent = null;

        if (launchIntent != null)
        {
            launchIntent.SetFlags(
                ActivityFlags.SingleTop |
                ActivityFlags.ClearTop);

            pendingIntent = PendingIntent.GetActivity(
                context,
                notificationId,
                launchIntent,
                PendingIntentFlags.UpdateCurrent |
                PendingIntentFlags.Immutable);
        }

        var notification = new Notification.Builder(
                context,
                ChannelId)
            .SetContentTitle("Medication Reminder")
            .SetContentText(
                $"Time to take {medicationName}. Quantity: {quantity}")
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent)
            .Build();

        manager.Notify(notificationId, notification);
    }
}