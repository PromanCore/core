using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Interfaces;

public interface IPromptTemplateEngine
{
    Task<string> BuildPromptAsync(AnalysisType type, Dictionary<string, object> variables);
}
