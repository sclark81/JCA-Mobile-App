using CommunityToolkit.Maui;
using JCA.Mobile.Services;
using JCA.Mobile.ViewModels;
using JCA.Mobile.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.LifecycleEvents;


#if IOS
using Plugin.Firebase.Core.Platforms.iOS;
#elif ANDROID
using Plugin.Firebase.Core.Platforms.Android;
#endif

namespace JCA.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            MauiAppBuilder builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                //.UseFirebase()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .ConfigureLifecycleEvents(events =>
                {
#if IOS
                    events.AddiOS(iOS => iOS.WillFinishLaunching((app, launchOptions) =>
                    {
                        CrossFirebase.Initialize();
                        return false;
                    }));
#elif ANDROID
                    events.AddAndroid(android => android.OnCreate((activity, _) =>
                    {
                        // Plugin.Firebase 4.x needs a way to find the current activity.
                        CrossFirebase.Initialize(activity, () => Platform.CurrentActivity!);
                    }));
#endif
                });
#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Register Services
            //builder.Services.AddSingleton<ThemeService>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<PushNotificationService>();
#if DEBUG
            builder.Services.AddSingleton<AnnouncementService>(sp =>
            {
                AuthService authService = sp.GetRequiredService<AuthService>();
                HttpClientHandler sslHandler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };
                AuthenticatedHttpClientHandler handler = new AuthenticatedHttpClientHandler(authService, sslHandler);
                return new AnnouncementService(new HttpClient(handler), authService);
            });
            builder.Services.AddSingleton<MaintenanceService>(sp =>
            {
                AuthService authService = sp.GetRequiredService<AuthService>();
                HttpClientHandler sslHandler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };
                AuthenticatedHttpClientHandler handler = new AuthenticatedHttpClientHandler(authService, sslHandler);
                return new MaintenanceService(new HttpClient(handler));
            });
#else
        builder.Services.AddSingleton<AnnouncementService>(sp =>
        {
            AuthService authService = sp.GetRequiredService<AuthService>();
            AuthenticatedHttpClientHandler handler = new AuthenticatedHttpClientHandler(authService);
            return new AnnouncementService(new HttpClient(handler), authService);
        });
        builder.Services.AddSingleton<MaintenanceService>(sp =>
        {
            AuthService authService = sp.GetRequiredService<AuthService>();
            AuthenticatedHttpClientHandler handler = new AuthenticatedHttpClientHandler(authService);
            return new MaintenanceService(new HttpClient(handler));
        });
#endif

            // Register Shell
            builder.Services.AddTransient<AppShell>();

            // Register ViewModels
            builder.Services.AddTransient<ViewModels.MainViewModel>();
            builder.Services.AddTransient<ViewModels.MaintenanceViewModel>();
            builder.Services.AddTransient<ViewModels.CreateTicketViewModel>();
            builder.Services.AddTransient<ViewModels.MaintenanceDetailViewModel>();

            // Register Pages
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<MaintenancePage>();
            builder.Services.AddTransient<CreateTicketPage>();
            builder.Services.AddTransient<MaintenanceDetailPage>();


#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
