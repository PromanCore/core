using ProMan.Domain.Common;
using ProMan.Domain.Enums;

namespace ProMan.Domain.Entities;

public class PromptTemplate : BaseEntity
{
    public string TemplateName { get; set; } = string.Empty;
    public AnalysisType TemplateType { get; set; }
    public string TemplateContent { get; set; } = string.Empty;
    public int Version { get; set; }
    public bool IsActive { get; set; } = true;
}
// Prompt templating
