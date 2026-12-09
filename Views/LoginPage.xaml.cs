using JCA.Mobile.Services;

namespace JCA.Mobile.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;
        private readonly PushNotificationService _pushNotificationService;
        private bool _triedAutoSignIn;

        public LoginPage(AuthService authService, PushNotificationService pushNotificationService)
        {
            InitializeComponent();
            _authService = authService;
            _pushNotificationService = pushNotificationService;
        }

        /// <summary>
        /// At launch, skip the sign-in button if the user is still signed in from last time
        /// (refreshing the access token if it has expired).
        /// </summary>
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (_triedAutoSignIn) return;
            _triedAutoSignIn = true;

            if (!await _authService.HasStoredSessionAsync()) return;

            SetBusy(true);
            try
            {
                string? token = await _authService.GetValidAccessTokenAsync();
                if (!string.IsNullOrEmpty(token))
                {
                    await CompleteSignInAsync();
                }
            }
            catch (Exception ex)
            {
                // e.g. offline at launch: leave the sign-in button available.
                System.Diagnostics.Debug.WriteLine($"Auto sign-in failed: {ex.Message}");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            SetBusy(true);
            ErrorLabel.IsVisible = false;

            try
            {
                bool success = await _authService.LoginAsync();

                if (success)
                {
                    await CompleteSignInAsync();
                }
                else
                {
                    ErrorLabel.Text = "Login failed. Please try again.";
                    ErrorLabel.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = $"Error: {ex.Message}";
                ErrorLabel.IsVisible = true;
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task CompleteSignInAsync()
        {
#if ANDROID || IOS
            await _pushNotificationService.RefreshDeviceRegistrationAsync();
#endif
            // Apply role-based tab visibility before navigating
            await ((AppShell)Shell.Current).ApplyUserRolesAsync();

            await Shell.Current.GoToAsync("//MainPage");

            // If the app was opened by tapping a notification, go to its screen now.
            await _pushNotificationService.HandlePendingNavigationAsync();
        }

        private void SetBusy(bool busy)
        {
            LoginButton.IsEnabled = !busy;
            LoadingIndicator.IsRunning = busy;
            LoadingIndicator.IsVisible = busy;
        }
    }
}
