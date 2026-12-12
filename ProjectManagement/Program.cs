using ProjectManagement;

using var db = new AppDbContext();
await db.Database.EnsureCreatedAsync();

var service = new ProjectService(db);

var anna = new Employee { FullName = "Анна Смирнова", Email = "anna@corp.ru", Position = EmployeePosition.Manager,   HireDate = DateTime.UtcNow };
var ivan = new Employee { FullName = "Иван Петров",   Email = "ivan@corp.ru", Position = EmployeePosition.Developer, HireDate = DateTime.UtcNow };
var petr = new Employee { FullName = "Пётр Сидоров",  Email = "petr@corp.ru", Position = EmployeePosition.Developer, HireDate = DateTime.UtcNow };

db.Employees.AddRange(anna, ivan, petr);
await db.SaveChangesAsync();

var project = await service.CreateProjectWithTasksAsync(
    new Project
    {
        Name = "Новый сайт",
        Description = "Разработка корпоративного сайта",
        StartDate = DateTime.UtcNow,
        EndDate = DateTime.UtcNow.AddMonths(3),
        Budget = 500_000m,
        ManagerId = anna.Id
    },
    new List<TaskItem>
    {
        new() { Title = "API",     Description = "Бэкенд",   Priority = TaskPriority.High,   EstimatedHours = 40, DueDate = DateTime.UtcNow.AddDays(14) },
        new() { Title = "Вёрстка", Description = "Фронтенд", Priority = TaskPriority.Medium, EstimatedHours = 30, DueDate = DateTime.UtcNow.AddDays(21) }
    });

var taskApi = project.Tasks[0];
var taskView = project.Tasks[1];

await service.AssignTaskAsync(taskApi.Id, ivan.Id);
await service.AssignTaskAsync(taskView.Id, ivan.Id);
await service.UpdateTaskStatusAsync(taskApi.Id, TaskItemStatus.InProgress, hoursSpent: 5);

await service.DismissEmployeeAsync(ivan.Id);

Console.WriteLine("Готово: API -> Пётр, Вёрстка -> менеджер Анна");
