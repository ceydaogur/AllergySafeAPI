using Tesseract;

namespace AllergySafeAPI.OCR
{
    public class OcrService
    {
        public string ReadText(string imagePath)
        {
            string tessDataPath = Path.Combine(
                AppContext.BaseDirectory,
                "tessdata"
            );

            using var engine =
                new TesseractEngine(tessDataPath, "tur+eng", EngineMode.Default);

            using var img = Pix.LoadFromFile(imagePath);

            using var page = engine.Process(img);

            return page.GetText();
        }
    }
}