using System.Net.Http.Json;
using FromHomeToHome.Core.DTOs;
using FromHomeToHome.Mobile.Config;

namespace FromHomeToHome.Mobile.Services;

// ממשק לשירות המשחק בצד הלקוח
public interface IGameService
{
    Task<GuessResultDto?> SubmitGuessAsync(SubmitGuessDto guessDto);
}

// שירות ששולח את הניחוש של השחקן לשרת ומקבל את התוצאה
public class GameService : IGameService
{
    private readonly HttpClient _httpClient;

    public GameService()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        _httpClient = new HttpClient(handler);
    }

    public async Task<GuessResultDto?> SubmitGuessAsync(SubmitGuessDto guessDto)
    {
        var response = await _httpClient.PostAsJsonAsync(ApiConfig.SubmitGuessEndpoint, guessDto);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        // המרת תשובת השרת למודל תוצאת הניחוש
        return await response.Content.ReadFromJsonAsync<GuessResultDto>();
    }
}