using Microsoft.Data.Sqlite;
using FromHomeToHome.Core.DTOs;

namespace FromHomeToHome.Backend.Services;

public interface IPlaceImageService
{
    Task<RandomPlaceImageDto?> GetRandomImageAsync(int userId, int levelId);
    Task<string> GetImagePathAsync(int locationId);
}

public class PlaceImageService : IPlaceImageService
{
    private readonly string _connectionString;
    private readonly string _placesDirectory;
    private readonly ILogger<PlaceImageService> _logger;

    public PlaceImageService(IConfiguration configuration, IWebHostEnvironment environment, ILogger<PlaceImageService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        _placesDirectory = Path.Combine(environment.ContentRootPath, "Places");
        _logger = logger;
    }

    public async Task<RandomPlaceImageDto?> GetRandomImageAsync(int userId, int levelId) // שליפת תמונה אקראית שלא שוחקה עדיין בשלב המבוקש
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        // סינון לפי שלב והוצאת מיקומים שכבר מופיעים ב-GameSessions עבור המשתמש
        const string sql = @"
            SELECT l.Id
            FROM Locations l
            WHERE l.LevelId = @LevelId
              AND NOT EXISTS (
                  SELECT 1
                  FROM GameSessions gs
                  WHERE gs.UserId = @UserId
                    AND gs.LocationId = l.Id
              )
            ORDER BY RANDOM()
            LIMIT 1;";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@LevelId", levelId);
        command.Parameters.AddWithValue("@UserId", userId);

        var result = await command.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
        {
            _logger.LogInformation("לא נותרו מיקומים חדשים עבור UserId={UserId} בשלב LevelId={LevelId}.", userId, levelId);
            return null;
        }

        var locationId = Convert.ToInt32(result);

        return new RandomPlaceImageDto
        {
            LocationId = locationId,
            LevelId = levelId,
            ImageUrl = $"/api/place-images/file/{locationId}",
            Description = "תמונה אקראית מוכנה למסך המשחק."
        };
    }

    public async Task<string> GetImagePathAsync(int locationId) // שליפת שם התמונה
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        const string sql = "SELECT FileName FROM Locations WHERE Id = @Id LIMIT 1;";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", locationId);

        var fileName = (await command.ExecuteScalarAsync())?.ToString();
        if (string.IsNullOrWhiteSpace(fileName))
        {
            _logger.LogWarning("לא נמצא מיקום עם מזהה {LocationId}.", locationId);
            throw new FileNotFoundException("המיקום המבוקש לא נמצא.");
        }

        var fullPath = Path.Combine(_placesDirectory, fileName);
        if (!File.Exists(fullPath))
        {
            _logger.LogWarning("קובץ התמונה לא נמצא בדיסק: {ImagePath}", fullPath);
            throw new FileNotFoundException("קובץ התמונה המבוקש לא נמצא.");
        }

        return fullPath;
    }
}