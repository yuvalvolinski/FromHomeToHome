using System.Net;
using System.Net.Http.Json;
using FromHomeToHome.Core.DTOs;
using FromHomeToHome.Mobile.Config;

namespace FromHomeToHome.Mobile.Services;

public interface IPlaceImageService
{
    Task<RandomPlaceImageDto?> GetRandomImageAsync(int userId, int levelId);
}

public class PlaceImageService : IPlaceImageService
{
    private readonly HttpClient _httpClient;

    public PlaceImageService()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        _httpClient = new HttpClient(handler);
    }

    public async Task<RandomPlaceImageDto?> GetRandomImageAsync(int userId, int levelId)
    {
        // העברת מזהה המשתמש והשלב כדי לקבל רק מיקום שעוד לא שוחק
        string url = $"{ApiConfig.RandomPlaceImageEndpoint}?userId={userId}&levelId={levelId}";
        var response = await _httpClient.GetAsync(url);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            string message = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(message)
                    ? "לא נותרו מיקומים חדשים לשחק בשלב זה."
                    : message);
        }

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var image = await response.Content.ReadFromJsonAsync<RandomPlaceImageDto>();
        if (image == null || string.IsNullOrWhiteSpace(image.ImageUrl))
        {
            return null;
        }

        image.ImageUrl = $"{ApiConfig.BaseUrl}{image.ImageUrl}"; // הוספת כתובת בסיס ל-URL של התמונה

        return image;
    }
}