using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Firebase;
using Microsoft.Maui;
using Plugin.Firebase.CloudMessaging;

namespace JCA.Mobile;

[Activity(Theme = "@style/Maui.MainTheme.NoActionBar", MainLauncher = true
    , ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // Firebase itself is initialized by CrossFirebase.Initialize in MauiProgram's
        // OnCreate lifecycle event, which runs inside base.OnCreate.
        base.OnCreate(savedInstanceState);

        // Register Android 8.0+ Notification Channel
        CreateNotificationChannel();

        // Pass the Android Intent context to FCM
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleIntent(intent);
    }

    private static void HandleIntent(Intent? intent)
    {
        if (intent != null)
        {
            FirebaseCloudMessagingImplementation.OnNewIntent(intent);
        }
    }

    private void CreateNotificationChannel()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var channelId = "default_channel";
            var channelName = "General Notifications";
            var notificationManager = (NotificationManager)GetSystemService(NotificationService)!;

            var channel = new NotificationChannel(channelId, channelName, NotificationImportance.High)
            {
                Description = "General app notification channel"
            };

            notificationManager.CreateNotificationChannel(channel);

            // Set default channel for Plugin.Firebase
            FirebaseCloudMessagingImplementation.ChannelId = channelId;
        }
    }
}