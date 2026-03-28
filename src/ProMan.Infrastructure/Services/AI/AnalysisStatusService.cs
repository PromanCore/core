using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Infrastructure.Services.AI;

public class AnalysisStatusService : IAnalysisStatusService
{
    private readonly IAnalysisResultRepository _analysisResultRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AnalysisStatusService(IAnalysisResultRepository analysisResultRepository, IUnitOfWork unitOfWork)
    {
        _analysisResultRepository = analysisResultRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> IsAnalysisInProgressAsync(Guid projectId, AnalysisType type, Guid? memberId = null)
    {
        var analysis = await _analysisResultRepository.GetInProgressAsync(projectId, type, memberId);
        return analysis is not null;
    }

    public async Task<Guid> SetStatusInProgressAsync(Guid projectId, AnalysisType type, Guid? memberId = null)
    {
        var existingAnalysis = await _analysisResultRepository.GetInProgressAsync(projectId, type, memberId);
        if (existingAnalysis is not null)
            throw new ConflictException("Analysis is already in progress for this target.");

        var analysis = new AnalysisResult
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            MemberId = memberId,
            AnalysisType = type,
            Status = AnalysisStatus.InProgress,
            Version = await _analysisResultRepository.GetNextVersionAsync(projectId, type, memberId),
            ResultData = string.Empty,
            PartialResponse = false
        };

        await _analysisResultRepository.AddAsync(analysis);
        await _unitOfWork.SaveChangesAsync();

        return analysis.Id;
    }

    public async Task SetStatusCompletedAsync(Guid analysisId, string resultData, bool partialResponse, string? dataSourcesUsed)
    {
        var analysis = await _analysisResultRepository.GetByIdAsync(analysisId)
            ?? throw new NotFoundException("Analysis result not found");

        analysis.ResultData = resultData;
        analysis.PartialResponse = partialResponse;
        analysis.DataSourcesUsed = dataSourcesUsed;
        analysis.Status = AnalysisStatus.Completed;

        _analysisResultRepository.Update(analysis);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task SetStatusFailedAsync(Guid analysisId)
    {
        var analysis = await _analysisResultRepository.GetByIdAsync(analysisId)
            ?? throw new NotFoundException("Analysis result not found");

        analysis.Status = AnalysisStatus.Failed;

        _analysisResultRepository.Update(analysis);
        await _unitOfWork.SaveChangesAsync();
    }

    public Task<int> GetNextVersionAsync(Guid projectId, AnalysisType type, Guid? memberId = null)
    {
        return _analysisResultRepository.GetNextVersionAsync(projectId, type, memberId);
    }
}
