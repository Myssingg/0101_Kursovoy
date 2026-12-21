using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;
using MTOApp.Helpers;
using MTOApp.ViewModels;

namespace MTOApp.Views
{
    public partial class ReportsView : UserControl
    {
        private readonly ReportsViewModel _viewModel = new();
        private bool _initialized;

        public ReportsView()
        {
            InitializeComponent();
            DataContext = _viewModel;
            Loaded += ReportsView_Loaded;
        }

        private void ReportsView_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_initialized)
            {
                _viewModel.Initialize();
                ReportBox.SelectedIndex = 0;
                DepartmentBox.SelectedIndex = 0;
                EmployeeBox.SelectedIndex = 0;
                _initialized = true;
            }

            UpdateVisibility();
            Generate();
        }

        private void ReportBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            var index = ReportBox.SelectedIndex;
            DepartmentPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            PeriodPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            EmployeePanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

            PresenceGrid.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            MovementGrid.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            EmployeeGrid.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            Generate();
        }

        private void Generate()
        {
            switch (ReportBox.SelectedIndex)
            {
                case 0:
                    _viewModel.LoadPresence((DepartmentBox.SelectedItem as FilterOption)?.Id);
                    break;

                case 1:
                    _viewModel.LoadMovement(DateFromPicker.SelectedDate, DateToPicker.SelectedDate);
                    break;

                case 2:
                    _viewModel.LoadByEmployee((EmployeeBox.SelectedItem as FilterOption)?.Id);
                    break;
            }
        }

        private (string Title, List<string> Headers, List<string[]> Rows) BuildReport()
        {
            if (ReportBox.SelectedIndex == 1)
            {
                var headers = new List<string>
                {
                    "Дата", "Инв. номер", "Оборудование", "Тип", "Документ", "Откуда", "Куда", "Статус",
                };

                var rows = _viewModel.Movement.Select(o => new[]
                {
                    o.OperationDate.ToString("dd.MM.yyyy"),
                    o.Equipment.InventoryNumber,
                    o.Equipment.Name,
                    o.OperationType.Name,
                    o.DocumentNumber ?? string.Empty,
                    o.FromDepartment?.Name ?? string.Empty,
                    o.ToDepartment?.Name ?? string.Empty,
                    o.OperationStatus.Name,
                }).ToList();

                return ("Движение оборудования за период", headers, rows);
            }

            var equipmentHeaders = new List<string>
            {
                "Инв. номер", "Наименование", "Вид", "Статус", "Подразделение", "Ответственный",
                "Дата поступления", "Стоимость",
            };

            var source = ReportBox.SelectedIndex == 0 ? _viewModel.Presence : _viewModel.ByEmployee;
            var equipmentRows = source.Select(e => new[]
            {
                e.InventoryNumber,
                e.Name,
                e.EquipmentType?.Name ?? string.Empty,
                e.EquipmentStatus?.Name ?? string.Empty,
                e.Department?.Name ?? string.Empty,
                e.ResponsibleEmployee?.FullName ?? string.Empty,
                e.PurchaseDate?.ToString("dd.MM.yyyy") ?? string.Empty,
                e.Price.ToString("N2"),
            }).ToList();

            var title = ReportBox.SelectedIndex == 0
                ? "Наличие оборудования по подразделениям"
                : "Оборудование, закреплённое за сотрудником";

            return (title, equipmentHeaders, equipmentRows);
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            var report = BuildReport();
            if (report.Rows.Count == 0)
            {
                MessageBox.Show("Отчёт пуст – сформируйте его.", "Экспорт",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "отчёт.csv",
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            ExportHelper.ExportCsv(dialog.FileName, report.Headers, report.Rows);
            MessageBox.Show("Файл сохранён.", "Экспорт",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportXlsx_Click(object sender, RoutedEventArgs e)
        {
            var report = BuildReport();
            if (report.Rows.Count == 0)
            {
                MessageBox.Show("Отчёт пуст – сформируйте его.", "Экспорт",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                FileName = "отчёт.xlsx",
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            ExportHelper.ExportXlsx(dialog.FileName, report.Headers, report.Rows);
            MessageBox.Show("Файл сохранён.", "Экспорт",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var report = BuildReport();
            if (report.Rows.Count == 0)
            {
                MessageBox.Show("Отчёт пуст – сформируйте его.", "Экспорт",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var document = DocumentHelper.CreateReport(report.Title, report.Headers, report.Rows);
            var baseName = report.Title + "_" + DateTime.Today.ToString("yyyy-MM-dd");

            var dialog = new SaveFileDialog
            {
                Filter = "Документ PDF (*.pdf)|*.pdf",
                FileName = baseName + ".pdf",
            };

            // при отмене диалога файл не создаётся
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            // копия сохраняется в папку «Документы» рядом с приложением
            var appFilePath = PdfStorage.SaveToAppFolder(document, baseName);

            try
            {
                File.Copy(appFilePath, dialog.FileName, overwrite: true);
                MessageBox.Show(
                    "Файл сохранён: " + dialog.FileName
                    + Environment.NewLine + "Копия: " + appFilePath,
                    "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить в выбранную папку: " + ex.Message
                    + Environment.NewLine + "Файл сохранён в папку приложения: " + appFilePath,
                    "Экспорт", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
