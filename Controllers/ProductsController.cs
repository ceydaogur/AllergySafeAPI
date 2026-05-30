using AllergySafeAPI.Data;
using AllergySafeAPI.DTOs;
using AllergySafeAPI.OCR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace AllergySafeAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly OcrService _ocrService;

        public ProductsController(AppDbContext context, OcrService ocrService)
        {
            _context = context;
            _ocrService = ocrService;
        }

        [Authorize]
        [HttpPost("analyze")]
        public IActionResult AnalyzeProduct(CreateProductDto dto)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdValue);

            _context.Database.ExecuteSqlRaw(
                "EXEC sp_CreateProductAndAnalyze @UserId, @ProductName, @ImagePath, @ExtractedText, @IngredientList",
                new SqlParameter("@UserId", userId),
                new SqlParameter("@ProductName", dto.ProductName),
                new SqlParameter("@ImagePath", dto.ImagePath),
                new SqlParameter("@ExtractedText", dto.ExtractedText),
                new SqlParameter("@IngredientList", dto.IngredientList)
            );

            return Ok("Product analyzed successfully.");
        }

        [HttpPost("ocr-test")]
        public IActionResult OcrTest()
        {
            string imagePath = @"C:\test\ingredients.jpg";

            string text = _ocrService.ReadText(imagePath);

            return Ok(text);
        }

        [Authorize]
        [HttpPost("upload-and-analyze")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadAndAnalyze(
    [FromForm] UploadProductFormDto dto)
        {
            var userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            if (dto.Image == null || dto.Image.Length == 0)
            {
                return BadRequest("Fotoğraf seçilmedi.");
            }

            int userId = int.Parse(userIdValue);

            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Uploads"
            );

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var fileName =
                Guid.NewGuid().ToString() + Path.GetExtension(dto.Image.FileName);

            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.Image.CopyToAsync(stream);
            }

            string extractedText =
                _ocrService.ReadText(filePath);

            string ingredientList =
                extractedText
                    .Replace("\n", ",")
                    .Replace("\r", ",")
                    .Replace(".", ",")
                    .Trim();

            _context.Database.ExecuteSqlRaw(
                "EXEC sp_CreateProductAndAnalyze @UserId, @ProductName, @ImagePath, @ExtractedText, @IngredientList",
                new SqlParameter("@UserId", userId),
                new SqlParameter("@ProductName", dto.ProductName),
                new SqlParameter("@ImagePath", filePath),
                new SqlParameter("@ExtractedText", extractedText),
                new SqlParameter("@IngredientList", ingredientList)
            );

            var latestAnalysis =
                _context.Database
                    .SqlQueryRaw<ProductAnalysisResultDto>(
                        @"
                SELECT TOP 1
                    pa.is_safe AS IsSafe,
                    pa.risk_note AS RiskNote,
                    pa.analyzed_at AS AnalyzedAt
                FROM product_analysis pa
                INNER JOIN products p ON pa.product_id = p.id
                WHERE p.user_id = @UserId
                ORDER BY pa.analyzed_at DESC
                ",
                        new SqlParameter("@UserId", userId)
                    )
                    .AsEnumerable()
                    .FirstOrDefault();

            return Ok(new
            {
                extractedText,
                ingredientList,
                isSafe = latestAnalysis?.IsSafe,
                riskNote = latestAnalysis?.RiskNote,
                analyzedAt = latestAnalysis?.AnalyzedAt,
                message = "Product analyzed successfully."
            });
        }


        [Authorize]
        [HttpPost("analyze-image")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> AnalyzeImage([FromForm] AnalyzeImageDto dto)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            if (dto.Image == null || dto.Image.Length == 0)
            {
                return BadRequest("Fotoğraf seçilmedi.");
            }

            int userId = int.Parse(userIdValue);

            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Uploads"
            );

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(dto.Image.FileName);
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.Image.CopyToAsync(stream);
            }

            string extractedText = _ocrService.ReadText(filePath);

            string ingredientList =
                extractedText
                    .Replace("\n", ",")
                    .Replace("\r", ",")
                    .Replace(".", ",")
                    .Trim();

            var userAllergies = _context.UserAllergies
                .Where(x => x.UserId == userId)
                .Select(x => x.AllergyId)
                .ToList();

            var riskyIngredients = _context.IngredientAllergyMaps
                .Where(x => userAllergies.Contains(x.AllergyId))
                .ToList()
                .Where(x => ingredientList.ToLower().Contains(x.IngredientName.ToLower()))
                .ToList();

            bool isSafe = !riskyIngredients.Any();

            string riskNote = isSafe
                ? "Ürün güvenli görünüyor."
                : "Risk tespit edildi: " + string.Join(", ", riskyIngredients.Select(x => x.IngredientName).Distinct());

            return Ok(new
            {
                imagePath = filePath,
                extractedText,
                ingredientList,
                isSafe,
                riskNote
            });
        }

        [Authorize]
        [HttpPost("save-analysis")]
        public IActionResult SaveAnalysis(SaveAnalysisDto dto)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(dto.ProductName))
                return BadRequest("Ürün adı boş olamaz.");

            int userId = int.Parse(userIdValue);

            var exists = _context.Database
                .SqlQueryRaw<int>(
                    @"
            SELECT COUNT(*) AS Value
            FROM products
            WHERE user_id = @UserId
            AND LOWER(LTRIM(RTRIM(product_name))) = LOWER(LTRIM(RTRIM(@ProductName)))
            ",
                    new SqlParameter("@UserId", userId),
                    new SqlParameter("@ProductName", dto.ProductName)
                )
                .AsEnumerable()
                .FirstOrDefault();

            if (exists > 0)
                return BadRequest("Bu ürün zaten kayıtlı.");

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var productId = _context.Database
                    .SqlQueryRaw<int>(
                        @"
                INSERT INTO products
                (
                    user_id,
                    product_name,
                    image_path,
                    extracted_text
                )
                OUTPUT INSERTED.id AS Value
                VALUES
                (
                    @UserId,
                    @ProductName,
                    @ImagePath,
                    @ExtractedText
                )
                ",
                        new SqlParameter("@UserId", userId),
                        new SqlParameter("@ProductName", dto.ProductName),
                        new SqlParameter("@ImagePath", dto.ImagePath),
                        new SqlParameter("@ExtractedText", dto.ExtractedText)
                    )
                    .AsEnumerable()
                    .First();

                var cleanIngredientText = dto.ExtractedText.ToLower();

                cleanIngredientText = cleanIngredientText.Replace("içindekiler:", "");
                cleanIngredientText = cleanIngredientText.Replace("\n", " ");
                cleanIngredientText = cleanIngredientText.Replace("\r", " ");
                cleanIngredientText = cleanIngredientText.Replace(";", ",");
                

                if (cleanIngredientText.Contains("içindekiler"))
                {
                    cleanIngredientText = cleanIngredientText.Substring(
                        cleanIngredientText.IndexOf("içindekiler") + "içindekiler".Length
                    );
                }

                cleanIngredientText = cleanIngredientText.Trim();

                if (cleanIngredientText.StartsWith(":"))
                {
                    cleanIngredientText = cleanIngredientText.Substring(1).Trim();
                }

                int firstDotIndex = cleanIngredientText.IndexOf(".");

                if (firstDotIndex >= 0)
                {
                    cleanIngredientText = cleanIngredientText.Substring(0, firstDotIndex);
                }

                string[] cutWords =
                {
                    "kuru maddedeki",
                    "ambalajdaki",
                    "son tüketim",
                    "tüketiniz",
                    "enerji",
                    "besin öğeleri",
                    "100g için",
                    "üretici",
                    "menşe",
                    "tgk"
                };

                foreach (var word in cutWords)
                {
                    int index = cleanIngredientText.IndexOf(word);

                    if (index >= 0)
                    {
                        cleanIngredientText = cleanIngredientText.Substring(0, index);
                        break;
                    }
                }

                cleanIngredientText = cleanIngredientText.Replace(" ve ", ",");

                var ingredients = cleanIngredientText
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Select(x => x.Replace("(", "").Replace(")", "").Replace("*", ""))
                    .Where(x => x.Length > 1)
                    .Distinct()
                    .ToList();

                foreach (var ingredient in ingredients)
                {
                    _context.Database.ExecuteSqlRaw(
                        @"
                INSERT INTO product_ingredients
                (
                    product_id,
                    ingredient_name
                )
                VALUES
                (
                    @ProductId,
                    @IngredientName
                )
                ",
                        new SqlParameter("@ProductId", productId),
                        new SqlParameter("@IngredientName", ingredient)
                    );
                }

                var ingredientText = cleanIngredientText.ToLower();

                var risks = _context.Database
                    .SqlQueryRaw<string>(
                        @"
                SELECT DISTINCT a.name AS Value
                FROM ingredient_allergy_map iam
                INNER JOIN allergies a
                    ON iam.allergy_id = a.id
                INNER JOIN user_allergies ua
                    ON ua.allergy_id = a.id
                WHERE ua.user_id = @UserId
                AND @IngredientText LIKE '%' + LOWER(iam.ingredient_name) + '%'
                ",
                        new SqlParameter("@UserId", userId),
                        new SqlParameter("@IngredientText", ingredientText)
                    )
                    .ToList();

                bool isSafe = risks.Count == 0;

                string riskNote = isSafe
                    ? "Ürün güvenli görünüyor."
                    : "Risk tespit edildi: " + string.Join(", ", risks);

                _context.Database.ExecuteSqlRaw(
                    @"
            INSERT INTO product_analysis
            (
                product_id,
                is_safe,
                risk_note
            )
            VALUES
            (
                @ProductId,
                @IsSafe,
                @RiskNote
            )
            ",
                    new SqlParameter("@ProductId", productId),
                    new SqlParameter("@IsSafe", isSafe),
                    new SqlParameter("@RiskNote", riskNote)
                );

                transaction.Commit();

                return Ok("Analiz geçmişe kaydedildi.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize]
        [HttpGet("history")]
        public IActionResult GetHistory()
        {
            var userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdValue);

            var history =
                _context.Database
                    .SqlQueryRaw<AnalysisHistoryDto>(
                        @"
                SELECT
                    p.id AS ProductId,
                    p.product_name AS ProductName,
                    pa.is_safe AS IsSafe,
                    pa.risk_note AS RiskNote,
                    pa.analyzed_at AS AnalyzedAt
                FROM product_analysis pa
                INNER JOIN products p ON pa.product_id = p.id
                WHERE p.user_id = @UserId
                ORDER BY pa.analyzed_at DESC
                ",
                        new SqlParameter("@UserId", userId)
                    )
                    .ToList();

            return Ok(history);
        }

        [Authorize]
        [HttpGet("detail/{productId}")]
        public IActionResult GetProductDetail(int productId)
        {
            var userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdValue);

            var detail =
                _context.Database
                    .SqlQueryRaw<ProductDetailDto>(
                        @"
                SELECT TOP 1
                    p.id AS ProductId,
                    p.product_name AS ProductName,
                    p.extracted_text AS ExtractedText,
                    pa.is_safe AS IsSafe,
                    pa.risk_note AS RiskNote,
                    pa.analyzed_at AS AnalyzedAt
                FROM products p
                INNER JOIN product_analysis pa ON p.id = pa.product_id
                WHERE p.id = @ProductId
                AND p.user_id = @UserId
                ORDER BY pa.analyzed_at DESC
                ",
                        new SqlParameter("@ProductId", productId),
                        new SqlParameter("@UserId", userId)
                    )
                    .AsEnumerable()
                    .FirstOrDefault();

            if (detail == null)
            {
                return NotFound("Product not found.");
            }

            var ingredients =
                _context.ProductIngredients
                    .Where(x => x.ProductId == productId)
                    .Select(x => x.IngredientName)
                    .ToList();

            return Ok(new
            {
                detail.ProductId,
                detail.ProductName,
                detail.ExtractedText,
                ingredients,
                detail.IsSafe,
                detail.RiskNote,
                detail.AnalyzedAt
            });
        }
    }
}