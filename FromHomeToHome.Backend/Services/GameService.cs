using Microsoft.Data.Sqlite;
using FromHomeToHome.Core.DTOs;

namespace FromHomeToHome.Backend.Services;

// ממשק לשירות המשחק
public interface IGameService
{
    Task<GuessResultDto> SubmitGuessAsync(SubmitGuessDto guessDto);
}

// שירות שמחשב מרחק וניקוד ושומר את תוצאת הניחוש במסד הנתונים
public class GameService : IGameService
{
    private readonly string _connectionString;
    private readonly ILogger<GameService> _logger;

    public GameService(IConfiguration configuration, ILogger<GameService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        _logger = logger;
    }

    public async Task<GuessResultDto> SubmitGuessAsync(SubmitGuessDto guessDto)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        // הפעלת בדיקת מפתחות זרים ב-SQLite
        using (var pragmaCommand = connection.CreateCommand())
        {
            pragmaCommand.CommandText = "PRAGMA foreign_keys = ON;";
            await pragmaCommand.ExecuteNonQueryAsync();
        }

        // שליפת הנתונים האמיתיים של המיקום מהשרת בלבד
        var location = await GetLocationDataAsync(connection, guessDto.LocationId);
        if (location == null)
        {
            _logger.LogWarning("Location not found for LocationId={LocationId}", guessDto.LocationId);
            throw new KeyNotFoundException("המיקום המבוקש לא נמצא.");
        }

        // חישוב המרחק בקילומטרים והניקוד לפי קנה המידה של השלב
        double distanceKm = CalculateDistanceKm(
            guessDto.GuessedLat,
            guessDto.GuessedLng,
            location.Latitude,
            location.Longitude);

        double scaleKm = GetScoreScaleKm(location.LevelId);
        int scoreEarned = CalculateScore(distanceKm, location.MaxScore, scaleKm);
        double roundedDistanceKm = Math.Round(distanceKm, 2);

        int updatedTotalScore;

        // שמירת הסיבוב ועדכון הניקוד הכולל באותה טרנזקציה
        using var transaction = connection.BeginTransaction();
        try
        {
            await InsertGameSessionAsync(connection, transaction, guessDto, roundedDistanceKm, scoreEarned);
            updatedTotalScore = await AddScoreToUserAsync(connection, transaction, guessDto.UserId, scoreEarned);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        _logger.LogInformation(
            "Guess saved: UserId={UserId}, LocationId={LocationId}, DistanceKm={DistanceKm}, ScoreEarned={ScoreEarned}",
            guessDto.UserId, guessDto.LocationId, roundedDistanceKm, scoreEarned);

        // החזרת התוצאה והקואורדינטות האמיתיות רק לאחר שליחת הניחוש
        return new GuessResultDto
        {
            DistanceKm = roundedDistanceKm,
            ScoreEarned = scoreEarned,
            TotalScore = updatedTotalScore,
            TrueLatitude = location.Latitude,
            TrueLongitude = location.Longitude,
            InfoStory = location.DescriptionHe
        };
    }

    // שליפת פרטי המיקום הנחוצים לחישוב הניחוש
    private static async Task<LocationData?> GetLocationDataAsync(SqliteConnection connection, int locationId)
    {
        const string sql = @"
            SELECT LevelId, Latitude, Longitude, MaxScore, DescriptionHe
            FROM Locations
            WHERE Id = @LocationId
            LIMIT 1;";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@LocationId", locationId);

        using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        int descriptionOrdinal = reader.GetOrdinal("DescriptionHe");

