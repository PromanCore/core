using System.Text.Json;
using System.Text.RegularExpressions;
using ProMan.Application.Common.Exceptions;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.AI;
using ProMan.Domain.Enums;
using ProMan.Domain.Interfaces;

namespace ProMan.Infrastructure.Services.AI;

public class PromptTemplateEngine : IPromptTemplateEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly IPromptTemplateRepository _promptTemplateRepository;

    public PromptTemplateEngine(IPromptTemplateRepository promptTemplateRepository)
    {
        _promptTemplateRepository = promptTemplateRepository;
    }

    public async Task<string> BuildPromptAsync(AnalysisType type, Dictionary<string, object> variables)
    {
        var template = await _promptTemplateRepository.GetActiveByTypeAsync(type);

        if (template is null)
            throw new ConfigurationException($"No active prompt template found for analysis type '{type}'.");

        var resolvedVariables = CreateResolvedVariables(type, variables);
        var prompt = template.TemplateContent;

        foreach (var (key, value) in resolvedVariables)
        {
            var serializedValue = SerializeVariable(value).Replace("$", "$$", StringComparison.Ordinal);
            prompt = Regex.Replace(
                prompt,
                $@"\{{\{{\s*{Regex.Escape(key)}\s*\}}\}}",
                serializedValue,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        var contextPayload = JsonSerializer.Serialize(
            resolvedVariables.ToDictionary(pair => pair.Key, pair => NormalizeVariable(pair.Value)),
            JsonOptions);

        var schemaInstruction = AIResponseSchemas.GetSchemaInstruction(type);

        return $"""
                {prompt.Trim()}

                Context variables:
                {contextPayload}

                Return only valid JSON matching this schema:
                {schemaInstruction}
                """;
    }

    private static Dictionary<string, object> CreateResolvedVariables(
        AnalysisType type,
        Dictionary<string, object> variables)
    {
        var resolvedVariables = new Dictionary<string, object>(variables, StringComparer.OrdinalIgnoreCase);
        var legacyPlaceholder = type switch
        {
            AnalysisType.Individual => "MemberData",
            AnalysisType.Team => "TeamData",
            AnalysisType.Risk => "RiskData",
            AnalysisType.Success => "SuccessData",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported analysis type.")
        };

        if (!resolvedVariables.ContainsKey(legacyPlaceholder))
        {
            resolvedVariables[legacyPlaceholder] = variables.ToDictionary(
                pair => pair.Key,
                pair => NormalizeVariable(pair.Value));
        }

        return resolvedVariables;
    }

    private static object? NormalizeVariable(object? value)
    {
        return value switch
        {
            null => null,
            string => value,
            ValueType => value,
            _ => value
        };
    }

    private static string SerializeVariable(object? value)
    {
        return value switch
        {
            null => "null",
            string stringValue => stringValue,
            ValueType primitiveValue => Convert.ToString(primitiveValue) ?? string.Empty,
            _ => JsonSerializer.Serialize(value, JsonOptions)
        };
    }
}
