namespace AllergySafeAPI.Models
{
    public class Product
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ImagePath { get; set; } = string.Empty;

        public string ExtractedText { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public User User { get; set; }
    }
}