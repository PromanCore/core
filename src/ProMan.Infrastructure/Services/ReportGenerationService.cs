using System.Text.Json;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Application.Common.Models.Reports;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Infrastructure.Services;

public class ReportGenerationService : IReportGenerationService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IRiskInputDataRepository _riskInputDataRepository;
    private readonly ISuccessInputDataRepository _successInputDataRepository;
    private readonly IAnalysisResultRepository _analysisResultRepository;

    public ReportGenerationService(
        IProjectRepository projectRepository,
        ITeamMemberRepository teamMemberRepository,
        IRiskInputDataRepository riskInputDataRepository,
        ISuccessInputDataRepository successInputDataRepository,
        IAnalysisResultRepository analysisResultRepository)
    {
        _projectRepository = projectRepository;
        _teamMemberRepository = teamMemberRepository;
        _riskInputDataRepository = riskInputDataRepository;
        _successInputDataRepository = successInputDataRepository;
        _analysisResultRepository = analysisResultRepository;
    }

    public async Task<ReportContentDto> GenerateReportAsync(
        Guid projectId,
        ReportType type,
        Guid? memberId,
        User currentUser,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId, cancellationToken)
            ?? throw new NotFoundException("Project not found");

        return type switch
        {
            ReportType.IndividualMember => await GenerateIndividualMemberReportAsync(
                project,
                memberId ?? throw new BadRequestException("Member ID is required"),
                currentUser,
                cancellationToken),
            ReportType.TeamOptimization => await GenerateTeamOptimizationReportAsync(project, currentUser, cancellationToken),
            ReportType.RiskAnalysis => await GenerateRiskAnalysisReportAsync(project, currentUser, cancellationToken),
            ReportType.SuccessPrediction => await GenerateSuccessPredictionReportAsync(project, currentUser, cancellationToken),
            ReportType.FullProjectSummary => await GenerateFullProjectSummaryReportAsync(project, currentUser, cancellationToken),
            _ => throw new BadRequestException("Unsupported report type")
        };
    }

    private async Task<ReportContentDto> GenerateIndividualMemberReportAsync(
        Project project,
        Guid memberId,
        User currentUser,
        CancellationToken cancellationToken)
    {
        var member = await _teamMemberRepository.GetByIdWithProjectCheckAsync(memberId, project.Id, cancellationToken)
            ?? throw new NotFoundException("Team member not found in this project");
        var analysis = await _analysisResultRepository.GetLatestCompletedAsync(
            project.Id,
            AnalysisType.Individual,
            memberId,
            cancellationToken)
            ?? throw new BadRequestException("No individual analysis exists for this team member. Please run an analysis first");
        var payload = DeserializePayload<IndividualAnalysisResponseDto>(analysis.ResultData);

        var inputSummary = new
        {
            memberName = member.Name,
            role = member.Role,
            experienceLevel = ToContractValue(member.ExperienceLevel),
            skills = member.Skills
                .OrderBy(skill => skill.SkillName)
                .Select(skill => new
                {
                    skillName = skill.SkillName,
                    proficiencyLevel = ToContractValue(skill.ProficiencyLevel)
                })
                .ToArray(),
            notesCount = member.FollowUpNotes.Count
        };

        var analysisResults = new
        {
            skillsAdequacyAssessment = payload.SkillsAdequacyAssessment,
            roleFitEvaluation = payload.RoleFitEvaluation,
            performancePotential = payload.PerformancePotential,
            developmentRecommendations = payload.DevelopmentRecommendations,
            confidenceLevel = payload.ConfidenceLevel,
            summary = payload.Summary
        };

        var recommendations = payload.DevelopmentRecommendations
            .Select(recommendation => new ReportRecommendationDto
            {
                Priority = recommendation.Priority,
                Recommendation = recommendation.Recommendation ?? string.Empty,
                ExpectedImpact = recommendation.ExpectedImpact,
                Category = ClassifyIndividualRecommendation(recommendation)
            })
            .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation.Recommendation))
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ToArray();

        var metadata = new
        {
            analysisVersion = analysis.Version,
            analysisTimestamp = analysis.UpdatedAt,
            dataSourcesUsed = new { },
            partialResponse = analysis.PartialResponse
        };

        return CreateReportContent(
            project,
            ReportType.IndividualMember,
            currentUser,
            ReportJsonHelper.ToElement(inputSummary),
            ReportJsonHelper.ToElement(analysisResults),
            recommendations,
            ReportJsonHelper.ToElement(metadata),
            member.Id,
            member.Name);
    }

    private async Task<ReportContentDto> GenerateTeamOptimizationReportAsync(
        Project project,
        User currentUser,
        CancellationToken cancellationToken)
    {
        var analysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Team, null, cancellationToken)
            ?? throw new BadRequestException("No Team Optimization analysis exists for this project. Please run the analysis first");
        var payload = DeserializePayload<TeamAnalysisResponseDto>(analysis.ResultData);
        var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(project.Id, cancellationToken);

        var inputSummary = new
        {
            teamSize = teamMembers.Count,
            roleDistribution = teamMembers
                .GroupBy(member => string.IsNullOrWhiteSpace(member.Role) ? "Unspecified" : member.Role.Trim(), StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key)
                .Select(group => new
                {
                    role = group.Key,
                    count = group.Count()
                })
                .ToArray()
        };

        var analysisResults = new
        {
            compositionBalance = payload.TeamCompositionBalance,
            skillCoverage = payload.SkillCoverageAnalysis,
            capabilityGaps = payload.CapabilityGaps,
            teamStrengths = payload.TeamStrengths,
            optimizationRecommendations = payload.OptimizationRecommendations,
            confidenceLevel = payload.ConfidenceLevel,
            summary = payload.Summary
        };

        var recommendations = payload.OptimizationRecommendations
            .Select(recommendation => new ReportRecommendationDto
            {
                Priority = recommendation.Priority,
                Recommendation = recommendation.Recommendation ?? string.Empty,
                ExpectedImpact = recommendation.ExpectedImpact,
                Category = ClassifyTeamRecommendation(recommendation)
            })
            .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation.Recommendation))
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ToArray();

        var metadata = new
        {
            analysisVersion = analysis.Version,
            analysisTimestamp = analysis.UpdatedAt,
            dataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            partialResponse = analysis.PartialResponse
        };

        return CreateReportContent(
            project,
            ReportType.TeamOptimization,
            currentUser,
            ReportJsonHelper.ToElement(inputSummary),
            ReportJsonHelper.ToElement(analysisResults),
            recommendations,
            ReportJsonHelper.ToElement(metadata));
    }

    private async Task<ReportContentDto> GenerateRiskAnalysisReportAsync(
        Project project,
        User currentUser,
        CancellationToken cancellationToken)
    {
        var analysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Risk, null, cancellationToken)
            ?? throw new BadRequestException("No Risk Analysis analysis exists for this project. Please run the analysis first");
        var payload = DeserializePayload<RiskAnalysisResponseDto>(analysis.ResultData);
        var riskInputData = await _riskInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken)
            ?? throw new BadRequestException("No risk data found for this project. Please enter risk data first");

        var inputSummary = new
        {
            projectSize = ToContractValue(riskInputData.ProjectSize),
            projectType = ToContractValue(riskInputData.ProjectType),
            industryDomain = riskInputData.IndustryDomain,
            budgetRange = ToContractValue(riskInputData.BudgetRange),
            timelineDuration = ToContractValue(riskInputData.TimelineDuration),
            resourceAvailability = ToContractValue(riskInputData.ResourceAvailability),
            teamExperienceLevel = ToContractValue(riskInputData.TeamExperienceLevel),
            technologyComplexity = ToContractValue(riskInputData.TechnologyComplexity),
            externalDependenciesCount = riskInputData.ExternalDependenciesCount
        };

        var analysisResults = new
        {
            overallRiskHealthScore = payload.OverallRiskHealthScore,
            totalRisksIdentified = payload.IdentifiedRisks.Count,
            risksByLevel = new
            {
                critical = payload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "Critical", StringComparison.OrdinalIgnoreCase)),
                high = payload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "High", StringComparison.OrdinalIgnoreCase)),
                medium = payload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "Medium", StringComparison.OrdinalIgnoreCase)),
                low = payload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "Low", StringComparison.OrdinalIgnoreCase))
            },
            identifiedRisks = payload.IdentifiedRisks.Select(risk => new
            {
                riskName = risk.RiskName,
                level = risk.Level,
                category = risk.Category,
                likelihood = risk.Likelihood,
                impact = risk.Impact,
                description = risk.Description,
                mitigationRecommendation = risk.MitigationRecommendation
            }).ToArray(),
            predictiveWarnings = payload.PredictiveWarnings,
            summaryAndRecommendations = payload.SummaryAndRecommendations,
            summary = payload.SummaryAndRecommendations.Summary
        };

        var recommendations = payload.SummaryAndRecommendations.ActionableRecommendations
            .Select(recommendation => new ReportRecommendationDto
            {
                Priority = recommendation.Priority,
                Recommendation = recommendation.Recommendation ?? string.Empty,
                ExpectedImpact = recommendation.ExpectedImpact,
                Category = ClassifyRiskRecommendation(recommendation, payload.IdentifiedRisks)
            })
            .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation.Recommendation))
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ToArray();

        var metadata = new
        {
            analysisVersion = analysis.Version,
            analysisTimestamp = analysis.UpdatedAt,
            dataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            partialResponse = analysis.PartialResponse
        };

        return CreateReportContent(
            project,
            ReportType.RiskAnalysis,
            currentUser,
            ReportJsonHelper.ToElement(inputSummary),
            ReportJsonHelper.ToElement(analysisResults),
            recommendations,
            ReportJsonHelper.ToElement(metadata));
    }

    private async Task<ReportContentDto> GenerateSuccessPredictionReportAsync(
        Project project,
        User currentUser,
        CancellationToken cancellationToken)
    {
        var analysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Success, null, cancellationToken)
            ?? throw new BadRequestException("No Success Prediction analysis exists for this project. Please run the analysis first");
        var payload = DeserializePayload<SuccessPredictionResponseDto>(analysis.ResultData);
        var successInputData = await _successInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken)
            ?? throw new BadRequestException("No success prediction data found for this project. Please enter data first");

        var inputSummary = new
        {
            projectGoalsClarity = successInputData.ProjectGoalsClarity,
            requirementsStability = successInputData.RequirementsStability,
            stakeholderInvolvement = ToContractValue(successInputData.StakeholderInvolvement),
            teamCapabilityAlignment = successInputData.TeamCapabilityAlignment,
            toolTechnologyReadiness = successInputData.ToolTechnologyReadiness,
            riskMitigationPlanning = ToContractValue(successInputData.RiskMitigationPlanning),
            historicalPerformance = ToContractValue(successInputData.HistoricalPerformance),
            expectedKPIs = successInputData.ExpectedKPIs
                .OrderBy(kpi => kpi.KpiName)
                .Select(kpi => new
                {
                    kpiName = kpi.KpiName,
                    targetValue = kpi.TargetValue,
                    unit = kpi.Unit
                })
                .ToArray(),
            qualityBenchmarks = successInputData.QualityBenchmarks
        };

        var analysisResults = new
        {
            successProbability = payload.SuccessProbability,
            confidenceLevel = payload.ConfidenceLevel,
            keySuccessFactors = payload.KeySuccessFactors,
            keyRiskFactors = payload.KeyRiskFactors,
            improvementRecommendations = payload.ImprovementRecommendations,
            expectedDeliveryConfidence = payload.ExpectedDeliveryConfidence,
            summary = payload.Summary
        };

        var recommendations = payload.ImprovementRecommendations
            .Select(recommendation => new ReportRecommendationDto
            {
                Priority = recommendation.Priority,
                Recommendation = recommendation.Recommendation ?? string.Empty,
                ExpectedImpact = recommendation.ExpectedImpactOnSuccess,
                Category = ClassifySuccessRecommendation(recommendation)
            })
            .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation.Recommendation))
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ToArray();

        var metadata = new
        {
            analysisVersion = analysis.Version,
            analysisTimestamp = analysis.UpdatedAt,
            dataSourcesUsed = ParseDataSources(analysis.DataSourcesUsed),
            partialResponse = analysis.PartialResponse
        };

        return CreateReportContent(
            project,
            ReportType.SuccessPrediction,
            currentUser,
            ReportJsonHelper.ToElement(inputSummary),
            ReportJsonHelper.ToElement(analysisResults),
            recommendations,
            ReportJsonHelper.ToElement(metadata));
    }

    private async Task<ReportContentDto> GenerateFullProjectSummaryReportAsync(
        Project project,
        User currentUser,
        CancellationToken cancellationToken)
    {
        var teamAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Team, null, cancellationToken);
        var riskAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Risk, null, cancellationToken);
        var successAnalysis = await _analysisResultRepository.GetLatestCompletedAsync(project.Id, AnalysisType.Success, null, cancellationToken);

        if (teamAnalysis is null && riskAnalysis is null && successAnalysis is null)
            throw new BadRequestException("No analyses available for this project. Please complete at least one analysis before generating a summary report");

        var teamMembers = await _teamMemberRepository.GetAllByProjectAsync(project.Id, cancellationToken);
        var riskInputData = await _riskInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken);
        var successInputData = await _successInputDataRepository.GetByProjectIdAsync(project.Id, cancellationToken);

        var teamPayload = teamAnalysis is null ? null : DeserializePayload<TeamAnalysisResponseDto>(teamAnalysis.ResultData);
        var riskPayload = riskAnalysis is null ? null : DeserializePayload<RiskAnalysisResponseDto>(riskAnalysis.ResultData);
        var successPayload = successAnalysis is null ? null : DeserializePayload<SuccessPredictionResponseDto>(successAnalysis.ResultData);

        var inputSummary = new
        {
            teamOverview = teamMembers.Count == 0
                ? null
                : new
                {
                    totalMembers = teamMembers.Count,
                    roleDistribution = teamMembers
                        .GroupBy(member => string.IsNullOrWhiteSpace(member.Role) ? "Unspecified" : member.Role.Trim(), StringComparer.OrdinalIgnoreCase)
                        .OrderBy(group => group.Key)
                        .Select(group => new
                        {
                            role = group.Key,
                            count = group.Count()
                        })
                        .ToArray()
                },
            riskInputSummary = riskInputData is null
                ? null
                : new
                {
                    projectSize = ToContractValue(riskInputData.ProjectSize),
                    budgetRange = ToContractValue(riskInputData.BudgetRange),
                    technologyComplexity = ToContractValue(riskInputData.TechnologyComplexity)
                },
            successInputSummary = successInputData is null
                ? null
                : new
                {
                    projectGoalsClarity = successInputData.ProjectGoalsClarity,
                    requirementsStability = successInputData.RequirementsStability,
                    stakeholderInvolvement = ToContractValue(successInputData.StakeholderInvolvement)
                }
        };

        var analysisResults = new
        {
            teamOptimization = teamPayload is null || teamAnalysis is null
                ? null
                : new
                {
                    compositionBalanceScore = teamPayload.TeamCompositionBalance.OverallScore,
                    skillCoverageScore = teamPayload.SkillCoverageAnalysis.CoverageScore,
                    topStrengths = teamPayload.TeamStrengths
                        .Where(strength => !string.IsNullOrWhiteSpace(strength))
                        .Take(5)
                        .ToArray(),
                    topGaps = ExtractTeamTopGaps(teamPayload),
                    teamCompositionBalance = teamPayload.TeamCompositionBalance,
                    skillCoverageAnalysis = teamPayload.SkillCoverageAnalysis,
                    capabilityGaps = teamPayload.CapabilityGaps,
                    teamStrengths = teamPayload.TeamStrengths,
                    optimizationRecommendations = teamPayload.OptimizationRecommendations,
                    confidenceLevel = teamPayload.ConfidenceLevel,
                    summary = teamPayload.Summary,
                    analysisVersion = teamAnalysis.Version,
                    analysisTimestamp = teamAnalysis.UpdatedAt
                },
            riskAnalysis = riskPayload is null || riskAnalysis is null
                ? null
                : new
                {
                    riskHealthScore = riskPayload.OverallRiskHealthScore,
                    totalRisksIdentified = riskPayload.IdentifiedRisks.Count,
                    criticalRisks = riskPayload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "Critical", StringComparison.OrdinalIgnoreCase)),
                    highRisks = riskPayload.IdentifiedRisks.Count(risk => string.Equals(risk.Level, "High", StringComparison.OrdinalIgnoreCase)),
                    topRisks = riskPayload.IdentifiedRisks
                        .Where(risk => !string.IsNullOrWhiteSpace(risk.RiskName))
                        .OrderBy(risk => GetRiskLevelOrder(risk.Level))
                        .Take(3)
                        .Select(risk => $"{risk.RiskName} ({risk.Level})")
                        .ToArray(),
                    identifiedRisks = riskPayload.IdentifiedRisks,
                    predictiveWarnings = riskPayload.PredictiveWarnings,
                    summaryAndRecommendations = riskPayload.SummaryAndRecommendations,
                    analysisVersion = riskAnalysis.Version,
                    analysisTimestamp = riskAnalysis.UpdatedAt
                },
            successPrediction = successPayload is null || successAnalysis is null
                ? null
                : new
                {
                    successProbability = successPayload.SuccessProbability,
                    confidenceLevel = successPayload.ConfidenceLevel,
                    onTimeDelivery = successPayload.ExpectedDeliveryConfidence.OnTimeDelivery,
                    onBudget = successPayload.ExpectedDeliveryConfidence.OnBudget,
                    qualityTargetsMet = successPayload.ExpectedDeliveryConfidence.QualityTargetsMet,
                    keySuccessFactors = successPayload.KeySuccessFactors,
                    keyRiskFactors = successPayload.KeyRiskFactors,
                    improvementRecommendations = successPayload.ImprovementRecommendations,
                    expectedDeliveryConfidence = successPayload.ExpectedDeliveryConfidence,
                    summary = successPayload.Summary,
                    predictionVersion = successAnalysis.Version,
                    predictionTimestamp = successAnalysis.UpdatedAt
                },
            crossModuleInsights = BuildCrossModuleInsights(teamPayload, riskPayload, successPayload)
        };

        var recommendations = CombineAndDeduplicateRecommendations(
            teamPayload is null
                ? []
                : teamPayload.OptimizationRecommendations.Select(recommendation => new ReportRecommendationDto
                {
                    Priority = recommendation.Priority,
                    Recommendation = recommendation.Recommendation ?? string.Empty,
                    ExpectedImpact = recommendation.ExpectedImpact,
                    Category = ClassifyTeamRecommendation(recommendation)
                }),
            riskPayload is null
                ? []
                : riskPayload.SummaryAndRecommendations.ActionableRecommendations.Select(recommendation => new ReportRecommendationDto
                {
                    Priority = recommendation.Priority,
                    Recommendation = recommendation.Recommendation ?? string.Empty,
                    ExpectedImpact = recommendation.ExpectedImpact,
                    Category = ClassifyRiskRecommendation(recommendation, riskPayload.IdentifiedRisks)
                }),
            successPayload is null
                ? []
                : successPayload.ImprovementRecommendations.Select(recommendation => new ReportRecommendationDto
                {
                    Priority = recommendation.Priority,
                    Recommendation = recommendation.Recommendation ?? string.Empty,
                    ExpectedImpact = recommendation.ExpectedImpactOnSuccess,
                    Category = ClassifySuccessRecommendation(recommendation)
                }));

        var metadata = new
        {
            modulesIncluded = new
            {
                teamOptimization = teamAnalysis is not null,
                riskAnalysis = riskAnalysis is not null,
                successPrediction = successAnalysis is not null
            },
            latestAnalysisVersions = new
            {
                teamOptimization = teamAnalysis?.Version,
                riskAnalysis = riskAnalysis?.Version,
                successPrediction = successAnalysis?.Version
            }
        };

        return CreateReportContent(
            project,
            ReportType.FullProjectSummary,
            currentUser,
            ReportJsonHelper.ToElement(inputSummary),
            ReportJsonHelper.ToElement(analysisResults),
            recommendations,
            ReportJsonHelper.ToElement(metadata));
    }

    private static ReportContentDto CreateReportContent(
        Project project,
        ReportType reportType,
        User currentUser,
        JsonElement inputSummary,
        JsonElement analysisResults,
        IReadOnlyList<ReportRecommendationDto> recommendations,
        JsonElement metadata,
        Guid? memberId = null,
        string? memberName = null)
    {
        var generatedAt = DateTime.UtcNow;
        return new ReportContentDto
        {
            ReportType = ToContractValue(reportType),
            MemberId = memberId,
            MemberName = memberName,
            Header = new ReportHeaderDto
            {
                ProjectName = project.ProjectName,
                ProjectType = ToContractValue(project.ProjectType),
                IndustryDomain = project.IndustryDomain,
                ReportType = ToContractValue(reportType),
                GeneratedAt = generatedAt,
                GeneratedBy = currentUser.FullName
            },
            InputSummary = inputSummary,
            AnalysisResults = analysisResults,
            Recommendations = recommendations,
            Metadata = metadata,
            GeneratedAt = generatedAt
        };
    }

    private static T DeserializePayload<T>(string rawJson)
    {
        return JsonSerializer.Deserialize<T>(rawJson, ReportJsonHelper.JsonOptions)
               ?? throw new JsonException($"Unable to deserialize {typeof(T).Name}.");
    }

    private static JsonElement ParseDataSources(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return ReportJsonHelper.EmptyObject();

        try
        {
            using var document = JsonDocument.Parse(rawJson);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return ReportJsonHelper.EmptyObject();
        }
    }

    private static IReadOnlyList<string> ExtractTeamTopGaps(TeamAnalysisResponseDto payload)
    {
        return payload.CapabilityGaps
            .Select(gap => !string.IsNullOrWhiteSpace(gap.GapName) ? gap.GapName : gap.Description)
            .Concat(payload.SkillCoverageAnalysis.Gaps)
            .Where(gap => !string.IsNullOrWhiteSpace(gap))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .Cast<string>()
            .ToArray();
    }

    private static object BuildCrossModuleInsights(
        TeamAnalysisResponseDto? teamPayload,
        RiskAnalysisResponseDto? riskPayload,
        SuccessPredictionResponseDto? successPayload)
    {
        var keyThemes = new List<string>();

        if (teamPayload is not null)
        {
            var topGap = ExtractTeamTopGaps(teamPayload).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(topGap))
                keyThemes.Add($"{topGap} appears as a primary team optimization theme.");
        }

        if (riskPayload is not null)
        {
            var topRisk = riskPayload.IdentifiedRisks
                .OrderBy(risk => GetRiskLevelOrder(risk.Level))
                .FirstOrDefault(risk => !string.IsNullOrWhiteSpace(risk.RiskName));
            if (topRisk is not null)
                keyThemes.Add($"{topRisk.RiskName} is the leading risk driver for the project.");
        }

        if (successPayload is not null)
        {
            var topRiskFactor = successPayload.KeyRiskFactors
                .Select(factor => factor.Factor)
                .FirstOrDefault(factor => !string.IsNullOrWhiteSpace(factor));
            if (!string.IsNullOrWhiteSpace(topRiskFactor))
                keyThemes.Add($"{topRiskFactor} is currently limiting delivery confidence.");
        }

        if (keyThemes.Count == 0)
            keyThemes.Add("Available analyses indicate a mixed delivery outlook that should be monitored closely.");

        return new
        {
            overallProjectHealth = BuildOverallProjectHealth(teamPayload, riskPayload, successPayload),
            keyThemes = keyThemes.Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToArray()
        };
    }

    private static string BuildOverallProjectHealth(
        TeamAnalysisResponseDto? teamPayload,
        RiskAnalysisResponseDto? riskPayload,
        SuccessPredictionResponseDto? successPayload)
    {
        if (successPayload?.SuccessProbability is >= 75)
            return "Strong — Current indicators suggest a favorable delivery outlook.";

        if (riskPayload?.OverallRiskHealthScore is <= 40)
            return "At Risk — Elevated risk exposure requires immediate mitigation focus.";

        if (teamPayload?.TeamCompositionBalance.OverallScore is >= 75
            && teamPayload.SkillCoverageAnalysis.CoverageScore is >= 70)
        {
            return "Moderate — Team foundations are solid, but execution risks still need active management.";
        }

        return "Moderate — Mixed indicators suggest the project is viable with targeted corrective action.";
    }

    private static IReadOnlyList<ReportRecommendationDto> CombineAndDeduplicateRecommendations(
        IEnumerable<ReportRecommendationDto> teamRecommendations,
        IEnumerable<ReportRecommendationDto> riskRecommendations,
        IEnumerable<ReportRecommendationDto> successRecommendations)
    {
        var combined = teamRecommendations
            .Concat(riskRecommendations)
            .Concat(successRecommendations)
            .Where(recommendation => !string.IsNullOrWhiteSpace(recommendation.Recommendation))
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ThenBy(recommendation => recommendation.Recommendation, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var deduplicated = new List<ReportRecommendationDto>();
        foreach (var recommendation in combined)
        {
            var existing = deduplicated.FirstOrDefault(candidate =>
                AreRecommendationsSimilar(candidate.Recommendation, recommendation.Recommendation));

            if (existing is null)
            {
                deduplicated.Add(recommendation);
                continue;
            }

            if (string.IsNullOrWhiteSpace(existing.ExpectedImpact) && !string.IsNullOrWhiteSpace(recommendation.ExpectedImpact))
                existing.ExpectedImpact = recommendation.ExpectedImpact;

            if (string.IsNullOrWhiteSpace(existing.Category) && !string.IsNullOrWhiteSpace(recommendation.Category))
                existing.Category = recommendation.Category;

            if (GetPriorityOrder(recommendation.Priority) < GetPriorityOrder(existing.Priority))
                existing.Priority = recommendation.Priority;
        }

        return deduplicated
            .OrderBy(recommendation => GetPriorityOrder(recommendation.Priority))
            .ThenBy(recommendation => recommendation.Recommendation, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool AreRecommendationsSimilar(string left, string right)
    {
        var normalizedLeft = NormalizeRecommendation(left);
        var normalizedRight = NormalizeRecommendation(right);

        if (normalizedLeft == normalizedRight)
            return true;

        if (normalizedLeft.Contains(normalizedRight, StringComparison.Ordinal)
            || normalizedRight.Contains(normalizedLeft, StringComparison.Ordinal))
        {
            return true;
        }

        var leftTokens = TokenizeRecommendation(normalizedLeft);
        var rightTokens = TokenizeRecommendation(normalizedRight);
        if (leftTokens.Count == 0 || rightTokens.Count == 0)
            return false;

        var intersection = leftTokens.Intersect(rightTokens, StringComparer.Ordinal).Count();
        var union = leftTokens.Union(rightTokens, StringComparer.Ordinal).Count();
        return union > 0 && intersection / (double)union >= 0.75;
    }

    private static string NormalizeRecommendation(string value)
    {
        var chars = value
            .ToLowerInvariant()
            .Where(ch => char.IsLetterOrDigit(ch) || char.IsWhiteSpace(ch))
            .ToArray();
        return string.Join(' ', new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static HashSet<string> TokenizeRecommendation(string value)
    {
        return value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(token => token.Length > 2)
            .Where(token => token is not "the" and not "and" and not "for" and not "with" and not "this" and not "that")
            .ToHashSet(StringComparer.Ordinal);
    }

    private static int GetPriorityOrder(string? priority)
    {
        return priority?.Trim().ToLowerInvariant() switch
        {
            "high" => 0,
            "medium" => 1,
            "low" => 2,
            _ => 3
        };
    }

    private static int GetRiskLevelOrder(string? level)
    {
        return level?.Trim().ToLowerInvariant() switch
        {
            "critical" => 0,
            "high" => 1,
            "medium" => 2,
            "low" => 3,
            _ => 4
        };
    }

    private static string? ToContractValue(ProjectType? value)
    {
        return value switch
        {
            null => null,
            ProjectType.AiMl => "AI/ML",
            _ => value.Value.ToString()
        };
    }

    private static string? ToContractValue(ExperienceLevel? value) => value?.ToString();
    private static string? ToContractValue(ProficiencyLevel? value) => value?.ToString();
    private static string ToContractValue(ReportType value) => value switch
    {
        ReportType.IndividualMember => "Individual Member",
        ReportType.TeamOptimization => "Team Optimization",
        ReportType.RiskAnalysis => "Risk Analysis",
        ReportType.SuccessPrediction => "Success Prediction",
        ReportType.FullProjectSummary => "Full Project Summary",
        _ => value.ToString()
    };

    private static string ToContractValue(ProjectSize value) => value.ToString();
    private static string? ToContractValue(BudgetRange? value) => value switch
    {
        null => null,
        BudgetRange.Under50K => "Under50K",
        BudgetRange.From50KTo200K => "50K-200K",
        BudgetRange.From200KTo500K => "200K-500K",
        BudgetRange.From500KTo1M => "500K-1M",
        BudgetRange.Over1M => "Over1M",
        _ => null
    };
    private static string? ToContractValue(TimelineDuration? value) => value switch
    {
        null => null,
        TimelineDuration.Under1Month => "Under1Month",
        TimelineDuration.From1To3Months => "1-3Months",
        TimelineDuration.From3To6Months => "3-6Months",
        TimelineDuration.From6To12Months => "6-12Months",
        TimelineDuration.Over12Months => "Over12Months",
        _ => null
    };
    private static string? ToContractValue(ResourceAvailability? value) => value?.ToString();
    private static string? ToContractValue(TeamExperienceLevel? value) => value?.ToString();
    private static string? ToContractValue(TechnologyComplexity? value) => value?.ToString();
    private static string? ToContractValue(StakeholderInvolvement? value) => value?.ToString();
    private static string? ToContractValue(RiskMitigationPlanning? value) => value?.ToString();
    private static string? ToContractValue(HistoricalPerformance? value) => value?.ToString();

    private static string ClassifyIndividualRecommendation(IndividualDevelopmentRecommendationDto recommendation)
    {
        var text = $"{recommendation.Recommendation} {recommendation.ExpectedImpact}".ToLowerInvariant();
        if (text.Contains("lead", StringComparison.Ordinal) || text.Contains("mentor", StringComparison.Ordinal))
            return "Leadership";
        if (text.Contains("train", StringComparison.Ordinal)
            || text.Contains("cert", StringComparison.Ordinal)
            || text.Contains("skill", StringComparison.Ordinal)
            || text.Contains("learn", StringComparison.Ordinal))
        {
            return "Skill Development";
        }

        return "Development";
    }

    private static string ClassifyTeamRecommendation(TeamOptimizationRecommendationDto recommendation)
    {
        var text = $"{recommendation.Recommendation} {recommendation.ExpectedImpact}".ToLowerInvariant();
        if (text.Contains("hire", StringComparison.Ordinal) || text.Contains("staff", StringComparison.Ordinal))
            return "Resource";
        if (text.Contains("train", StringComparison.Ordinal) || text.Contains("cross", StringComparison.Ordinal))
            return "Team Development";
        return "Team Optimization";
    }

    private static string ClassifyRiskRecommendation(
        RiskActionableRecommendationDto recommendation,
        IReadOnlyList<IdentifiedRiskDto> identifiedRisks)
    {
        var text = recommendation.Recommendation ?? string.Empty;
        var matchingRisk = identifiedRisks.FirstOrDefault(risk =>
            !string.IsNullOrWhiteSpace(risk.MitigationRecommendation)
            && AreRecommendationsSimilar(risk.MitigationRecommendation!, text));

        if (!string.IsNullOrWhiteSpace(matchingRisk?.Category))
            return matchingRisk.Category!;

        var lowered = text.ToLowerInvariant();
        if (lowered.Contains("budget", StringComparison.Ordinal))
            return "Budget";
        if (lowered.Contains("security", StringComparison.Ordinal) || lowered.Contains("compliance", StringComparison.Ordinal))
            return "Organizational";
        if (lowered.Contains("hire", StringComparison.Ordinal) || lowered.Contains("team", StringComparison.Ordinal))
            return "Resource";
        return "Risk Mitigation";
    }

    private static string ClassifySuccessRecommendation(SuccessImprovementRecommendationDto recommendation)
    {
        var text = $"{recommendation.Recommendation} {recommendation.ExpectedImpactOnSuccess}".ToLowerInvariant();
        if (text.Contains("stakeholder", StringComparison.Ordinal) || text.Contains("requirements", StringComparison.Ordinal))
            return "Planning";
        if (text.Contains("team", StringComparison.Ordinal) || text.Contains("resource", StringComparison.Ordinal))
            return "Team Development";
        if (text.Contains("risk", StringComparison.Ordinal) || text.Contains("mitigation", StringComparison.Ordinal))
            return "Risk Management";
        return "Success Improvement";
    }
}
// Report assembly logic
