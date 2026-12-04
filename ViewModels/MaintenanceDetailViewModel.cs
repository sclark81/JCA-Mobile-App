using JCA.Mobile.Models;
using JCA.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;
using Microsoft.Maui.Media;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace JCA.Mobile.ViewModels
{
    /// <summary>
    /// Submitters can edit the fields on the web Submit page (campus, room, category, due date,
    /// details, photo) on their own tickets. Maintenance staff, Network Admins and Directors can
    /// also change status, priority and the internal notes. The server enforces the same split.
    /// </summary>
    [QueryProperty(nameof(TicketId), "id")]
    public partial class MaintenanceDetailViewModel : ObservableObject
    {
        private readonly MaintenanceService _service;
        private readonly AuthService _authService;

        [ObservableProperty]
        private int ticketId;

        [ObservableProperty]
        private MaintenanceTicket? ticket;

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private bool isMaintenanceStaff;

        // Submit-page fields
        [ObservableProperty]
        private Campus selectedCampus;

        [ObservableProperty]
        private string room = string.Empty;

        [ObservableProperty]
        private MaintenanceCategory selectedCategory;

        [ObservableProperty]
        private string details = string.Empty;

        [ObservableProperty]
        private bool hasDueDate;

        [ObservableProperty]
        private DateTime dueDate = DateTime.Today.AddDays(7);

        [ObservableProperty]
        private string? selectedImagePath;

        // Maintenance staff fields
        [ObservableProperty]
        private TicketStatus selectedStatus;

        [ObservableProperty]
        private TicketPriority selectedPriority;

        [ObservableProperty]
        private string? adminNotes;

        public List<Campus> CampusOptions { get; } = Enum.GetValues(typeof(Campus)).Cast<Campus>().ToList();
        public List<MaintenanceCategory> CategoryOptions { get; } = Enum.GetValues(typeof(MaintenanceCategory)).Cast<MaintenanceCategory>().ToList();
        public List<TicketStatus> StatusOptions { get; } = Enum.GetValues(typeof(TicketStatus)).Cast<TicketStatus>().ToList();
        public List<TicketPriority> PriorityOptions { get; } = Enum.GetValues(typeof(TicketPriority)).Cast<TicketPriority>().ToList();

        public MaintenanceDetailViewModel(MaintenanceService service, AuthService authService)
        {
            _service = service;
            _authService = authService;
        }

        partial void OnTicketIdChanged(int value)
        {
            Task _ = LoadTicketAsync(value);
        }

        private async Task LoadTicketAsync(int id)
        {
            IsBusy = true;
            IsMaintenanceStaff = await _authService.IsMaintenanceStaffAsync();
            Ticket = await _service.GetTicketByIdAsync(id);
            if (Ticket != null)
            {
                SelectedCampus = Ticket.Campus;
                Room = Ticket.Room;
                SelectedCategory = Ticket.Category;
                Details = Ticket.Details;
                HasDueDate = Ticket.DueDate.HasValue;
                DueDate = Ticket.DueDate ?? DateTime.Today.AddDays(7);
                SelectedImagePath = Ticket.FullImagePath;

                SelectedStatus = Ticket.Status;
                SelectedPriority = Ticket.Priority;
                AdminNotes = Ticket.Notes;
            }
            IsBusy = false;
        }

        [RelayCommand]
        public async Task TakePhotoAsync()
        {
            FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo != null)
            {
                IsBusy = true;
                string? serverPath = await _service.UploadImageAsync(photo);
                if (serverPath != null && Ticket != null)
                {
                    Ticket.ImagePath = serverPath;
                    SelectedImagePath = Ticket.FullImagePath;
                }
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task SaveChangesAsync()
        {
            if (Ticket == null) return;

            if (string.IsNullOrWhiteSpace(Details) || string.IsNullOrWhiteSpace(Room))
            {
                await Shell.Current.DisplayAlertAsync("Validation", "Please provide both details and a room/location.", "OK");
                return;
            }

            IsBusy = true;
            Ticket.Campus = SelectedCampus;
            Ticket.Room = Room;
            Ticket.Category = SelectedCategory;
            Ticket.Details = Details;
            Ticket.DueDate = HasDueDate ? DueDate : null;

            if (IsMaintenanceStaff)
            {
                Ticket.Status = SelectedStatus;
                Ticket.Priority = SelectedPriority;
                Ticket.Notes = AdminNotes;
            }

            bool success = await _service.UpdateTicketAsync(Ticket);
            IsBusy = false;

            if (success)
            {
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await Shell.Current.DisplayAlertAsync("Error", "Failed to update ticket.", "OK");
            }
        }
    }
}
