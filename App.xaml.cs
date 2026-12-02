using Pillstacular.Services;

namespace Pillstacular;

public partial class App : Application
{
    private readonly WindowsNotificationService
        _windowsNotificationService;

    private readonly AndroidNotificationService
        _androidNotificationService;

    public App(
        WindowsNotificationService windowsNotificationService,
        AndroidNotificationService androidNotificationService)
    {
        InitializeComponent();

        _windowsNotificationService = windowsNotificationService;
        _androidNotificationService = androidNotificationService;
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        var window = new Window(new AppShell());

#if ANDROID
        window.Created += async (_, _) =>
        {
            try
            {
                await _androidNotificationService.StartAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Android notification startup failed: {ex}");
            }
        };

        window.Destroying += (_, _) =>
        {
            _androidNotificationService.Stop();
        };
#endif

#if WINDOWS
        window.Created += async (_, _) =>
        {
            try
            {
                await _windowsNotificationService.StartAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Notification startup failed: {ex}");
            }
        };

        window.Destroying += (_, _) =>
        {
            _windowsNotificationService.Stop();
        };
#endif

        return window;
    }
}