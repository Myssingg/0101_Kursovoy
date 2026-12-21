using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using MTOApp.Models;

namespace MTOApp.Helpers
{
    /// <summary>
    /// Формирование печатных форм и отчётов в виде FlowDocument.
    /// Готовый документ сохраняется в PDF через PdfHelper.
    /// </summary>
    public static class DocumentHelper
    {
        private const double A4Width = 793.7;    // 210 мм при 96 dpi
        private const double A4Height = 1122.5;  // 297 мм при 96 dpi

        public static FlowDocument? CreateEquipmentCard(int equipmentId)
        {
            using var db = new MtoDbContext();

            var equipment = db.Equipment
                .AsNoTracking()
                .Include(x => x.EquipmentType)
                .Include(x => x.EquipmentStatus)
                .Include(x => x.Department)
                .Include(x => x.ResponsibleEmployee)
                .Include(x => x.Supplier)
                .FirstOrDefault(x => x.Id == equipmentId);

            if (equipment is null)
            {
                return null;
            }

            var fields = new List<(string Label, string Value)>
            {
                ("Инвентарный номер", equipment.InventoryNumber),
                ("Наименование", equipment.Name),
                ("Вид оборудования", equipment.EquipmentType?.Name ?? string.Empty),
                ("Производитель", equipment.Manufacturer ?? string.Empty),
                ("Модель", equipment.Model ?? string.Empty),
                ("Дата поступления", equipment.PurchaseDate?.ToString("dd.MM.yyyy") ?? string.Empty),
                ("Стоимость, руб.", equipment.Price.ToString("N2")),
                ("Состояние", equipment.EquipmentStatus?.Name ?? string.Empty),
                ("Подразделение", equipment.Department?.Name ?? string.Empty),
                ("Ответственное лицо", equipment.ResponsibleEmployee?.FullName ?? string.Empty),
                ("Поставщик", equipment.Supplier?.Name ?? string.Empty),
                ("Примечание", equipment.Note ?? string.Empty),
            };

            return CreatePropertiesDocument(
                "Инвентарная карточка оборудования № " + equipment.InventoryNumber,
                fields,
                "Материально ответственное лицо ______________________  /______________________/");
        }

        /// <summary>
        /// Печатная форма по операции: «Выдача» – требование, «Списание» – акт.
        /// Возвращает null и текст ошибки, если форма не предусмотрена.
        /// </summary>
        public static FlowDocument? CreateOperationDocument(int operationId, out string? error)
        {
            error = null;

            using var db = new MtoDbContext();

            var operation = db.Operations
                .AsNoTracking()
                .Include(o => o.Equipment)
                .Include(o => o.OperationType)
                .Include(o => o.OperationStatus)
                .Include(o => o.FromDepartment)
                .Include(o => o.FromEmployee)
                .Include(o => o.ToDepartment)
                .Include(o => o.ToEmployee)
                .Include(o => o.Supplier)
                .Include(o => o.CreatedByNavigation)
                .FirstOrDefault(o => o.Id == operationId);

            if (operation is null)
            {
                error = "Операция не найдена.";
                return null;
            }

            var date = operation.OperationDate.ToString("dd.MM.yyyy");
            var basis = operation.DocumentNumber is null
                ? "без документа"
                : $"документ № {operation.DocumentNumber}"
                  + (operation.DocumentDate is null ? string.Empty : $" от {operation.DocumentDate:dd.MM.yyyy}");

            switch (operation.OperationType.Name)
            {
                case "Выдача":
                    return CreatePropertiesDocument(
                        "Требование на выдачу оборудования",
                        new List<(string, string)>
                        {
                            ("Дата", date),
                            ("Оборудование", operation.Equipment.InventoryNumber + " – " + operation.Equipment.Name),
                            ("Получатель (подразделение)", operation.ToDepartment?.Name ?? string.Empty),
                            ("Получатель (сотрудник)", operation.ToEmployee?.FullName ?? string.Empty),
                            ("Основание", basis),
                            ("Оформил", operation.CreatedByNavigation.FullName),
                        },
                        "Отпустил ______________________    Принял ______________________");

                case "Списание":
                    return CreatePropertiesDocument(
                        "Акт на списание оборудования",
                        new List<(string, string)>
                        {
                            ("Дата", date),
                            ("Оборудование", operation.Equipment.InventoryNumber + " – " + operation.Equipment.Name),
                            ("Стоимость, руб.", operation.Equipment.Price.ToString("N2")),
                            ("Подразделение", operation.FromDepartment?.Name ?? string.Empty),
                            ("Ответственное лицо", operation.FromEmployee?.FullName ?? string.Empty),
                            ("Основание", basis),
                            ("Оформил", operation.CreatedByNavigation.FullName),
                        },
                        "Комиссия: ______________________  ______________________  ______________________");

                default:
                    error = "Печатная форма предусмотрена только для операций «Выдача» и «Списание».";
                    return null;
            }
        }

        public static FlowDocument CreateReport(
            string title,
            IReadOnlyList<string> headers,
            IEnumerable<IReadOnlyList<string>> rows)
        {
            var document = CreateDocument(title);

            var table = new Table { CellSpacing = 0 };
            foreach (var _ in headers)
            {
                table.Columns.Add(new TableColumn());
            }

            var rowGroup = new TableRowGroup();

            var headerRow = new TableRow();
            foreach (var header in headers)
            {
                headerRow.Cells.Add(MakeCell(header, bold: true));
            }

            rowGroup.Rows.Add(headerRow);

            foreach (var row in rows)
            {
                var tableRow = new TableRow();
                foreach (var value in row)
                {
                    tableRow.Cells.Add(MakeCell(value, bold: false));
                }

                rowGroup.Rows.Add(tableRow);
            }

            table.RowGroups.Add(rowGroup);
            document.Blocks.Add(table);

            return document;
        }

        private static FlowDocument CreatePropertiesDocument(
            string title,
            List<(string Label, string Value)> fields,
            string footer)
        {
            var document = CreateDocument(title);

            var table = new Table { CellSpacing = 0 };
            table.Columns.Add(new TableColumn { Width = new GridLength(170) });
            table.Columns.Add(new TableColumn());

            var rowGroup = new TableRowGroup();
            foreach (var (label, value) in fields)
            {
                var row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run(label)))
                {
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(0.5),
                    Padding = new Thickness(4),
                    FontWeight = FontWeights.SemiBold,
                });
                row.Cells.Add(new TableCell(new Paragraph(new Run(value)))
                {
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(0.5),
                    Padding = new Thickness(4),
                });
                rowGroup.Rows.Add(row);
            }

            table.RowGroups.Add(rowGroup);
            document.Blocks.Add(table);

            if (!string.IsNullOrEmpty(footer))
            {
                document.Blocks.Add(new Paragraph(new Run(footer)) { Margin = new Thickness(0, 24, 0, 0) });
            }

            return document;
        }

        private static FlowDocument CreateDocument(string title)
        {
            var document = new FlowDocument
            {
                PagePadding = new Thickness(40),
                FontFamily = new FontFamily("Times New Roman"),
                FontSize = 12,
                ColumnWidth = double.PositiveInfinity,
                PageWidth = A4Width,
                PageHeight = A4Height,
            };

            document.Blocks.Add(new Paragraph(new Run(title))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14),
            });

            return document;
        }

        private static TableCell MakeCell(string text, bool bold)
        {
            return new TableCell(new Paragraph(new Run(text)))
            {
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(0.5),
                Padding = new Thickness(3),
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            };
        }
    }
}
