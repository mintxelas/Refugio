using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

public interface ITaskService
{
    Task<List<ShelterTaskDto>> GetTasksAsync(bool includeCompleted = false);
    Task<ShelterTaskDto> CreateAsync(CreateTask command);
    Task<bool> CompleteAsync(int id);
    Task<bool> DeleteAsync(int id);
}

public class TaskService(IShelterTaskRepository tasks, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), ITaskService
{
    public async Task<List<ShelterTaskDto>> GetTasksAsync(bool includeCompleted = false)
        => (await tasks.GetAllAsync(includeCompleted)).Select(t => t.ToDto()).ToList();

    public async Task<ShelterTaskDto> CreateAsync(CreateTask command)
    {
        var task = ShelterTask.Create(
            command.Title, command.DueDateTime, command.Notes,
            command.Location, command.AssignedVolunteerId);
        tasks.Add(task);
        await UnitOfWork.SaveChangesAsync();
        return task.ToDto();
    }

    public async Task<bool> CompleteAsync(int id)
    {
        var task = await tasks.GetAsync(id);
        if (task is null) return false;
        task.Complete();
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>Tasks have no restore or purge, so a delete removes the row for good.</summary>
    public Task<bool> DeleteAsync(int id) => HardDeleteAsync(() => tasks.GetAsync(id), tasks.Remove);
}
