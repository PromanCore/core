using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Enums;

namespace ProMan.Application.Common.Interfaces;

public interface IAIResponseValidator
{
    AIValidationResult<T> ValidateAndParse<T>(string rawResponse, AnalysisType type);
}
