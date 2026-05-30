namespace AllergySafeAPI.DTOs
{
    public class ProductDetailDto
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ExtractedText { get; set; } = string.Empty;

        public bool IsSafe { get; set; }

        public string RiskNote { get; set; } = string.Empty;

        public DateTime AnalyzedAt { get; set; }
    }
}