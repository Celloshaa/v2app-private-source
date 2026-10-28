namespace ServiceLib.Models.Dto;

public sealed class Zapret2ProfileDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
    public string Payload { get; set; } = "tls_client_hello";
    public string L7 { get; set; } = "tls";
    public string Positions { get; set; } = "0,midsld";
    public int Repeats { get; set; } = 260;
    public string IpId { get; set; } = "rnd";
    public string PortMode { get; set; } = "node";
    public int FixedPort { get; set; } = 443;
    public string AddressFamily { get; set; } = "ipv4";
    public string DestinationScope { get; set; } = "node";
    public string InterfaceName { get; set; } = string.Empty;

    public Zapret2ProfileDefinition Clone()
    {
        return new Zapret2ProfileDefinition
        {
            Id = Id,
            Name = Name,
            IsBuiltIn = IsBuiltIn,
            Payload = Payload,
            L7 = L7,
            Positions = Positions,
            Repeats = Repeats,
            IpId = IpId,
            PortMode = PortMode,
            FixedPort = FixedPort,
            AddressFamily = AddressFamily,
            DestinationScope = DestinationScope,
            InterfaceName = InterfaceName
        };
    }
}

public sealed record Zapret2ProfileValidationResult(bool Success, string Message);

public sealed class Zapret2ProfileExport
{
    public string Schema { get; set; } = "v2app.zapret2-profile/v1";
    public Zapret2ProfileDefinition Profile { get; set; } = new();
}

public enum BypassTestStatus
{
    Pass,
    Timeout,
    Fail,
    Error
}

public sealed record BypassTestResult(
    string ProfileId,
    string ProfileName,
    BypassTestStatus Status,
    long ElapsedMs,
    string Evidence);

public sealed record BypassAutoTestRunResult(
    IReadOnlyList<BypassTestResult> Results,
    bool RestoredPreviousConnection,
    string Summary);

public sealed class BypassTestCandidateItem
{
    public string ProfileId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
    public bool CanToggle { get; set; } = true;
}
