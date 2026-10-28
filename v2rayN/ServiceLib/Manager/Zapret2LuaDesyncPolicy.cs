namespace ServiceLib.Manager;

internal static class Zapret2LuaDesyncPolicy
{
    private static readonly Regex PositionValueRegex = new("^[A-Za-z0-9,+\\-]+$", RegexOptions.CultureInvariant);
    private static readonly HashSet<string> FakeStandaloneFlags = new(StringComparer.Ordinal)
    {
        "tcp_md5", "badsum", "tcp_ts_up"
    };

    public static bool TryValidate(string expression, out string error)
    {
        error = string.Empty;
        if (expression.IsNullOrEmpty() || expression.Length > 512)
        {
            error = "Lua desync expression is empty or too long.";
            return false;
        }

        var parts = expression.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            error = "Lua desync expression is empty.";
            return false;
        }

        var function = parts[0];
        var options = parts.Skip(1).ToList();
        return function switch
        {
            "tcpseg" => ValidateSplitLike(function, options, allowIpId: true, out error),
            "multisplit" or "multidisorder" => ValidateSplitLike(function, options, allowIpId: false, out error),
            "fake" => ValidateFake(options, out error),
            "drop" => ValidateDrop(options, out error),
            _ => Fail($"Unsupported Zapret2 Lua function: {function}", out error)
        };
    }

    private static bool ValidateSplitLike(string function, IReadOnlyList<string> options, bool allowIpId, out string error)
    {
        error = string.Empty;
        var sawPos = false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in options)
        {
            if (!TrySplitOption(option, out var key, out var value))
            {
                return Fail($"{function} requires key=value options.", out error);
            }
            if (!seen.Add(key))
            {
                return Fail($"Duplicate {function} option: {key}", out error);
            }

            switch (key)
            {
                case "pos":
                    if (!PositionValueRegex.IsMatch(value))
                    {
                        return Fail($"Invalid {function} position expression.", out error);
                    }
                    sawPos = true;
                    break;
                case "seqovl":
                    if (!PositionValueRegex.IsMatch(value))
                    {
                        return Fail($"Invalid {function} seqovl expression.", out error);
                    }
                    break;
                case "ip_id" when allowIpId:
                    if (value is not ("rnd" or "seq" or "zero"))
                    {
                        return Fail("Unsupported tcpseg ip_id value.", out error);
                    }
                    break;
                case "repeats" when allowIpId:
                    if (!int.TryParse(value, out var repeats) || repeats is < 1 or > 1000)
                    {
                        return Fail("tcpseg repeats must be between 1 and 1000.", out error);
                    }
                    break;
                default:
                    return Fail($"Unsupported {function} option: {key}", out error);
            }
        }

        return sawPos || Fail($"{function} requires pos=...", out error);
    }

    private static bool ValidateFake(IReadOnlyList<string> options, out string error)
    {
        error = string.Empty;
        var sawBlob = false;
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in options)
        {
            if (!option.Contains('='))
            {
                if (!FakeStandaloneFlags.Contains(option))
                {
                    return Fail($"Unsupported fake flag: {option}", out error);
                }
                continue;
            }

            if (!TrySplitOption(option, out var key, out var value) || !seenKeys.Add(key))
            {
                return Fail("Invalid or duplicate fake option.", out error);
            }
            switch (key)
            {
                case "blob":
                    if (value != "fake_default_tls")
                    {
                        return Fail("Only fake_default_tls is allowed for custom fake profiles.", out error);
                    }
                    sawBlob = true;
                    break;
                case "repeats":
                    if (!int.TryParse(value, out var repeats) || repeats is < 1 or > 1000)
                    {
                        return Fail("fake repeats must be between 1 and 1000.", out error);
                    }
                    break;
                case "tcp_seq" or "tcp_ack" or "tcp_ts":
                    if (!int.TryParse(value, out var numeric) || numeric is < -1_000_000 or > 1_000_000)
                    {
                        return Fail($"{key} is outside the vetted numeric range.", out error);
                    }
                    break;
                case "tcp_flags_unset":
                    if (value != "ACK")
                    {
                        return Fail("Only tcp_flags_unset=ACK is vetted.", out error);
                    }
                    break;
                case "tcp_flags_set":
                    if (value != "SYN")
                    {
                        return Fail("Only tcp_flags_set=SYN is vetted.", out error);
                    }
                    break;
                default:
                    return Fail($"Unsupported fake option: {key}", out error);
            }
        }

        return sawBlob || Fail("fake requires blob=fake_default_tls.", out error);
    }

    private static bool ValidateDrop(IReadOnlyList<string> options, out string error)
    {
        error = string.Empty;
        return options.Count == 0 || Fail("drop does not accept options.", out error);
    }

    private static bool TrySplitOption(string option, out string key, out string value)
    {
        var separator = option.IndexOf('=');
        if (separator <= 0 || separator == option.Length - 1)
        {
            key = string.Empty;
            value = string.Empty;
            return false;
        }
        key = option[..separator];
        value = option[(separator + 1)..];
        return true;
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
