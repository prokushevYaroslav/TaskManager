namespace ProkushevServices;

public class TaskItem
{
    public Guid TaskId { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Note { get; set; } = "Без описания";
    public TaskPriority Level { get; set; } = TaskPriority.Low;
    public DateTime Deadline { get; set; } = DateTime.Today.AddDays(1);
    public TaskState State { get; set; } = TaskState.New;
}
