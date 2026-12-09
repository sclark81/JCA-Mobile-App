using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;


#if ANDROID || IOS
using Firebase;
using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.EventArgs;
#endif

namespace JCA.Mobile.Services
{
    public class PushNotificationService
    {
        private const string FcmTokenKey = "fcm_token";

        private static string BaseUrl => ApiConfig.BaseUrl;

        private const string RegisterPath = "/api/mobile/device/register";
        private const string UnregisterPath = "/api/mobile/device/unregister";

        private readonly AuthService _authService;
        private readonly HttpClient _httpClient;

        public PushNotificationService(AuthService authService)
        {
            _authService = authService;

            AuthenticatedHttpClientHandler handler = new AuthenticatedHttpClientHandler(authService, ApiConfig.CreateInnerHandler());
            _httpClient = new HttpClient(handler);
        }

        /// <summary>
        /// Subscribes to FCM notification-received, notification-tapped, and token-refresh events.
        /// Call once at app startup after Firebase is initialized.
        /// </summary>
        public void SubscribeToNotifications()
        {
#if ANDROID || IOS
            CrossFirebaseCloudMessaging.Current.NotificationReceived += OnNotificationReceived;
            CrossFirebaseCloudMessaging.Current.NotificationTapped += OnNotificationTapped;
            CrossFirebaseCloudMessaging.Current.TokenChanged += OnTokenChanged;
#endif
        }

        /// <summary>
        /// Asks for notification permission if needed, gets the current FCM token and registers it
        /// with the server. Call after every successful sign-in (including automatic sign-in at launch):
        /// it always re-registers, because the server may not have this device's token.
        /// </summary>
        public async Task RefreshDeviceRegistrationAsync()
        {
            try
            {
#if ANDROID || IOS
#if ANDROID
                // Android 13+ needs the user to allow notifications at runtime.
                PermissionStatus status = await MainThread.InvokeOnMainThreadAsync(
                    () => Permissions.RequestAsync<Permissions.PostNotifications>());
                System.Diagnostics.Debug.WriteLine($"FCM: Notification permission {status}.");
#endif
                // On iOS this also asks for notification permission.
                await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
                string fcmToken = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();

                if (string.IsNullOrEmpty(fcmToken))
                {
                    System.Diagnostics.Debug.WriteLine("FCM: Token is empty, skipping registration.");
                    return;
                }

                await SecureStorage.SetAsync(FcmTokenKey, fcmToken);
                await RegisterTokenWithServerAsync(fcmToken);
#else
                await Task.CompletedTask;
#endif
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FCM: Registration error - {ex.Message}");
            }
        }

        /// <summary>
        /// Clears the device FCM token from the server. Call on logout.
        /// </summary>
        public async Task UnregisterDeviceAsync()
        {
            try
            {
                string? fcmToken = await SecureStorage.GetAsync(FcmTokenKey);
                if (string.IsNullOrEmpty(fcmToken))
                {
                    return;
                }

                object payload = new { fcmToken };
                string json = JsonConvert.SerializeObject(payload);
                StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await _httpClient.PostAsync(BaseUrl + UnregisterPath, content);

                if (response.IsSuccessStatusCode)
                {
                    SecureStorage.Remove(FcmTokenKey);
                    System.Diagnostics.Debug.WriteLine("FCM: Device unregistered.");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"FCM: Unregister failed - {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FCM: Unregister error - {ex.Message}");
            }
        }

        private async Task RegisterTokenWithServerAsync(string fcmToken)
        {
            try
            {
                string platform = DeviceInfo.Current.Platform == DevicePlatform.Android ? "Android" : "iOS";

                object payload = new { fcmToken, platform };
                string json = JsonConvert.SerializeObject(payload);
                StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await _httpClient.PostAsync(BaseUrl + RegisterPath, content);

                System.Diagnostics.Debug.WriteLine(
                    $"FCM: Device registration {(response.IsSuccessStatusCode ? "succeeded" : "failed")} - {response.StatusCode}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FCM: Server registration error - {ex.Message}");
            }
        }

        // Where a tapped notification should take the user. Kept until the user is signed in and
        // the main tabs are showing, since a tap can launch the app cold onto the login page.
        private int? _pendingTicketId;
        private bool _pendingHome;

        /// <summary>
        /// Opens the screen for a notification the user tapped, once the app is past the login page.
        /// Called after a tap, and again after sign-in completes.
        /// </summary>
        public async Task HandlePendingNavigationAsync()
        {
            if (_pendingTicketId == null && !_pendingHome) return;

            Shell? shell = Shell.Current;
            if (shell == null || !await _authService.IsTokenValidAsync()) return;
            if (shell.CurrentState.Location.OriginalString.Contains("LoginPage")) return;

            int? ticketId = _pendingTicketId;
            _pendingTicketId = null;
            _pendingHome = false;

            if (ticketId.HasValue)
            {
                await shell.GoToAsync("//MainPage/Maintenance");
                await shell.GoToAsync($"MaintenanceDetailPage?id={ticketId.Value}");
            }
            else
            {
                await shell.GoToAsync("//MainPage/Home");
            }
        }

#if ANDROID || IOS
        private void OnNotificationReceived(object? sender, FCMNotificationReceivedEventArgs args)
        {
            // While the app is open the plugin still shows the system notification banner,
            // so there's nothing to do here; tapping the banner goes through OnNotificationTapped.
            System.Diagnostics.Debug.WriteLine($"FCM: Notification received - {args.Notification?.Title}");
        }

        private void OnNotificationTapped(object? sender, FCMNotificationTappedEventArgs args)
        {
            IDictionary<string, string>? data = args.Notification?.Data;
            if (data != null &&
                data.TryGetValue("type", out string? type) && type == "maintenance" &&
                data.TryGetValue("ticketId", out string? idText) && int.TryParse(idText, out int ticketId))
            {
                _pendingTicketId = ticketId;
            }
            else
            {
                _pendingHome = true;
            }

            MainThread.BeginInvokeOnMainThread(async () => await HandlePendingNavigationAsync());
        }

        private async void OnTokenChanged(object? sender, FCMTokenChangedEventArgs args)
        {
            string newToken = args.Token;
            await SecureStorage.SetAsync(FcmTokenKey, newToken);

            // Before sign-in there's no one to register the token for; sign-in registers it then.
            if (!await _authService.HasStoredSessionAsync()) return;

            System.Diagnostics.Debug.WriteLine("FCM: Token refreshed, re-registering.");
            await RegisterTokenWithServerAsync(newToken);
        }
#endif
    }
}