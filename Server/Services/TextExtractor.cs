using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;
using System.Text;

namespace Server.Services
{
    public static class TextExtractor  //Сервис для извлечения текста из файлов
    {
        public static string Extract(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;
            var ext = Path.GetExtension(filePath).ToLowerInvariant();

            return ext switch
            {
                ".pdf" => ExtractPdf(filePath),
                ".docx" => ExtractDocx(filePath),
                _ => string.Empty
            };
        }

        private static string ExtractPdf(string path)
        {
            try
            {
                using var doc = PdfDocument.Open(path);
                var sb = new StringBuilder();
                foreach (var page in doc.GetPages())
                    sb.AppendLine(page.Text);
                return sb.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ExtractDocx(string path)
        {
            try
            {
                using var doc = WordprocessingDocument.Open(path, false);
                return doc.MainDocumentPart?.Document?.Body?.InnerText ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}