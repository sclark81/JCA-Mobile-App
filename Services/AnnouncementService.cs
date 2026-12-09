using Newtonsoft.Json;
using JCA.Mobile.Models;

namespace JCA.Mobile.Services;

public class AnnouncementService
{
    private readonly HttpClient _httpClient;
    private AuthService _authentication;
    private static string BaseUrl => $"{ApiConfig.BaseUrl}/api/mobile/announcement";

    public AnnouncementService(HttpClient httpClient, AuthService authentication)
    {
        _httpClient = httpClient;
        _authentication = authentication;
    }

    public async Task<List<Announcement>> GetAnnouncementsAsync()
    {
        try 
        {

            HttpResponseMessage response = await _httpClient.GetAsync(BaseUrl);
            if (response.IsSuccessStatusCode)
            {
                string content = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<Announcement>>(content) ?? new List<Announcement>();
            }
        }
        catch (Exception ex)
        {
            // Log error here
            System.Diagnostics.Debug.WriteLine($"API Error: {ex.Message}");
        }
        
        return new List<Announcement>();
    }
}
