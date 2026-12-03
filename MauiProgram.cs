using Microsoft.Extensions.Logging;
using Pillstacular.Services;
using Pillstacular.Views;
using Pillstacular.ViewModel;

namespace Pillstacular;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont(
                    "OpenSans-Regular.ttf",
                    "OpenSansRegular");

                fonts.AddFont(
                    "OpenSans-Semibold.ttf",
                    "OpenSansSemibold");
            });

        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<CsvBackupService>();
        builder.Services.AddSingleton<WindowsNotificationService>();
        builder.Services.AddSingleton<AndroidNotificationService>();
        builder.Services.AddSingleton<ScheduledReminderStateService>();
        builder.Services.AddSingleton<ScheduledDoseService>();
        builder.Services.AddSingleton<ScheduledIntakeNavigationService>();

        builder.Services.AddTransient<MainPageViewModel>();
        builder.Services.AddTransient<MedicationsViewModel>();
        builder.Services.AddTransient<AddMedicationViewModel>();

        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<MedicationsPage>();
        builder.Services.AddTransient<AddMedicationPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<SettingsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}