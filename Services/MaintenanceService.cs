using Newtonsoft.Json;
using JCA.Mobile.Models;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net.Http;
using System;
using Microsoft.Maui.Storage;

namespace JCA.Mobile.Services
{
    public class MaintenanceService
    {
        private readonly HttpClient _httpClient;
        private static string BaseUrl => $"{ApiConfig.BaseUrl}/api/mobile/maintenance";

        public MaintenanceService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Same filters as the web Admin/Maintenance page. The server limits campus and sort to
        /// Maintenance staff / Network Admins and only returns other users' own tickets.
        /// </summary>
        /// <param name="campus">Null for all campuses.</param>
        /// <param name="showCompleted">False hides completed and cancelled tickets.</param>
        /// <param name="sortBy">"priority", "duedate" or "category".</param>
        public async Task<List<MaintenanceTicket>> GetTicketsAsync(Campus? campus = null, bool showCompleted = false, string sortBy = "priority")
        {
            try
            {
                string query = $"?showCompleted={showCompleted.ToString().ToLowerInvariant()}&sortBy={Uri.EscapeDataString(sortBy)}";
                if (campus.HasValue)
                {
                    query += $"&campus={(int)campus.Value}";
                }

                HttpResponseMessage response = await _httpClient.GetAsync(BaseUrl + query);
                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<MaintenanceTicket>>(content) ?? new List<MaintenanceTicket>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
            }
            return new List<MaintenanceTicket>();
        }

        public async Task<MaintenanceTicket?> GetTicketByIdAsync(int id)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"{BaseUrl}/{id}");
                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<MaintenanceTicket>(content);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
            }
            return null;
        }

        public async Task<bool> UpdateTicketAsync(MaintenanceTicket ticket)
        {
            try
            {
                string json = JsonConvert.SerializeObject(ticket);
                StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PutAsync(BaseUrl, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> CreateTicketAsync(MaintenanceTicket ticket)
        {
            try
            {
                string json = JsonConvert.SerializeObject(ticket);
                StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PostAsync(BaseUrl, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
                return false;
            }
        }

        public async Task<string?> UploadImageAsync(FileResult file)
        {
            try
            {
                using (Stream stream = await file.OpenReadAsync())
                {
                    MultipartFormDataContent content = new MultipartFormDataContent();
                    StreamContent imageContent = new StreamContent(stream);
                    imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
                    content.Add(imageContent, "file", file.FileName);

                    HttpResponseMessage response = await _httpClient.PostAsync($"{BaseUrl}/upload-image", content);
                    if (response.IsSuccessStatusCode)
                    {
                        string responseString = await response.Content.ReadAsStringAsync();
                        dynamic? result = JsonConvert.DeserializeObject<dynamic>(responseString);
                        return (string?)result?.ImagePath;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Upload Error: {ex.Message}");
            }
            return null;
        }
    }
}
