using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;
using ProMan.Infrastructure.Services.AI;

namespace ProMan.Infrastructure.Tests.Services.AI;

public class AnalysisStatusServiceTests
{
    private readonly IAnalysisResultRepository _analysisResultRepository = Substitute.For<IAnalysisResultRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AnalysisStatusService _service;

    public AnalysisStatusServiceTests()
    {
        _service = new AnalysisStatusService(_analysisResultRepository, _unitOfWork);
    }

    [Fact]
    public async Task SetStatusInProgressAsync_ShouldCreateNewAnalysisResult()
    {
        AnalysisResult? captured = null;
        _analysisResultRepository.GetNextVersionAsync(Arg.Any<Guid>(), AnalysisType.Team, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(3);
        _analysisResultRepository.AddAsync(Arg.Do<AnalysisResult>(result => captured = result), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(callInfo.Arg<AnalysisResult>()));

        var analysisId = await _service.SetStatusInProgressAsync(Guid.NewGuid(), AnalysisType.Team);

        analysisId.Should().NotBeEmpty();
        captured.Should().NotBeNull();
        captured!.Status.Should().Be(AnalysisStatus.InProgress);
        captured.Version.Should().Be(3);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetStatusInProgressAsync_GivenExistingInProgressAnalysis_ShouldThrowConflictException()
    {
        _analysisResultRepository.GetInProgressAsync(Arg.Any<Guid>(), AnalysisType.Team, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(new AnalysisResult { Status = AnalysisStatus.InProgress });

        var act = () => _service.SetStatusInProgressAsync(Guid.NewGuid(), AnalysisType.Team);

        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("Analysis is already in progress for this target.");
    }

    [Fact]
    public async Task SetStatusCompletedAsync_ShouldUpdateAnalysisResult()
    {
        var analysis = new AnalysisResult
        {
            Id = Guid.NewGuid(),
            Status = AnalysisStatus.InProgress
        };

        _analysisResultRepository.GetByIdAsync(analysis.Id, Arg.Any<CancellationToken>())
            .Returns(analysis);

        await _service.SetStatusCompletedAsync(analysis.Id, "{\"summary\":\"done\"}", true, "provider:openai");

        analysis.Status.Should().Be(AnalysisStatus.Completed);
        analysis.PartialResponse.Should().BeTrue();
        analysis.DataSourcesUsed.Should().Be("provider:openai");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetStatusFailedAsync_GivenMissingAnalysis_ShouldThrowNotFoundException()
    {
        var act = () => _service.SetStatusFailedAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Analysis result not found");
    }

    [Fact]
    public async Task IsAnalysisInProgressAsync_ShouldReflectRepositoryState()
    {
        _analysisResultRepository.GetInProgressAsync(Arg.Any<Guid>(), AnalysisType.Risk, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(new AnalysisResult { Status = AnalysisStatus.InProgress });

        var result = await _service.IsAnalysisInProgressAsync(Guid.NewGuid(), AnalysisType.Risk);

        result.Should().BeTrue();
    }
}
