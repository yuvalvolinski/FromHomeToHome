namespace FromHomeToHome.Core.DTOs
{
    public class RandomPlaceImageDto
    {
        public int LocationId { get; set; }
        public int LevelId { get; set; }                      // מזהה השלב שאליו שייך המיקום
        public string ImageUrl { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}