        return new LocationData(
            LevelId: reader.GetInt32(reader.GetOrdinal("LevelId")),
            Latitude: reader.GetDouble(reader.GetOrdinal("Latitude")),
            Longitude: reader.GetDouble(reader.GetOrdinal("Longitude")),
            MaxScore: reader.GetInt32(reader.GetOrdinal("MaxScore")),
            DescriptionHe: reader.IsDBNull(descriptionOrdinal) ? string.Empty : reader.GetString(descriptionOrdinal)
        );
    }

    // הוספת שורה חדשה לטבלת GameSessions
    private static async Task InsertGameSessionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        SubmitGuessDto guessDto,
        double distanceKm,
        int scoreEarned)
    {
        const string sql = @"
            INSERT INTO GameSessions (UserId, LocationId, GuessedLat, GuessedLng, DistanceKm, ScoreEarned, PlayedAt)
            VALUES (@UserId, @LocationId, @GuessedLat, @GuessedLng, @DistanceKm, @ScoreEarned, @PlayedAt);";

        using var command = new SqliteCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@UserId", guessDto.UserId);
        command.Parameters.AddWithValue("@LocationId", guessDto.LocationId);
        command.Parameters.AddWithValue("@GuessedLat", guessDto.GuessedLat);
        command.Parameters.AddWithValue("@GuessedLng", guessDto.GuessedLng);
        command.Parameters.AddWithValue("@DistanceKm", distanceKm);
        command.Parameters.AddWithValue("@ScoreEarned", scoreEarned);
        command.Parameters.AddWithValue("@PlayedAt", DateTime.UtcNow.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }

    // הוספת הניקוד למשתמש והחזרת הניקוד הכולל המעודכן
    private static async Task<int> AddScoreToUserAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int userId,
        int scoreEarned)
    {
        const string updateSql = @"
            UPDATE Users
            SET TotalScore = TotalScore + @ScoreEarned
            WHERE Id = @UserId;";

        using (var updateCommand = new SqliteCommand(updateSql, connection, transaction))
        {
            updateCommand.Parameters.AddWithValue("@ScoreEarned", scoreEarned);
            updateCommand.Parameters.AddWithValue("@UserId", userId);

            int rowsAffected = await updateCommand.ExecuteNonQueryAsync();
            if (rowsAffected == 0)
            {
                throw new KeyNotFoundException("המשתמש לא נמצא.");
            }
        }

        const string selectSql = "SELECT TotalScore FROM Users WHERE Id = @UserId LIMIT 1;";
        using var selectCommand = new SqliteCommand(selectSql, connection, transaction);
        selectCommand.Parameters.AddWithValue("@UserId", userId);

        var result = await selectCommand.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    // בחירת קנה מידה לניקוד לפי מספר השלב (מדינה)
    private static double GetScoreScaleKm(int levelId)
    {
        return levelId switch
        {
            1 => 30.0,  // ישראל
            2 => 80.0,  // יוון
            _ => 100.0  // ברירת מחדל לשלבים עתידיים
        };
    }

    // חישוב ניקוד לפי המרחק והגבלת מקסימום
    private static int CalculateScore(double distanceKm, int maxScore, double scaleKm)
    {
        // אם הניחוש קרוב מאוד (פחות מ-100 מטר) מעניקים ניקוד מלא
        if (distanceKm < 0.1)
        {
            return maxScore;
        }

        double rawScore = maxScore * Math.Exp(-distanceKm / scaleKm);
        return (int)Math.Round(rawScore);
    }

    // חישוב מרחק בין שתי נקודות על כדור הארץ בקילומטרים (נוסחת Haversine)
    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371.0;

        double dLat = DegreesToRadians(lat2 - lat1);
        double dLon = DegreesToRadians(lon2 - lon1);

        double radLat1 = DegreesToRadians(lat1);
        double radLat2 = DegreesToRadians(lat2);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                   + Math.Cos(radLat1) * Math.Cos(radLat2)
                   * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        // הגנה מפני שגיאת עיגול שגורמת לערך גדול מ-1
        a = Math.Min(1.0, Math.Max(0.0, a));

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusKm * c;
    }

    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    // מבנה פנימי פשוט להחזקת נתוני המיקום שנשלפו מהמסד
    private sealed record LocationData(
        int LevelId,
        double Latitude,
        double Longitude,
        int MaxScore,
        string DescriptionHe);
}