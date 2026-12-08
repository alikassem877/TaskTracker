
namespace TaskTracker.Models;

public class Project
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TaskItem> Tasks { get; set; } = [];
}
