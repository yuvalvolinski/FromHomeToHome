using System;

namespace FromHomeToHome.Core.Models
{
    // ייצוג של סיבוב משחק (ניחוש) שנשמר במסד הנתונים
    public class GameSession
    {
        public int Id { get; set; }                           // מזהה הסיבוב
        public int UserId { get; set; }                       // מזהה המשתמש
        public int LocationId { get; set; }                   // מזהה המיקום
        public double GuessedLat { get; set; }                // קו רוחב שניחש השחקן
        public double GuessedLng { get; set; }                // קו אורך שניחש השחקן
        public double DistanceKm { get; set; }                // המרחק בקילומטרים שחושב בשרת
        public int ScoreEarned { get; set; }                  // הניקוד שהושג בסיבוב
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow; // תאריך ושעת הניחוש
    }
}