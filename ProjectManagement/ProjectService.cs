using Microsoft.EntityFrameworkCore;

namespace ProjectManagement;

public class ProjectService
{
    private const decimal MaxLoadHours = 160m;

    private readonly AppDbContext _db;
    public ProjectService(AppDbContext db) => _db = db;

    private async Task<decimal> GetLoadAsync(int employeeId, int? excludeTaskId = null)
    {
        var sum = await _db.Tasks
            .Where(t => t.AssignedToId == employeeId
                     && t.Status != TaskItemStatus.Done
                     && t.Id != excludeTaskId)
            .SumAsync(t => (decimal?)t.EstimatedHours);
        return sum ?? 0m;
    }

    public async Task DismissEmployeeAsync(int employeeId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId)
                           ?? throw new InvalidOperationException("Сотрудник не найден");

            var tasks = await _db.Tasks
                .Include(t => t.Project)
                .Where(t => t.AssignedToId == employeeId && t.Status != TaskItemStatus.Done)
                .ToListAsync();

            var others = await _db.Employees
                .Where(e => e.Id != employeeId)
                .ToListAsync();

            var loadRows = await _db.Tasks
                .Where(t => t.AssignedToId != null
                         && t.AssignedToId != employeeId
                         && t.Status != TaskItemStatus.Done)
                .GroupBy(t => t.AssignedToId)
                .Select(g => new { EmployeeId = g.Key, Hours = g.Sum(t => t.EstimatedHours) })
                .ToListAsync();

            var loads = loadRows.ToDictionary(r => r.EmployeeId!.Value, r => r.Hours);

            foreach (var task in tasks.Where(t => t.Status == TaskItemStatus.InProgress))
            {
                var target = others
                    .Where(o => loads.GetValueOrDefault(o.Id) + task.EstimatedHours <= MaxLoadHours)
                    .OrderBy(o => o.Position != employee.Position)
                    .ThenBy(o => loads.GetValueOrDefault(o.Id))
                    .FirstOrDefault();

                if (target == null)
                    throw new InvalidOperationException(
                        $"Некому передать активную задачу \"{task.Title}\" ({task.EstimatedHours} ч)");

                task.AssignedToId = target.Id;
                loads[target.Id] = loads.GetValueOrDefault(target.Id) + task.EstimatedHours;
            }

            foreach (var task in tasks.Where(t => t.Status != TaskItemStatus.InProgress))
            {
                int? managerId = task.Project.ManagerId;
                task.AssignedToId = managerId == employeeId ? null : managerId;
            }

            await _db.SaveChangesAsync();

            _db.Employees.Remove(employee);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<Project> CreateProjectWithTasksAsync(Project project, List<TaskItem> initialTasks)
    {
        if (project.EndDate != null && project.EndDate <= project.StartDate)
            throw new InvalidOperationException("Дата окончания должна быть позже даты начала");

        if (project.Budget < 0)
            throw new InvalidOperationException("Бюджет не может быть отрицательным");

        if (project.ManagerId != null)
        {
            bool isManager = await _db.Employees.AnyAsync(e =>
                e.Id == project.ManagerId && e.Position == EmployeePosition.Manager);
            if (!isManager)
                throw new InvalidOperationException("Менеджер проекта не найден или не имеет должности Manager");
        }

        if (initialTasks.Any(t => t.EstimatedHours <= 0))
            throw new InvalidOperationException("EstimatedHours задачи должен быть больше 0");

        foreach (var task in initialTasks)
            project.Tasks.Add(task);

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();
        return project;
    }

    public async Task AssignTaskAsync(int taskId, int employeeId)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId)
                   ?? throw new InvalidOperationException("Задача не найдена");

        if (!await _db.Employees.AnyAsync(e => e.Id == employeeId))
            throw new InvalidOperationException("Сотрудник не найден");

        if (task.Status == TaskItemStatus.Done)
            throw new InvalidOperationException("Нельзя назначить завершённую задачу");

        decimal load = await GetLoadAsync(employeeId, excludeTaskId: taskId);

        if (load + task.EstimatedHours > MaxLoadHours)
            throw new InvalidOperationException(
                $"Перегрузка: сейчас {load} ч + задача {task.EstimatedHours} ч > лимит {MaxLoadHours} ч");

        task.AssignedToId = employeeId;
        await _db.SaveChangesAsync();
    }

    public async Task UpdateTaskStatusAsync(int taskId, TaskItemStatus newStatus, decimal hoursSpent = 0)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId)
                   ?? throw new InvalidOperationException("Задача не найдена");

        if (hoursSpent < 0)
            throw new InvalidOperationException("Затраченное время не может быть отрицательным");

        if (task.Status == TaskItemStatus.Done)
            throw new InvalidOperationException("Задача уже завершена");

        if (newStatus == TaskItemStatus.InProgress && task.AssignedToId == null)
            throw new InvalidOperationException("Нельзя начать работу над задачей без исполнителя");

        task.Status = newStatus;
        task.ActualHours += hoursSpent;

        if (newStatus == TaskItemStatus.Done && task.ActualHours <= 0)
            throw new InvalidOperationException("Укажите затраченное время перед завершением задачи");

        await _db.SaveChangesAsync();
    }

    public async Task DeleteProjectAsync(int projectId)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId)
                      ?? throw new InvalidOperationException("Проект не найден");

        bool hasActive = await _db.Tasks.AnyAsync(t =>
            t.ProjectId == projectId && t.Status == TaskItemStatus.InProgress);

        if (hasActive)
            throw new InvalidOperationException("В проекте есть активные задачи");

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
    }
}
