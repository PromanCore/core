using FluentAssertions;
using NSubstitute;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Features.Projects.Services;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Application.Tests.Features.Projects.Services;

public class ProjectAuthorizationServiceTests
{
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly ProjectAuthorizationService _service;

    public ProjectAuthorizationServiceTests()
    {
        _service = new ProjectAuthorizationService(_projectRepository);
    }

    [Fact]
    public async Task ValidateOwnershipAsync_Given_MissingProject_Should_ThrowNotFoundException()
    {
        var act = () => _service.ValidateOwnershipAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Project not found");
    }

    [Fact]
    public async Task ValidateOwnershipAsync_Given_DifferentOwner_Should_ThrowForbiddenException()
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            ProjectName = "Owner Project"
        };

        _projectRepository.GetByIdAsync(project.Id, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _service.ValidateOwnershipAsync(project.Id, Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task ValidateOwnershipAndNotArchivedAsync_Given_ArchivedProject_Should_ThrowBadRequestException()
    {
        var ownerId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            ProjectName = "Archived Project",
            Status = ProjectStatus.Archived,
            ArchivedAt = DateTime.UtcNow
        };

        _projectRepository.GetByIdAsync(project.Id, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _service.ValidateOwnershipAndNotArchivedAsync(project.Id, ownerId, CancellationToken.None);

        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Archived projects cannot be modified");
    }

    [Fact]
    public async Task ValidateOwnershipAndNotArchivedAsync_Given_MissingProject_Should_ThrowNotFoundException()
    {
        var act = () => _service.ValidateOwnershipAndNotArchivedAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("Project not found");
    }

    [Fact]
    public async Task ValidateOwnershipAndNotArchivedAsync_Given_DifferentOwner_Should_ThrowForbiddenException()
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            ProjectName = "Owner Project",
            Status = ProjectStatus.Active
        };

        _projectRepository.GetByIdAsync(project.Id, Arg.Any<CancellationToken>())
            .Returns(project);

        var act = () => _service.ValidateOwnershipAndNotArchivedAsync(project.Id, Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task ValidateOwnershipAndNotArchivedAsync_Given_ActiveProject_Should_ReturnProject()
    {
        var ownerId = Guid.NewGuid();
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            ProjectName = "Active Project",
            Status = ProjectStatus.Active
        };

        _projectRepository.GetByIdAsync(project.Id, Arg.Any<CancellationToken>())
            .Returns(project);

        var result = await _service.ValidateOwnershipAndNotArchivedAsync(project.Id, ownerId, CancellationToken.None);

        result.Should().BeSameAs(project);
    }
}
