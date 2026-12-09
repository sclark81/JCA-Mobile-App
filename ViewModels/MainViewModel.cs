using System.Collections.ObjectModel;
using System.Windows.Input;
using JCA.Mobile.Models;
using JCA.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace JCA.Mobile.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AnnouncementService _announcementService;
    private readonly AuthService _authService;

    [ObservableProperty]
    private ObservableCollection<Announcement> announcements = new();

    [ObservableProperty]
    private bool isRefreshing;

    public ICommand RefreshCommand { get; }
    public ICommand DismissCommand { get; }
    public ICommand SignOutCommand { get; }

    public MainViewModel(AnnouncementService announcementService, AuthService authService)
    {
        _announcementService = announcementService;
        _authService = authService;
        SignOutCommand = new AsyncRelayCommand(SignOutAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAnnouncementsAsync);
        DismissCommand = new RelayCommand<int>(OnDismiss);
        _ = LoadAnnouncementsAsync();
    }

    private async Task LoadAnnouncementsAsync()
    {
        IsRefreshing = true;
        
        List<Announcement> data = await _announcementService.GetAnnouncementsAsync();
        
        MainThread.BeginInvokeOnMainThread(() => {
            Announcements.Clear();
            foreach (Announcement item in data)
            {
                Announcements.Add(item);
            }
        });

        IsRefreshing = false;
    }

    private async Task SignOutAsync()
    {
        bool confirm = await Shell.Current.DisplayAlertAsync("Sign out", "Sign out of JCA Mobile? You won't get notifications until you sign in again.", "Sign out", "Cancel");
        if (!confirm) return;

        // Also removes this device's push registration on the server.
        await _authService.LogoutAsync();
        await Shell.Current.GoToAsync("//LoginPage");
    }

    private void OnDismiss(int id)
    {
        Announcement? item = Announcements.FirstOrDefault(n => n.Id == id);
        if (item != null)
        {
            Announcements.Remove(item);
        }
    }
}
