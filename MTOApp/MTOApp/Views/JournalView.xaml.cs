using System.Windows;
using System.Windows.Controls;
using System.IO;
using MTOApp.Helpers;
using MTOApp.Services;
using MTOApp.ViewModels;
using MTOApp.Windows;

namespace MTOApp.Views
{
    public partial class JournalView : UserControl
    {
        private readonly JournalViewModel _viewModel = new();
        private readonly OperationService _service = new();
        private bool _initialized;

        public JournalView()
        {
            InitializeComponent();
            DataContext = _viewModel;

            if (!AppSession.IsSpecialist)
            {
                AddButton.Visibility = Visibility.Collapsed;
            }

            if (!AppSession.IsMol)
            {
                ConfirmButton.Visibility = Visibility.Collapsed;
                RejectButton.Visibility = Visibility.Collapsed;
            }

            // печатные формы не предназначены для материально ответственного лица
            if (AppSession.IsMol)
            {
                DocumentButton.Visibility = Visibility.Collapsed;
            }

            Loaded += JournalView_Loaded;
        }

        private void JournalView_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_initialized)
            {
                _viewModel.Initialize();
                TypeBox.SelectedIndex = 0;
                StatusBox.SelectedIndex = 0;
                _initialized = true;
            }

            LoadData();
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new OperationEditWindow { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            var answer = MessageBox.Show(
                "Подтвердить операцию?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var error = _service.Confirm(selected.Id, AppSession.CurrentUser!.Id);
            if (error is not null)
            {
                MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LoadData();
        }

        private void RejectButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            var answer = MessageBox.Show(
                "Отклонить операцию?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var error = _service.Reject(selected.Id, AppSession.CurrentUser!.Id);
            if (error is not null)
            {
                MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LoadData();
        }

        private void DocumentButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            var document = DocumentHelper.CreateOperationDocument(selected.Id, out var error);
            if (document is null)
            {
                MessageBox.Show(error ?? "Печатная форма не сформирована.", "Печатная форма",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var prefix = selected.OperationType?.Name == "Списание" ? "Акт" : "Требование";
            var inventory = selected.Equipment?.InventoryNumber ?? ("операция_" + selected.Id);
            var baseName = prefix + "_" + inventory;

            var dialog = new Microsoft.Win32.SaveFileDialog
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
                    "Печатная форма", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить в выбранную папку: " + ex.Message
                    + Environment.NewLine + "Файл сохранён в папку приложения: " + appFilePath,
                    "Печатная форма", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadData()
        {
            _viewModel.Load(
                SearchBox.Text,
                DateFromPicker.SelectedDate,
                DateToPicker.SelectedDate,
                (TypeBox.SelectedItem as FilterOption)?.Id,
                (StatusBox.SelectedItem as FilterOption)?.Id);
        }
    }
}
