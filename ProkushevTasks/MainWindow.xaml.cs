using Microsoft.Win32;
using ProkushevServices;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace ProkushevTasks
{
    public partial class MainWindow : Window
    {
        private readonly TaskManagerService service = new();
        private readonly ObservableCollection<TaskRow> rows = new();
        private Guid? selectedId;
        private string? currentFile;

        public MainWindow()
        {
            InitializeComponent();

            PriorityBox.ItemsSource = Enum.GetValues(typeof(TaskPriority));
            StatusBox.ItemsSource = Enum.GetValues(typeof(TaskState));
            FilterBox.ItemsSource = new[] { "Все", "Новая", "В процессе", "Завершена" };

            PriorityBox.SelectedItem = TaskPriority.Low;
            StatusBox.SelectedItem = TaskState.New;
            FilterBox.SelectedIndex = 0;
            DueDatePicker.SelectedDate = DateTime.Today.AddDays(1);

            TasksGrid.ItemsSource = rows;
            RefreshGrid();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                service.AddTask(
                    TitleBox.Text,
                    DescriptionBox.Text,
                    (TaskPriority)PriorityBox.SelectedItem,
                    DueDatePicker.SelectedDate ?? DateTime.Today.AddDays(1),
                    (TaskState)StatusBox.SelectedItem);

                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedId == null)
            {
                MessageBox.Show("Выберите задачу для изменения.", "Сообщение");
                return;
            }

            try
            {
                service.UpdateTask(
                    selectedId.Value,
                    TitleBox.Text,
                    DescriptionBox.Text,
                    (TaskPriority)PriorityBox.SelectedItem,
                    DueDatePicker.SelectedDate ?? DateTime.Today.AddDays(1),
                    (TaskState)StatusBox.SelectedItem);

                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedId == null)
            {
                MessageBox.Show("Выберите задачу для удаления.", "Сообщение");
                return;
            }

            service.DeleteTask(selectedId.Value);
            ClearForm();
            RefreshGrid();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(currentFile))
            {
                SaveAsButton_Click(sender, e);
                return;
            }

            SaveToSelectedFile(currentFile);
        }

        private void SaveAsButton_Click(object sender, RoutedEventArgs e)
        {
            var filePath = GetFileForSave();
            if (filePath == null)
            {
                return;
            }

            if (SaveToSelectedFile(filePath))
            {
                currentFile = filePath;
            }
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var filePath = GetFileForLoad();
            if (filePath == null)
            {
                return;
            }

            var extension = Path.GetExtension(filePath).ToLower();
            if (extension != ".json" && extension != ".xml")
            {
                MessageBox.Show("Можно загрузить только JSON или XML файл.", "Ошибка");
                return;
            }

            try
            {
                if (extension == ".json")
                {
                    service.LoadFromJson(filePath);
                }
                else
                {
                    service.LoadFromXml(filePath);
                }

                currentFile = filePath;
                ClearForm();
                RefreshGrid();
                InfoText.Text = "Загружено: " + filePath;
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Задачи в файле не найдены или файл имеет неправильный формат.\n" + ex.Message, "Ошибка");
            }
        }

        private void FilterBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            RefreshGrid();
        }

        private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            RefreshGrid();
        }

        private void TasksGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (TasksGrid.SelectedItem is not TaskRow row)
            {
                return;
            }

            var task = service.Tasks.FirstOrDefault(x => x.TaskId == row.TaskId);
            if (task == null)
            {
                Console.WriteLine("Ошибка: выбранная в таблице задача не найдена в списке");
                return;
            }

            selectedId = task.TaskId;
            TitleBox.Text = task.Name;
            DescriptionBox.Text = task.Note;
            PriorityBox.SelectedItem = task.Level;
            StatusBox.SelectedItem = task.State;
            DueDatePicker.SelectedDate = task.Deadline;
        }

        private void RefreshGrid()
        {
            if (rows == null)
            {
                return;
            }

            var tasks = service.Tasks.ToList();

            if (FilterBox?.SelectedItem is string filter && filter != "Все")
            {
                tasks = filter switch
                {
                    "Новая" => service.FilterByStatus(TaskState.New),
                    "В процессе" => service.FilterByStatus(TaskState.InProgress),
                    "Завершена" => service.FilterByStatus(TaskState.Completed),
                    _ => tasks
                };
            }

            if (!string.IsNullOrWhiteSpace(SearchBox?.Text))
            {
                var ids = tasks.Select(x => x.TaskId).ToHashSet();
                tasks = service.Search(SearchBox.Text)
                    .Where(x => ids.Contains(x.TaskId))
                    .ToList();
            }

            rows.Clear();

            foreach (var task in tasks)
            {
                rows.Add(new TaskRow(task));
            }

            InfoText.Text = "Количество задач: " + rows.Count;
        }

        private void ClearForm()
        {
            selectedId = null;
            TitleBox.Text = "";
            DescriptionBox.Text = "";
            PriorityBox.SelectedItem = TaskPriority.Low;
            StatusBox.SelectedItem = TaskState.New;
            DueDatePicker.SelectedDate = DateTime.Today.AddDays(1);
            TasksGrid.SelectedItem = null;
        }

        private bool SaveToSelectedFile(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLower();
            if (extension != ".json" && extension != ".xml")
            {
                MessageBox.Show("Можно сохранить только в JSON или XML файл.", "Ошибка");
                return false;
            }

            try
            {
                if (extension == ".json")
                {
                    service.SaveToJson(filePath);
                }
                else
                {
                    service.SaveToXml(filePath);
                }

                InfoText.Text = "Сохранено: " + filePath;
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл: " + ex.Message, "Ошибка");
                return false;
            }
        }

        private string? GetFileForSave()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON файл (*.json)|*.json|XML файл (*.xml)|*.xml",
                FileName = "Задачи",
                DefaultExt = "json",
                AddExtension = true
            };

            if (dialog.ShowDialog() == true)
            {
                var filePath = dialog.FileName;
                if (string.IsNullOrWhiteSpace(Path.GetExtension(filePath)))
                {
                    filePath = Path.ChangeExtension(filePath, dialog.FilterIndex == 2 ? ".xml" : ".json");
                }

                return filePath;
            }

            return null;
        }

        private string? GetFileForLoad()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON или XML файл (*.json;*.xml)|*.json;*.xml|Все файлы (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                return dialog.FileName;
            }

            return null;
        }
    }

    public class TaskRow
    {
        public TaskRow(TaskItem task)
        {
            TaskId = task.TaskId;
            Name = task.Name;
            Note = task.Note;
            LevelText = GetPriorityText(task.Level);
            DeadlineText = task.Deadline.ToShortDateString();
            StateText = GetStatusText(task.State);
        }

        public Guid TaskId { get; }
        public string Name { get; }
        public string Note { get; }
        public string LevelText { get; }
        public string DeadlineText { get; }
        public string StateText { get; }

        private static string GetPriorityText(TaskPriority priority)
        {
            return priority switch
            {
                TaskPriority.Low => "Низкий",
                TaskPriority.High => "Высокий",
                _ => "Средний"
            };
        }

        private static string GetStatusText(TaskState status)
        {
            return status switch
            {
                TaskState.InProgress => "В процессе",
                TaskState.Completed => "Завершена",
                _ => "Новая"
            };
        }
    }
}
