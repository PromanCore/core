namespace ProMan.Domain.Enums;

public enum ActivityType
{
    ProjectCreated,
    ProjectUpdated,
    ProjectArchived,
    ProjectRestored,
    TeamMemberAdded,
    TeamMemberUpdated,
    TeamMemberRemoved,
    NoteAdded,
    IndividualAnalysisCompleted,
    IndividualAnalysisFailed,
    TeamAnalysisCompleted,
    TeamAnalysisFailed,
    RiskDataEntered,
    RiskDataUpdated,
    RiskAnalysisCompleted,
    RiskAnalysisFailed,
    SuccessDataEntered,
    SuccessDataUpdated,
    PredictionCompleted,
    PredictionFailed,
    ReportGenerated,
    ReportDeleted
}
