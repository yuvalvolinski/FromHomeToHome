namespace FromHomeToHome.Core.DTOs
{
    // תוצאה שמוחזרת מהשרת לאחר חישוב המרחק והניקוד
    public class GuessResultDto
    {
        public double DistanceKm { get; set; }      // המרחק בקילומטרים בין הניחוש למיקום האמיתי
        public int ScoreEarned { get; set; }        // הניקוד שהשחקן הרוויח בסיבוב
        public int TotalScore { get; set; }         // הניקוד הכולל המעודכן של השחקן

        // קואורדינטות אמיתיות (נשלחות רק לאחר בדיקת הניחוש)
        public double TrueLatitude { get; set; }
        public double TrueLongitude { get; set; }

        public string InfoStory { get; set; } = string.Empty; // טקסט מידע שמוצג לשחקן לאחר הניחוש

    }
}