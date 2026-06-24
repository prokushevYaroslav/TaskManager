using ProkushevServices;

namespace Tests
{
    public class TaskServiceTests
    {
        [Fact]
        public void JsonFile_LoadsSavedTask()
        {
            var file = Path.Combine(Path.GetTempPath(), "tasks_test.json");
            var wrongFile = Path.Combine(Path.GetTempPath(), "wrong_tasks_test.json");
            var service = new TaskManagerService();
            service.AddTask("Сохранение JSON", "Пробная запись", TaskPriority.Low, DateTime.Today, TaskState.New);

            service.SaveToJson(file);
            File.WriteAllText(wrongFile, "[{\"wrong\":\"data\"}]");

            var secondService = new TaskManagerService();
            secondService.LoadFromJson(file);

            Assert.Single(secondService.Tasks);
            Assert.Equal("Сохранение JSON", secondService.Tasks[0].Name);
            Assert.Throws<InvalidDataException>(() => secondService.LoadFromJson(wrongFile));
        }

        [Fact]
        public void NewTask_AppearsInList()
        {
            var service = new TaskManagerService();

            service.AddTask("Подготовить отчет", "Заполнить титульный лист", TaskPriority.High, DateTime.Today, TaskState.New);

            Assert.Single(service.Tasks);
            Assert.Equal("Подготовить отчет", service.Tasks[0].Name);
            Assert.Equal(TaskPriority.High, service.Tasks[0].Level);
        }

        [Fact]
        public void Delete_RemovesSelectedTask()
        {
            var service = new TaskManagerService();
            var task = service.AddTask("Лишняя задача", "", TaskPriority.Low, DateTime.Today, TaskState.New);

            var deleted = service.DeleteTask(task.TaskId);

            Assert.True(deleted);
            Assert.Empty(service.Tasks);
        }

        [Fact]
        public void Search_ChecksDescriptionText()
        {
            var service = new TaskManagerService();
            service.AddTask("Проверить список", "Посмотреть старые записи", TaskPriority.Low, DateTime.Today, TaskState.New);
            service.AddTask("Заполнить практику", "Добавить описание работы", TaskPriority.High, new DateTime(2031, 7, 15), TaskState.InProgress);

            var byDescription = service.Search("описание");
            var byPriority = service.Search("Высокий");
            var byStatus = service.Search("процессе");
            var byDate = service.Search("2031");

            Assert.Single(byDescription);
            Assert.Single(byPriority);
            Assert.Single(byStatus);
            Assert.Single(byDate);
            Assert.Equal("Заполнить практику", byDescription[0].Name);
            Assert.Equal("Заполнить практику", byPriority[0].Name);
            Assert.Equal("Заполнить практику", byStatus[0].Name);
            Assert.Equal("Заполнить практику", byDate[0].Name);
        }

        [Fact]
        public void XmlFile_LoadsSavedTask()
        {
            var file = Path.Combine(Path.GetTempPath(), "tasks_test.xml");
            var service = new TaskManagerService();
            service.AddTask("Сохранение XML", "Запись для файла", TaskPriority.Low, DateTime.Today, TaskState.Completed);

            service.SaveToXml(file);

            var secondService = new TaskManagerService();
            secondService.LoadFromXml(file);

            Assert.Single(secondService.Tasks);
            Assert.Equal("Сохранение XML", secondService.Tasks[0].Name);
            Assert.Equal(TaskState.Completed, secondService.Tasks[0].State);
        }

        [Fact]
        public void Edit_ChangesTaskFields()
        {
            var service = new TaskManagerService();
            var task = service.AddTask("Старый пункт", "Черновое описание", TaskPriority.Low, DateTime.Today, TaskState.New);

            var updated = service.UpdateTask(task.TaskId, "Исправленный пункт", "Новое описание", TaskPriority.High, DateTime.Today.AddDays(1), TaskState.InProgress);

            Assert.True(updated);
            Assert.Equal("Исправленный пункт", service.Tasks[0].Name);
            Assert.Equal(TaskState.InProgress, service.Tasks[0].State);
        }

        [Fact]
        public void StatusFilter_ShowsCompletedOnly()
        {
            var service = new TaskManagerService();
            service.AddTask("Черновик формы", "", TaskPriority.Low, DateTime.Today, TaskState.New);
            service.AddTask("Готовая запись", "", TaskPriority.Low, DateTime.Today, TaskState.Completed);

            var result = service.FilterByStatus(TaskState.Completed);

            Assert.Single(result);
            Assert.Equal(TaskState.Completed, result[0].State);
        }
    }
}
