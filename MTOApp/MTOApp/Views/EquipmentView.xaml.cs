using System.Windows;
using System.Windows.Controls;
using System.IO;
using MTOApp.Helpers;
using MTOApp.Models;
using MTOApp.ViewModels;
using MTOApp.Windows;

namespace MTOApp.Views
{
    public partial class EquipmentView : UserControl
    {
        private readonly EquipmentViewModel _viewModel = new();
        private bool _initialized;

        public EquipmentView()
        {
            InitializeComponent();
            DataContext = _viewModel;

            if (!AppSession.IsSpecialist)
            {
                AddButton.Visibility = Visibility.Collapsed;
                EditButton.Visibility = Visibility.Collapsed;
                DeleteButton.Visibility = Visibility.Collapsed;
            }

            // печатные формы не предназначены для материально ответственного лица
            if (AppSession.IsMol)
            {
                PrintButton.Visibility = Visibility.Collapsed;
            }

            Loaded += EquipmentView_Loaded;
        }

        private void EquipmentView_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_initialized)
            {
                _viewModel.Initialize();
                _initialized = true;
            }

            _viewModel.Load();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new EquipmentEditWindow { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.Selected is null)
            {
                return;
            }

            if (_viewModel.Selected.EquipmentStatus?.Name == "Списано")
            {
                MessageBox.Show("Оборудование списано – карточку редактировать нельзя.",
                    "Списание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var window = new EquipmentEditWindow(_viewModel.Selected.Id) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            var document = DocumentHelper.CreateEquipmentCard(selected.Id);
            if (document is null)
            {
                MessageBox.Show("Оборудование не найдено.", "Печатная форма",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var baseName = "Карточка_" + selected.InventoryNumber;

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

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            var answer = MessageBox.Show(
                $"Удалить оборудование «{selected.Name}» (инв. № {selected.InventoryNumber})?",
                "Удаление оборудования",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            using var db = new MtoDbContext();

            if (db.Operations.Any(o => o.EquipmentId == selected.Id && o.OperationStatusId == 1))
            {
                MessageBox.Show("Нельзя удалить оборудование: по нему есть операции, ожидающие подтверждения.",
                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // мягкое удаление: запись остаётся в базе, но помечается неактивной
            var entity = db.Equipment.FirstOrDefault(x => x.Id == selected.Id);
            if (entity is not null)
            {
                entity.IsActive = false;
                db.SaveChanges();
            }

            _viewModel.Load();
        }
    }
}
