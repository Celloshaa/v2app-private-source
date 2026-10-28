namespace ServiceLib.Models.Dto;

[Serializable]
public partial class ProfileItemModel : ReactiveObject
{
    public bool IsActive { get; set; }
    public bool IsConnectionCondition { get; set; }
    public string ParentIndexId { get; set; } = string.Empty;
    public string ConnectionStrategyId { get; set; } = string.Empty;
    public string ConnectionStrategyName { get; set; } = string.Empty;
    public string ConfigTypeDisplay => IsConnectionCondition ? string.Empty : ConfigType.ToString();
    public string PortDisplay => IsConnectionCondition || Port <= 0 ? string.Empty : Port.ToString();
    public bool CanResolveDomains { get; set; }
    [Reactive] public partial string ConnectionState { get; set; } = string.Empty;
    [Reactive] public partial string ConnectionStage { get; set; } = string.Empty;
    [Reactive] public partial string ConnectionReason { get; set; } = string.Empty;
    [Reactive] public partial string ConnectionEvidence { get; set; } = string.Empty;
    [Reactive] public partial string LastTestState { get; set; } = string.Empty;
    [Reactive] public partial string LastTestStage { get; set; } = string.Empty;
    [Reactive] public partial string LastTestReason { get; set; } = string.Empty;
    public string IndexId { get; set; }
    public EConfigType ConfigType { get; set; }
    public string Remarks { get; set; }
    public string Address { get; set; }
    public int Port { get; set; }
    public string Network { get; set; }
    public string StreamSecurity { get; set; }
    public string Subid { get; set; }
    public string SubRemarks { get; set; }
    public int Sort { get; set; }

    [Reactive]
    public partial int Delay { get; set; }

    public decimal Speed { get; set; }

    [Reactive]
    public partial string DelayVal { get; set; }

    [Reactive]
    public partial string SpeedVal { get; set; }

    [Reactive]
    public partial string IpInfo { get; set; }

    [Reactive]
    public partial string TodayUp { get; set; }

    [Reactive]
    public partial string TodayDown { get; set; }

    [Reactive]
    public partial string TotalUp { get; set; }

    [Reactive]
    public partial string TotalDown { get; set; }

    public string GetDisplayName()
        => ConfigType == EConfigType.SlipNet
            ? SlipNetFmt.GetDisplayName(Address, Remarks)
            : Remarks ?? string.Empty;

    public string GetSummary()
    {
        var summary = $"[{ConfigType}] {GetDisplayName()}";
        if (!ConfigType.IsComplexType())
        {
            summary += $"({Address}:{Port})";
        }

        return summary;
    }
}
