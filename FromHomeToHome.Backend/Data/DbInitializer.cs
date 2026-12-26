using Microsoft.Data.Sqlite;

namespace FromHomeToHome.Backend.Data;

// מחלקה שאחראית על יצירת הטבלאות בבסיס הנתונים אם הן עדיין לא קיימות
public class DbInitializer
{
    private readonly string _connectionString;
    private readonly ILogger<DbInitializer> _logger;

    public DbInitializer(IConfiguration configuration, ILogger<DbInitializer> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        _logger = logger;
    }

    public async Task InitializeDatabaseAsync()
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            // הפעלת בדיקת מפתחות זרים ב-SQLite
            using var pragmaCommand = connection.CreateCommand();
            pragmaCommand.CommandText = "PRAGMA foreign_keys = ON;";
            await pragmaCommand.ExecuteNonQueryAsync();

            // יצירת טבלת המשתמשים
            await ExecuteNonQueryAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT NOT NULL UNIQUE,
                    Email TEXT NOT NULL UNIQUE,
                    PasswordHash TEXT NOT NULL,
                    CurrentLevel INTEGER NOT NULL DEFAULT 1,
                    TotalScore INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    CONSTRAINT CheckCurrentLevel CHECK (CurrentLevel >= 1)
                );");

            // יצירת טבלת השלבים כולל הגדרות מפה וקנה מידה לניקוד
            await ExecuteNonQueryAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Levels (
                    LevelId INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    Description TEXT NOT NULL,
                    OrderIndex INTEGER NOT NULL UNIQUE,
                    RequiredScoreToUnlock INTEGER NOT NULL DEFAULT 0,
                    ScoreScaleKm REAL NOT NULL DEFAULT 30.0,
                    MapLatitude REAL NOT NULL DEFAULT 31.5,
                    MapLongitude REAL NOT NULL DEFAULT 34.9,
                    MapRadiusKilometers REAL NOT NULL DEFAULT 180.0,
                    CONSTRAINT CheckScoreScaleKm CHECK (ScoreScaleKm > 0),
                    CONSTRAINT CheckMapLatitude CHECK (MapLatitude BETWEEN -90 AND 90),
                    CONSTRAINT CheckMapLongitude CHECK (MapLongitude BETWEEN -180 AND 180),
                    CONSTRAINT CheckMapRadiusKm CHECK (MapRadiusKilometers > 0)
                );");

            // יצירת טבלת המיקומים ואינדקס לפי שלב
            await ExecuteNonQueryAsync(connection, @"
                CREATE TABLE IF NOT EXISTS Locations (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    LevelId INTEGER NOT NULL DEFAULT 1,
                    MapillaryId TEXT NOT NULL UNIQUE,
                    FileName TEXT NOT NULL UNIQUE,
                    Place TEXT NOT NULL,
                    Latitude REAL NOT NULL,
                    Longitude REAL NOT NULL,
                    IsPano INTEGER NOT NULL DEFAULT 0,
                    MaxScore INTEGER NOT NULL DEFAULT 5000,
                    Author TEXT,
                    License TEXT NOT NULL,
                    Source TEXT NOT NULL,
                    DescriptionHe TEXT,
                    CONSTRAINT CheckLatitude CHECK (Latitude BETWEEN -90 AND 90),
                    CONSTRAINT CheckLongitude CHECK (Longitude BETWEEN -180 AND 180),
                    CONSTRAINT CheckIsPano CHECK (IsPano IN (0, 1)),
                    CONSTRAINT FK_Locations_Levels FOREIGN KEY (LevelId) REFERENCES Levels(LevelId) ON DELETE CASCADE
                );


                CREATE INDEX IF NOT EXISTS IX_Locations_LevelId ON Locations(LevelId);");
            // יצירת טבלת סיבובי המשחק ואינדקס לפי משתמש
            await ExecuteNonQueryAsync(connection, @"
                CREATE TABLE IF NOT EXISTS GameSessions (
                    SessionId INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    LocationId INTEGER NOT NULL,
                    GuessedLat REAL NOT NULL,
                    GuessedLng REAL NOT NULL,
                    DistanceKm REAL NOT NULL,
                    ScoreEarned INTEGER NOT NULL,
                    PlayedAt TEXT NOT NULL,
                    CONSTRAINT CheckGuessedLat CHECK (GuessedLat BETWEEN -90 AND 90),
                    CONSTRAINT CheckGuessedLng CHECK (GuessedLng BETWEEN -180 AND 180),
                    CONSTRAINT CheckDistanceKm CHECK (DistanceKm >= 0),
                    CONSTRAINT CheckScoreEarned CHECK (ScoreEarned >= 0),
                    CONSTRAINT FK_GameSessions_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
                    CONSTRAINT FK_GameSessions_Locations FOREIGN KEY (LocationId) REFERENCES Locations(Id) ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS IX_GameSessions_UserId ON GameSessions(UserId);");

            _logger.LogInformation("Database initialized successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing database");
            throw;
        }
    }

    // פעולת עזר להרצת פקודת SQL שלא מחזירה נתונים
    private static async Task ExecuteNonQueryAsync(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}