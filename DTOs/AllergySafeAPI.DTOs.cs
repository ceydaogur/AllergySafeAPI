using Microsoft.AspNetCore.Http;

namespace AllergySafeAPI.DTOs
{
    public class UploadProductFormDto
    {
        public string ProductName { get; set; } = string.Empty;

        public IFormFile? Image { get; set; }
    }
}