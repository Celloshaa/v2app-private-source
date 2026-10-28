namespace ServiceLib.Models.Dto;

/// <summary>
/// Non-persistent W2 research strategy. These entries are deliberately kept separate from
/// user-visible Zapret2ProfileDefinition presets until repeated live evidence identifies robust winners.
/// </summary>
public sealed record Zapret2OptimizationStrategy(
    string Id,
    string Name,
    string Family,
    string Payload,
    string L7,
    IReadOnlyList<string> LuaDesync,
    string SourceEvidence);
