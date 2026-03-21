using ProMan.Application.Features.SuccessData.DTOs;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Features.SuccessData.Services;

public class SuccessDataAvailabilityService : ISuccessDataAvailabilityService
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public SuccessDataAvailabilityService(
        IProjectRepository projectRepository,
        IAnalysisResultRepository analysisResultRepository)
    {
        _projectRepository = projectRepository;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<SuccessDataAvailabilityDto> GetAvailabilityAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId, cancellationToken);
        var completedRiskAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(
            projectId,
            AnalysisType.Risk,
            null,
            cancellationToken);

        return new SuccessDataAvailabilityDto
        {
            TeamDataAvailable = (project?.TeamMemberCount ?? 0) > 0,
            RiskAnalysisAvailable = completedRiskAnalysis is not null
        };
    }
}
