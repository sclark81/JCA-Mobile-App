using System.Collections.ObjectModel;
using JCA.Mobile.Models;
using JCA.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JCA.Mobile.Views;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JCA.Mobile.ViewModels
{
    /// <summary>A choice in the campus filter. Campus is null for "All Campuses".</summary>
    public record CampusFilterOption(string Label, Campus? Campus);

    /// <summary>A choice in the sort picker. Value is what the server's sortBy expects.</summary>
    public record SortOption(string Label, string Value);

    /// <summary>
    /// Ticket list. Like the web Admin/Maintenance page, completed and cancelled tickets are hidden
    /// until "Show completed" is turned on. Maintenance staff also get campus and sort filters.
    /// </summary>
    public partial class MaintenanceViewModel : ObservableObject
    {
        private readonly MaintenanceService _service;
        private readonly AuthService _authService;

        [ObservableProperty]
        private ObservableCollection<MaintenanceTicket> tickets = new ObservableCollection<MaintenanceTicket>();

        [ObservableProperty]
        private bool isRefreshing;

        [ObservableProperty]
        private bool isMaintenanceStaff;

        [ObservableProperty]
        private bool showCompleted;

        [ObservableProperty]
        private CampusFilterOption selectedCampus;

        [ObservableProperty]
        private SortOption selectedSort;

        [ObservableProperty]
        private string emptyMessage = "No open tickets";

        public List<CampusFilterOption> CampusOptions { get; } = new List<CampusFilterOption>
        {
            new CampusFilterOption("All Campuses", null),
            new CampusFilterOption("Main", Campus.Main),
            new CampusFilterOption("West", Campus.West),
            new CampusFilterOption("South", Campus.South)
        };

        public List<SortOption> SortOptions { get; } = new List<SortOption>
        {
            new SortOption("Priority (High to Low)", "priority"),
            new SortOption("Due Date (Earliest First)", "duedate"),
            new SortOption("Ticket Type (Category)", "category")
        };

        public MaintenanceViewModel(MaintenanceService service, AuthService authService)
        {
            _service = service;
            _authService = authService;
            selectedCampus = CampusOptions[0];
            selectedSort = SortOptions[0];
            // Tickets load when the page appears (see MaintenancePage.OnAppearing).
        }

        partial void OnShowCompletedChanged(bool value) => ReloadForFilterChange();
        partial void OnSelectedCampusChanged(CampusFilterOption value) => ReloadForFilterChange();
        partial void OnSelectedSortChanged(SortOption value) => ReloadForFilterChange();

        private void ReloadForFilterChange()
        {
            Task _ = LoadTicketsAsync();
        }

        // Bumped on every load so a slow, older request can't overwrite a newer one's results.
        private int _loadVersion;

        [RelayCommand(AllowConcurrentExecutions = true)]
        public async Task LoadTicketsAsync()
        {
            int version = ++_loadVersion;
            IsRefreshing = true;
            IsMaintenanceStaff = await _authService.IsMaintenanceStaffAsync();

            // Non-staff only choose whether to see completed tickets; the server ignores the rest for them.
            Campus? campus = IsMaintenanceStaff ? SelectedCampus?.Campus : null;
            string sortBy = IsMaintenanceStaff ? SelectedSort?.Value ?? "priority" : "priority";

            List<MaintenanceTicket> data = await _service.GetTicketsAsync(campus, ShowCompleted, sortBy);
            if (version != _loadVersion) return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Tickets.Clear();
                foreach (MaintenanceTicket ticket in data)
                {
                    Tickets.Add(ticket);
                }
                EmptyMessage = ShowCompleted ? "No tickets" : "No open tickets";
            });

            IsRefreshing = false;
        }

        [RelayCommand]
        public async Task GoToDetailsAsync(MaintenanceTicket ticket)
        {
            if (ticket == null) return;

            await Shell.Current.GoToAsync($"{nameof(MaintenanceDetailPage)}?id={ticket.Id}");
        }

        [RelayCommand]
        public async Task GoToCreateTicketAsync()
        {
            await Shell.Current.GoToAsync(nameof(CreateTicketPage));
        }
    }
}
