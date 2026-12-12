namespace ProjectManagement;

public enum ProjectStatus { Planning, Active, OnHold, Completed }
public enum EmployeePosition { Developer, Manager, QA, Designer }
public enum TaskPriority { Low, Medium, High, Critical }
public enum TaskItemStatus { ToDo, InProgress, Review, Done }

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal Budget { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    public int? ManagerId { get; set; }
    public Employee? Manager { get; set; }

    public List<TaskItem> Tasks { get; set; } = new();
}

public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public EmployeePosition Position { get; set; }
    public DateTime HireDate { get; set; }

    public List<TaskItem> AssignedTasks { get; set; } = new();
    public List<Project> ManagedProjects { get; set; } = new();
}

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int? AssignedToId { get; set; }
    public Employee? AssignedTo { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public TaskItemStatus Status { get; set; } = TaskItemStatus.ToDo;

    public decimal EstimatedHours { get; set; }
    public decimal ActualHours { get; set; }

    public DateTime DueDate { get; set; }
    public DateTime CreatedDate { get; set; }
}
