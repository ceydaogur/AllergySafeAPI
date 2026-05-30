namespace AllergySafeAPI.DTOs
{
    public class ProductAnalysisResultDto
    {
        public bool IsSafe { get; set; }

        public string RiskNote { get; set; } = string.Empty;

        public DateTime AnalyzedAt { get; set; }
    }
}