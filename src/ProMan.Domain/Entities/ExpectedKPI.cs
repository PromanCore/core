using ProMan.Domain.Common;

namespace ProMan.Domain.Entities;

public class ExpectedKPI : BaseEntity
{
    public Guid SuccessInputDataId { get; set; }
    public string KpiName { get; set; } = string.Empty;
    public string? TargetValue { get; set; }
    public string? Unit { get; set; }

    public SuccessInputData SuccessInputData { get; set; } = null!;
}
