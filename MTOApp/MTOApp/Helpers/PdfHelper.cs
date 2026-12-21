using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MTOApp.Helpers
{
    /// <summary>
    /// Сохранение документа в PDF без принтера и драйверов печати.
    /// Страницы FlowDocument растрируются и встраиваются в PDF как изображения JPEG.
    /// </summary>
    public static class PdfHelper
    {
        public static void Save(FlowDocument document, string filePath)
        {
            const double dpi = 200;

            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.ComputePageCount();

            var pages = new List<PdfPage>();
            for (var i = 0; i < paginator.PageCount; i++)
            {
                var page = paginator.GetPage(i);
                var widthDip = page.Size.Width;
                var heightDip = page.Size.Height;
                var pixelWidth = Math.Max(1, (int)Math.Ceiling(widthDip / 96.0 * dpi));
                var pixelHeight = Math.Max(1, (int)Math.Ceiling(heightDip / 96.0 * dpi));

                var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi, dpi, PixelFormats.Pbgra32);
                var visual = new DrawingVisual();
                using (var context = visual.RenderOpen())
                {
                    context.DrawRectangle(Brushes.White, null, new Rect(0, 0, widthDip, heightDip));
                    context.DrawRectangle(new VisualBrush(page.Visual), null, new Rect(0, 0, widthDip, heightDip));
                }

                bitmap.Render(visual);

                var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgr24, null, 0);
                var encoder = new JpegBitmapEncoder { QualityLevel = 88 };
                encoder.Frames.Add(BitmapFrame.Create(converted));

                using var stream = new MemoryStream();
                encoder.Save(stream);

                pages.Add(new PdfPage(stream.ToArray(), pixelWidth, pixelHeight, widthDip * 0.75, heightDip * 0.75));
            }

            WritePdf(filePath, pages);
        }

        private static void WritePdf(string filePath, List<PdfPage> pages)
        {
            using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);

            var objectCount = 2 + pages.Count * 3;
            var offsets = new long[objectCount + 1];

            void Write(string text)
            {
                var bytes = Encoding.ASCII.GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
            }

            void BeginObject(int id)
            {
                offsets[id] = stream.Position;
                Write(id.ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
            }

            Write("%PDF-1.4\n");
            stream.Write(new byte[] { 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A });

            BeginObject(1);
            Write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            var kids = new StringBuilder();
            for (var i = 0; i < pages.Count; i++)
            {
                if (i > 0)
                {
                    kids.Append(' ');
                }

                kids.Append(3 + i * 3).Append(" 0 R");
            }

            BeginObject(2);
            Write("<< /Type /Pages /Kids [" + kids + "] /Count "
                  + pages.Count.ToString(CultureInfo.InvariantCulture) + " >>\nendobj\n");

            for (var i = 0; i < pages.Count; i++)
            {
                var page = pages[i];
                var pageId = 3 + i * 3;
                var contentId = pageId + 1;
                var imageId = pageId + 2;

                var width = page.PointWidth.ToString("0.###", CultureInfo.InvariantCulture);
                var height = page.PointHeight.ToString("0.###", CultureInfo.InvariantCulture);

                BeginObject(pageId);
                Write("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + width + " " + height + "] "
                      + "/Resources << /XObject << /Im0 " + imageId.ToString(CultureInfo.InvariantCulture) + " 0 R >> >> "
                      + "/Contents " + contentId.ToString(CultureInfo.InvariantCulture) + " 0 R >>\nendobj\n");

                var content = "q " + width + " 0 0 " + height + " 0 0 cm /Im0 Do Q";
                BeginObject(contentId);
                Write("<< /Length " + content.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
                Write(content);
                Write("\nendstream\nendobj\n");

                BeginObject(imageId);
                Write("<< /Type /XObject /Subtype /Image /Width " + page.Width.ToString(CultureInfo.InvariantCulture)
                      + " /Height " + page.Height.ToString(CultureInfo.InvariantCulture)
                      + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "
                      + page.Jpeg.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
                stream.Write(page.Jpeg, 0, page.Jpeg.Length);
                Write("\nendstream\nendobj\n");
            }

            var xrefPosition = stream.Position;
            Write("xref\n0 " + (objectCount + 1).ToString(CultureInfo.InvariantCulture) + "\n");
            Write("0000000000 65535 f \n");
            for (var id = 1; id <= objectCount; id++)
            {
                Write(offsets[id].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
            }

            Write("trailer\n<< /Size " + (objectCount + 1).ToString(CultureInfo.InvariantCulture)
                  + " /Root 1 0 R >>\nstartxref\n" + xrefPosition.ToString(CultureInfo.InvariantCulture)
                  + "\n%%EOF\n");
        }

        private sealed record PdfPage(byte[] Jpeg, int Width, int Height, double PointWidth, double PointHeight);
    }
}
