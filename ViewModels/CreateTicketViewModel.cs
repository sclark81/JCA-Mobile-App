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
    /// Everyone gets the fields on the web Submit page (campus, room, category, optional due date,
    /// details, photo). Maintenance staff, Network Admins and Directors can also set the priority.
    /// </summary>
    public partial class CreateTicketViewModel : ObservableObject
    {
        private readonly MaintenanceService _service;
        private readonly AuthService _authService;

        [ObservableProperty]
        private string details = string.Empty;

        [ObservableProperty]
        private string room = string.Empty;

        [ObservableProperty]
        private Campus selectedCampus = Campus.Main;

        [ObservableProperty]
        private MaintenanceCategory selectedCategory = MaintenanceCategory.Other;

        [ObservableProperty]
        private TicketPriority selectedPriority = TicketPriority.Low;

        [ObservableProperty]
        private bool hasDueDate;

        [ObservableProperty]
        private DateTime dueDate = DateTime.Today.AddDays(7);

        [ObservableProperty]
        private string? imagePath;

        [ObservableProperty]
        private string previewImage = "placeholder_image.png";

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private bool isMaintenanceStaff;

        public List<Campus> CampusOptions { get; } = Enum.GetValues(typeof(Campus)).Cast<Campus>().ToList();
        public List<MaintenanceCategory> CategoryOptions { get; } = Enum.GetValues(typeof(MaintenanceCategory)).Cast<MaintenanceCategory>().ToList();
        public List<TicketPriority> PriorityOptions { get; } = Enum.GetValues(typeof(TicketPriority)).Cast<TicketPriority>().ToList();

        public CreateTicketViewModel(MaintenanceService service, AuthService authService)
        {
            _service = service;
            _authService = authService;
            Task _ = LoadRoleAsync();
        }

        private async Task LoadRoleAsync()
        {
            IsMaintenanceStaff = await _authService.IsMaintenanceStaffAsync();
        }

        [RelayCommand]
        public async Task TakePhotoAsync()
        {
            FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo != null)
            {
                IsBusy = true;
                string? serverPath = await _service.UploadImageAsync(photo);
                if (serverPath != null)
                {
                    ImagePath = serverPath;
                    PreviewImage = $"https://tools.jcadm.org{serverPath}";
                }
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task SaveTicketAsync()
        {
            if (string.IsNullOrWhiteSpace(Details) || string.IsNullOrWhiteSpace(Room))
            {
                await Shell.Current.DisplayAlertAsync("Validation", "Please provide both details and a room/location.", "OK");
                return;
            }

            IsBusy = true;

            // The server replaces the submitter with the signed-in user from the token,
            // but the fields are [Required] on the server model, so they can't be empty.
            string email = await _authService.GetUserEmailAsync();
            string name = await _authService.GetUserNameAsync();

            MaintenanceTicket newTicket = new MaintenanceTicket
            {
                Details = Details,
                Room = Room,
                Campus = SelectedCampus,
                Category = SelectedCategory,
                Priority = IsMaintenanceStaff ? SelectedPriority : TicketPriority.Low,
                DueDate = HasDueDate ? DueDate : null,
                ImagePath = ImagePath,
                SubmittedBy = string.IsNullOrEmpty(name) ? "Mobile App" : name,
                SubmittedEmail = string.IsNullOrEmpty(email) ? "unknown" : email,
                DateSubmitted = DateTime.Now,
                Status = TicketStatus.Open
            };

            bool success = await _service.CreateTicketAsync(newTicket);
            IsBusy = false;

            if (success)
            {
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await Shell.Current.DisplayAlertAsync("Error", "Failed to create ticket.", "OK");
            }
        }

        [RelayCommand]
        public async Task CancelAsync()
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
