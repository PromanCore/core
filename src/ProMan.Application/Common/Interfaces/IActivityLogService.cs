using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Interfaces;

public interface IActivityLogService
{
    Task LogActivityAsync(Guid projectId, ActivityType type, string description, Guid performedBy, object? metadata = null);
}
