using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Features.Dashboard.DTOs;
using ProMan.Domain.Enums;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceScopeFactory _serviceScopeFactory;

    public DashboardService(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
    }

    public async Task<DashboardDto> GetDashboardDataAsync(Guid projectId)
    {
        var projectOverviewTask = GetProjectOverviewAsync(projectId);
        var teamSummaryTask = GetTeamSummaryAsync(projectId);
        var teamOptimizationStatusTask = GetTeamOptimizationStatusAsync(projectId);
        var riskAnalysisStatusTask = GetRiskAnalysisStatusAsync(projectId);
        var successPredictionStatusTask = GetSuccessPredictionStatusAsync(projectId);
        var reportingSummaryTask = GetReportingSummaryAsync(projectId);
        var recentActivityTask = GetRecentActivityAsync(projectId);

        await Task.WhenAll(
            projectOverviewTask,
            teamSummaryTask,
            teamOptimizationStatusTask,
            riskAnalysisStatusTask,
            successPredictionStatusTask,
            reportingSummaryTask,
            recentActivityTask);

        return new DashboardDto
        {
            ProjectOverview = await projectOverviewTask,
            TeamSummary = await teamSummaryTask,
            TeamOptimizationStatus = await teamOptimizationStatusTask,
            RiskAnalysisStatus = await riskAnalysisStatusTask,
            SuccessPredictionStatus = await successPredictionStatusTask,
            ReportingSummary = await reportingSummaryTask,
            RecentActivity = await recentActivityTask
        };
    }

    private Task<ProjectOverviewDto> GetProjectOverviewAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var project = await dbContext.Projects
                .AsNoTracking()
                .Where(project => project.Id == projectId)
                .Select(project => new ProjectOverviewProjection
                {
                    ProjectId = project.Id,
                    ProjectName = project.ProjectName,
                    Status = project.Status,
                    ProjectType = project.ProjectType,
                    IndustryDomain = project.IndustryDomain,
                    StartDate = project.StartDate,
                    ExpectedEndDate = project.ExpectedEndDate,
                    CreatedAt = project.CreatedAt,
                    UpdatedAt = project.UpdatedAt
                })
                .FirstAsync();

            return new ProjectOverviewDto
            {
                ProjectId = project.ProjectId,
                ProjectName = project.ProjectName,
                Status = project.Status.ToString(),
                ProjectType = ToProjectType(project.ProjectType),
                IndustryDomain = project.IndustryDomain,
                StartDate = project.StartDate,
                ExpectedEndDate = project.ExpectedEndDate,
                CreatedAt = project.CreatedAt,
                UpdatedAt = project.UpdatedAt
            };
        });
    }

    private Task<TeamSummaryDto> GetTeamSummaryAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var members = await dbContext.TeamMembers
                .AsNoTracking()
                .Where(member => member.ProjectId == projectId)
                .Select(member => new TeamMemberSummaryProjection
                {
                    Role = member.Role,
                    ExperienceLevel = member.ExperienceLevel
                })
                .ToListAsync();

            var topSkills = await dbContext.Skills
                .AsNoTracking()
                .Where(skill => skill.Member.ProjectId == projectId)
                .GroupBy(skill => skill.SkillName)
                .Select(group => new TopSkillItemDto
                {
                    SkillName = group.Key,
                    MemberCount = group.Select(skill => skill.MemberId).Distinct().Count()
                })
                .OrderByDescending(item => item.MemberCount)
                .ThenBy(item => item.SkillName)
                .Take(5)
                .ToListAsync();

            return new TeamSummaryDto
            {
                TotalMembers = members.Count,
                RoleDistribution = members
                    .GroupBy(member => NormalizeRole(member.Role))
                    .Select(group => new RoleDistributionItemDto
                    {
                        Role = group.Key,
                        Count = group.Count()
                    })
                    .OrderByDescending(item => item.Count)
                    .ThenBy(item => item.Role)
                    .ToArray(),
                ExperienceLevelDistribution = members
                    .Where(member => member.ExperienceLevel.HasValue)
                    .GroupBy(member => member.ExperienceLevel!.Value)
                    .OrderBy(group => group.Key)
                    .Select(group => new ExperienceLevelDistributionItemDto
                    {
                        Level = group.Key.ToString(),
                        Count = group.Count()
                    })
                    .ToArray(),
                TopSkills = topSkills
            };
        });
    }

    private Task<TeamOptimizationStatusDto> GetTeamOptimizationStatusAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var hasTeamMembers = await dbContext.TeamMembers
                .AsNoTracking()
                .AnyAsync(member => member.ProjectId == projectId);

            var analyses = await GetAnalysesAsync(dbContext, projectId, AnalysisType.Team);

            if (!hasTeamMembers)
            {
                return new TeamOptimizationStatusDto
                {
                    TotalAnalysesPerformed = analyses.Count
                };
            }

            return BuildTeamOptimizationStatus(analyses);
        });
    }

    private Task<RiskAnalysisStatusDto> GetRiskAnalysisStatusAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var riskDataEntered = await dbContext.RiskInputData
                .AsNoTracking()
                .AnyAsync(riskInputData => riskInputData.ProjectId == projectId);

            var analyses = await GetAnalysesAsync(dbContext, projectId, AnalysisType.Risk);

            if (!riskDataEntered)
            {
                return new RiskAnalysisStatusDto
                {
                    RiskDataEntered = false,
                    TotalAnalysesPerformed = analyses.Count
                };
            }

            return BuildRiskAnalysisStatus(analyses, riskDataEntered);
        });
    }

    private Task<SuccessPredictionStatusDto> GetSuccessPredictionStatusAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var successDataEntered = await dbContext.SuccessInputData
                .AsNoTracking()
                .AnyAsync(successInputData => successInputData.ProjectId == projectId);

            var analyses = await GetAnalysesAsync(dbContext, projectId, AnalysisType.Success);

            if (!successDataEntered)
            {
                return new SuccessPredictionStatusDto
                {
                    SuccessDataEntered = false,
                    TotalPredictionsPerformed = analyses.Count
                };
            }

            return BuildSuccessPredictionStatus(analyses, successDataEntered);
        });
    }

    private Task<ReportingSummaryDto> GetReportingSummaryAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var reports = await dbContext.Reports
                .AsNoTracking()
                .Where(report => report.ProjectId == projectId)
                .Select(report => new ReportSummaryProjection
                {
                    ReportType = report.ReportType,
                    GeneratedAt = report.GeneratedAt
                })
                .ToListAsync();

            var reportsByType = new ReportsByTypeDto();
            foreach (var report in reports)
            {
                switch (report.ReportType)
                {
                    case ReportType.IndividualMember:
                        reportsByType.IndividualMember++;
                        break;
                    case ReportType.TeamOptimization:
                        reportsByType.TeamOptimization++;
                        break;
                    case ReportType.RiskAnalysis:
                        reportsByType.RiskAnalysis++;
                        break;
                    case ReportType.SuccessPrediction:
                        reportsByType.SuccessPrediction++;
                        break;
                    case ReportType.FullProjectSummary:
                        reportsByType.FullProjectSummary++;
                        break;
                }
            }

            return new ReportingSummaryDto
            {
                TotalReportsGenerated = reports.Count,
                ReportsByType = reportsByType,
                LatestReportDate = reports.Count == 0
                    ? null
                    : reports.Max(report => report.GeneratedAt)
            };
        });
    }

    private Task<IReadOnlyList<RecentActivityItemDto>> GetRecentActivityAsync(Guid projectId)
    {
        return ExecuteInScopeAsync(async dbContext =>
        {
            var activities = await dbContext.ActivityLogs
                .AsNoTracking()
                .Where(activity => activity.ProjectId == projectId)
                .OrderByDescending(activity => activity.Timestamp)
                .Take(10)
                .Select(activity => new RecentActivityProjection
                {
                    ActivityType = activity.ActivityType,
                    Description = activity.Description,
                    Timestamp = activity.Timestamp
                })
                .ToListAsync();

            return (IReadOnlyList<RecentActivityItemDto>)activities
                .Select(activity => new RecentActivityItemDto
                {
                    ActivityType = ToSnakeCase(activity.ActivityType.ToString()),
                    Description = activity.Description,
                    Timestamp = activity.Timestamp
                })
                .ToArray();
        });
    }

    private Task<T> ExecuteInScopeAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        return ExecuteCoreAsync(action);
    }

    private async Task<T> ExecuteCoreAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        await using var scope = _serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await action(dbContext);
    }

    private static async Task<List<AnalysisRecordProjection>> GetAnalysesAsync(
        ApplicationDbContext dbContext,
        Guid projectId,
        AnalysisType analysisType)
    {
        return await dbContext.AnalysisResults
            .AsNoTracking()
            .Where(analysis => analysis.ProjectId == projectId
                               && analysis.AnalysisType == analysisType
                               && analysis.MemberId == null)
            .OrderByDescending(analysis => analysis.Version)
            .ThenByDescending(analysis => analysis.UpdatedAt)
            .ThenByDescending(analysis => analysis.CreatedAt)
            .Select(analysis => new AnalysisRecordProjection
            {
                Id = analysis.Id,
                Status = analysis.Status,
                Version = analysis.Version,
                UpdatedAt = analysis.UpdatedAt,
                CreatedAt = analysis.CreatedAt,
                ResultData = analysis.ResultData,
                DataSourcesUsed = analysis.DataSourcesUsed
            })
            .ToListAsync();
    }

    private static TeamOptimizationStatusDto BuildTeamOptimizationStatus(
        IReadOnlyList<AnalysisRecordProjection> analyses)
    {
        var status = new TeamOptimizationStatusDto
        {
            TotalAnalysesPerformed = analyses.Count
        };

        if (analyses.Count == 0)
            return status;

        var latestCompleted = analyses.FirstOrDefault(analysis => analysis.Status == AnalysisStatus.Completed);
        if (latestCompleted is not null)
            status.LatestCompletedAnalysisId = latestCompleted.Id;

        var latestInProgress = analyses
            .Where(analysis => analysis.Status == AnalysisStatus.InProgress)
            .OrderByDescending(analysis => analysis.Version)
            .ThenByDescending(analysis => analysis.UpdatedAt)
            .FirstOrDefault();

        if (latestInProgress is not null)
        {
            status.Status = "in_progress";
            status.LatestAnalysisDate = latestInProgress.UpdatedAt;
            status.LatestAnalysisVersion = latestInProgress.Version;
            return status;
        }

        var latestAnalysis = analyses[0];
        if (latestAnalysis.Status == AnalysisStatus.Failed)
        {
            status.Status = "failed";
            status.LatestAnalysisDate = latestAnalysis.UpdatedAt;
            status.LatestAnalysisVersion = latestAnalysis.Version;
            return status;
        }

        if (latestCompleted is null)
            return status;

        status.Status = "completed";
        status.LatestAnalysisDate = latestCompleted.UpdatedAt;
        status.LatestAnalysisVersion = latestCompleted.Version;
        status.LatestTeamHighlights = ParseTeamHighlights(latestCompleted.ResultData);

        return status;
    }

    private static RiskAnalysisStatusDto BuildRiskAnalysisStatus(
        IReadOnlyList<AnalysisRecordProjection> analyses,
        bool riskDataEntered)
    {
        var status = new RiskAnalysisStatusDto
        {
            RiskDataEntered = riskDataEntered,
            TotalAnalysesPerformed = analyses.Count
        };

        if (analyses.Count == 0)
            return status;

        var latestInProgress = analyses
            .Where(analysis => analysis.Status == AnalysisStatus.InProgress)
            .OrderByDescending(analysis => analysis.Version)
            .ThenByDescending(analysis => analysis.UpdatedAt)
            .FirstOrDefault();

        if (latestInProgress is not null)
        {
            status.Status = "in_progress";
            status.LatestAnalysisDate = latestInProgress.UpdatedAt;
            status.LatestAnalysisVersion = latestInProgress.Version;
            return status;
        }

        var latestAnalysis = analyses[0];
        if (latestAnalysis.Status == AnalysisStatus.Failed)
        {
            status.Status = "failed";
            status.LatestAnalysisDate = latestAnalysis.UpdatedAt;
            status.LatestAnalysisVersion = latestAnalysis.Version;
            return status;
        }

        var latestCompleted = analyses.FirstOrDefault(analysis => analysis.Status == AnalysisStatus.Completed);
        if (latestCompleted is null)
            return status;

        status.Status = "completed";
        status.LatestAnalysisDate = latestCompleted.UpdatedAt;
        status.LatestAnalysisVersion = latestCompleted.Version;
        status.LatestRiskHighlights = ParseRiskHighlights(latestCompleted.ResultData);

        return status;
    }

    private static SuccessPredictionStatusDto BuildSuccessPredictionStatus(
        IReadOnlyList<AnalysisRecordProjection> analyses,
        bool successDataEntered)
    {
        var status = new SuccessPredictionStatusDto
        {
            SuccessDataEntered = successDataEntered,
            TotalPredictionsPerformed = analyses.Count
        };

        if (analyses.Count == 0)
            return status;

        var latestInProgress = analyses
            .Where(analysis => analysis.Status == AnalysisStatus.InProgress)
            .OrderByDescending(analysis => analysis.Version)
            .ThenByDescending(analysis => analysis.UpdatedAt)
            .FirstOrDefault();

        if (latestInProgress is not null)
        {
            status.Status = "in_progress";
            status.LatestPredictionDate = latestInProgress.UpdatedAt;
            status.LatestPredictionVersion = latestInProgress.Version;
            return status;
        }

        var latestAnalysis = analyses[0];
        if (latestAnalysis.Status == AnalysisStatus.Failed)
        {
            status.Status = "failed";
            status.LatestPredictionDate = latestAnalysis.UpdatedAt;
            status.LatestPredictionVersion = latestAnalysis.Version;
            return status;
        }

        var latestCompleted = analyses.FirstOrDefault(analysis => analysis.Status == AnalysisStatus.Completed);
        if (latestCompleted is null)
            return status;

        status.Status = "completed";
        status.LatestPredictionDate = latestCompleted.UpdatedAt;
        status.LatestPredictionVersion = latestCompleted.Version;
        status.LatestPredictionHighlights = ParseSuccessPredictionHighlights(
            latestCompleted.ResultData,
            latestCompleted.DataSourcesUsed);

        return status;
    }

    private static LatestTeamHighlightsDto? ParseTeamHighlights(string? resultData)
    {
        var payload = Deserialize<TeamAnalysisResponseDto>(resultData);
        if (payload is null)
            return null;

        return new LatestTeamHighlightsDto
        {
            TeamStrengths = payload.TeamStrengths
                .Where(strength => !string.IsNullOrWhiteSpace(strength))
                .Take(3)
                .ToArray(),
            TopGaps = payload.CapabilityGaps
                .Select(gap => gap.GapName)
                .Where(gapName => !string.IsNullOrWhiteSpace(gapName))
                .Take(3)
                .Cast<string>()
                .ToArray()
        };
    }

    private static LatestRiskHighlightsDto? ParseRiskHighlights(string? resultData)
    {
        var payload = Deserialize<RiskAnalysisResponseDto>(resultData);
        if (payload is null)
            return null;

        var risksByLevel = new RisksByLevelDto();
        foreach (var risk in payload.IdentifiedRisks)
        {
            switch (NormalizeRiskLevel(risk.Level))
            {
                case "critical":
                    risksByLevel.Critical++;
                    break;
                case "high":
                    risksByLevel.High++;
                    break;
                case "medium":
                    risksByLevel.Medium++;
                    break;
                case "low":
                    risksByLevel.Low++;
                    break;
            }
        }

        return new LatestRiskHighlightsDto
        {
            RiskHealthScore = payload.OverallRiskHealthScore,
            TotalRisksIdentified = payload.IdentifiedRisks.Count,
            RisksByLevel = risksByLevel,
            TopRisks = payload.IdentifiedRisks
                .Where(risk => !string.IsNullOrWhiteSpace(risk.RiskName))
                .OrderByDescending(risk => GetRiskSeverityOrder(risk.Level))
                .Take(3)
                .Select(risk => new RiskHighlightItemDto
                {
                    Name = risk.RiskName!,
                    Level = risk.Level ?? string.Empty
                })
                .ToArray()
        };
    }

    private static LatestPredictionHighlightsDto? ParseSuccessPredictionHighlights(
        string? resultData,
        string? dataSourcesUsed)
    {
        var payload = Deserialize<SuccessPredictionResponseDto>(resultData);
        if (payload is null)
            return null;

        return new LatestPredictionHighlightsDto
        {
            SuccessProbability = payload.SuccessProbability,
            ConfidenceLevel = payload.ConfidenceLevel,
            TopSuccessFactors = payload.KeySuccessFactors
                .Select(factor => factor.Factor)
                .Where(factor => !string.IsNullOrWhiteSpace(factor))
                .Take(3)
                .Cast<string>()
                .ToArray(),
            TopRiskFactors = payload.KeyRiskFactors
                .Select(factor => factor.Factor)
                .Where(factor => !string.IsNullOrWhiteSpace(factor))
                .Take(3)
                .Cast<string>()
                .ToArray(),
            DataSourcesUsed = ParseSuccessDataSources(dataSourcesUsed)
        };
    }

    private static SuccessPredictionDataSourcesSummaryDto ParseSuccessDataSources(string? dataSourcesUsed)
    {
        var payload = Deserialize<SuccessPredictionDataSourcesPayload>(dataSourcesUsed);
        if (payload is null)
            return new SuccessPredictionDataSourcesSummaryDto();

        return new SuccessPredictionDataSourcesSummaryDto
        {
            TeamData = payload.TeamData,
            RiskData = payload.RiskData
        };
    }

    private static T? Deserialize<T>(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(value, JsonOptions);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string NormalizeRole(string? role)
    {
        return string.IsNullOrWhiteSpace(role) ? "Unassigned" : role.Trim();
    }

    private static string? ToProjectType(ProjectType? projectType)
    {
        return projectType switch
        {
            null => null,
            ProjectType.AiMl => "AI/ML",
            _ => projectType.Value.ToString()
        };
    }

    private static string NormalizeRiskLevel(string? level)
    {
        return level?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    private static int GetRiskSeverityOrder(string? level)
    {
        return NormalizeRiskLevel(level) switch
        {
            "critical" => 4,
            "high" => 3,
            "medium" => 2,
            "low" => 1,
            _ => 0
        };
    }

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var characters = new List<char>(value.Length + 5);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character) && index > 0)
                characters.Add('_');

            characters.Add(char.ToLowerInvariant(character));
        }

        return new string(characters.ToArray());
    }

    private sealed class ProjectOverviewProjection
    {
        public Guid ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public ProjectStatus Status { get; set; }
        public ProjectType? ProjectType { get; set; }
        public string? IndustryDomain { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? ExpectedEndDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    private sealed class TeamMemberSummaryProjection
    {
        public string? Role { get; set; }
        public ExperienceLevel? ExperienceLevel { get; set; }
    }

    private sealed class AnalysisRecordProjection
    {
        public Guid Id { get; set; }
        public AnalysisStatus Status { get; set; }
        public int Version { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ResultData { get; set; } = string.Empty;
        public string? DataSourcesUsed { get; set; }
    }

    private sealed class ReportSummaryProjection
    {
        public ReportType ReportType { get; set; }
        public DateTime GeneratedAt { get; set; }
    }

    private sealed class RecentActivityProjection
    {
        public ActivityType ActivityType { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    private sealed class SuccessPredictionDataSourcesPayload
    {
        public bool TeamData { get; set; }
        public bool RiskData { get; set; }
    }
}
// Dashboard aggregation
