using System.Text.Json;
using System.Xml.Serialization;

namespace ProkushevServices;

public class TaskManagerService
{
    private readonly List<TaskItem> tasks = new();

    public IReadOnlyList<TaskItem> Tasks => tasks;

    public TaskItem AddTask(string name, string note, TaskPriority priority, DateTime date, TaskState status)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Ошибка");
            throw new ArgumentException("Название задачи не должно быть пустым.");
        }

        var task = new TaskItem
        {
            Name = name.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? "Без описания" : note.Trim(),
            Level = priority,
            Deadline = date,
            State = status
        };

        tasks.Add(task);
        return task;
    }

    public bool UpdateTask(Guid id, string name, string note, TaskPriority priority, DateTime date, TaskState status)
    {
        var task = tasks.FirstOrDefault(x => x.TaskId == id);
        if (task == null)
        {
            Console.WriteLine("ddd:");
            return false;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Ошибка: пустое название при редактировании задачи");
            throw new ArgumentException("Название задачи не должно быть пустым.");
        }

        task.Name = name.Trim();
        task.Note = string.IsNullOrWhiteSpace(note) ? "Без описания" : note.Trim();
        task.Level = priority;
        task.Deadline = date;
        task.State = status;
        return true;
    }

    public bool DeleteTask(Guid id)
    {
        var task = tasks.FirstOrDefault(x => x.TaskId == id);
        if (task == null)
        {
            Console.WriteLine("Ошибка 1");
            return false;
        }

        tasks.Remove(task);
        return true;
    }

    public List<TaskItem> FilterByStatus(TaskState status)
    {
        return tasks
            .Where(x => x.State == status)
            .ToList();
    }

    public List<TaskItem> Search(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return tasks.ToList();
        }

        var word = text.Trim();

        return tasks
            .Where(x =>
                x.Name.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                x.Note.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                GetPriorityText(x.Level).Contains(word, StringComparison.OrdinalIgnoreCase) ||
                GetStatusText(x.State).Contains(word, StringComparison.OrdinalIgnoreCase) ||
                x.Deadline.ToShortDateString().Contains(word, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public void SaveToJson(string file)
    {
        try
        {
            var opt = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(tasks, opt);
            File.WriteAllText(file, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine("сохранение JSON: " + ex.Message);
            throw;
        }
    }

    public void LoadFromJson(string file)
    {
        try
        {
            if (!File.Exists(file))
            {
                Console.WriteLine("Файл JSON не найден: " + file);
                tasks.Clear();
                return;
            }

            var json = File.ReadAllText(file);
            var list = JsonSerializer.Deserialize<List<TaskItem>>(json) ?? new List<TaskItem>();
            CheckFileTasks(list);

            tasks.Clear();
            tasks.AddRange(list);
        }
        catch (JsonException ex)
        {
            Console.WriteLine(" в JSON файле: " + ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine("при загрузке JSON: " + ex.Message);
            throw;
        }
    }

    public void SaveToXml(string file)
    {
        try
        {
            var xml = new XmlSerializer(typeof(List<TaskItem>));

            using var fs = File.Create(file);
            xml.Serialize(fs, tasks);
        }
        catch (Exception ex)
        {
            Console.WriteLine("сохранение XML: " + ex.Message);
            throw;
        }
    }

    public void LoadFromXml(string file)
    {
        try
        {
            if (!File.Exists(file))
            {
                Console.WriteLine("XML не найден: " + file);
                tasks.Clear();
                return;
            }

            var xml = new XmlSerializer(typeof(List<TaskItem>));

            using var fs = File.OpenRead(file);
            var list = xml.Deserialize(fs) as List<TaskItem> ?? new List<TaskItem>();
            CheckFileTasks(list);

            tasks.Clear();
            tasks.AddRange(list);
        }
        catch (Exception ex)
        {
            Console.WriteLine("при загрузке XML: " + ex.Message);
            throw;
        }
    }

    private static void CheckFileTasks(List<TaskItem> list)
    {
        if (list.Count == 0 || list.All(x => string.IsNullOrWhiteSpace(x.Name)))
        {
            Console.WriteLine("Ошибка: задачи в файле не найдены");
            throw new InvalidDataException("Задачи в файле не найдены. Возможно, выбран файл не от этого приложения.");
        }
    }

    private static string GetPriorityText(TaskPriority p)
    {
        return p switch
        {
            TaskPriority.Low => "Низкий Low",
            TaskPriority.High => "Высокий High",
            _ => "Средний Medium"
        };
    }

    private static string GetStatusText(TaskState s)
    {
        return s switch
        {
            TaskState.InProgress => "В процессе InProgress",
            TaskState.Completed => "Завершена Completed",
            _ => "Новая New"
        };
    }
}
