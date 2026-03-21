using ProMan.Application.Features.SuccessData.DTOs;

namespace ProMan.Application.Features.SuccessData.Services;

public interface ISuccessDataAvailabilityService
{
    Task<SuccessDataAvailabilityDto> GetAvailabilityAsync(Guid projectId, CancellationToken cancellationToken = default);
}
