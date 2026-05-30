using Microsoft.AspNetCore.Http;

namespace AllergySafeAPI.DTOs
{
    public class AnalyzeImageDto
    {
        public IFormFile Image { get; set; }
    }
}