using System.IO;
using System.Windows.Documents;

namespace MTOApp.Helpers
{
    /// <summary>
    /// Двойное сохранение PDF: документ всегда пишется в папку «Документы»
    /// рядом с исполняемым файлом приложения, а затем копируется в папку,
    /// выбранную пользователем.
    /// </summary>
    public static class PdfStorage
    {
        public const string FolderName = "Документы";

        public static string AppFolder => Path.Combine(AppContext.BaseDirectory, FolderName);

        public static string SaveToAppFolder(FlowDocument document, string baseName)
        {
            var folder = AppFolder;
            Directory.CreateDirectory(folder);

            var name = MakeSafeFileName(baseName);
            var path = Path.Combine(folder, name + ".pdf");
            var index = 2;
            while (File.Exists(path))
            {
                path = Path.Combine(folder, name + "_" + index + ".pdf");
                index++;
            }

            PdfHelper.Save(document, path);
            return path;
        }

        private static string MakeSafeFileName(string value)
        {
            foreach (var ch in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(ch, '_');
            }

            return value.Trim();
        }
    }
}
