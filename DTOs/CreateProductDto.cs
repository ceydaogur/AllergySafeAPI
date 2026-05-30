namespace AllergySafeAPI.DTOs
{
    public class CreateProductDto
    {
        public string ProductName { get; set; } = string.Empty;

        public string ImagePath { get; set; } = string.Empty;

        public string ExtractedText { get; set; } = string.Empty;

        public string IngredientList { get; set; } = string.Empty;
    }
}
