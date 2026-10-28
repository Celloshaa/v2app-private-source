namespace ServiceLib.Handler.Fmt;

public static class SlipNetFmt
{
    private const string DefaultDisplayName = "SlipNet";
    private const int MinSupportedProfileVersion = 1;
    private const int MinimumProfileFieldCount = 11;
    private const int ProfileNameFieldIndex = 2;

    public static bool IsSupportedUri(string? value)
    {
        if (value.IsNullOrEmpty())
        {
            return false;
        }

        return value.StartsWith(Global.SlipNetProtocolShare, StringComparison.Ordinal)
            || value.StartsWith(Global.SlipNetEncryptedProtocolShare, StringComparison.Ordinal);
    }

    public static ProfileItem? Resolve(string str, out string msg)
    {
        msg = ResUI.ConfigurationFormatIncorrect;
        var raw = str.TrimEx();
        if (!IsSupportedUri(raw))
        {
            return null;
        }

        msg = string.Empty;
        return new ProfileItem
        {
            ConfigType = EConfigType.SlipNet,
            CoreType = ECoreType.Xray,
            Remarks = GetDisplayName(raw),
            Address = raw,
            Port = 0,
            Network = string.Empty,
            StreamSecurity = string.Empty
        };
    }

    public static string GetDisplayName(string? value, string? storedRemarks = null)
    {
        var stored = storedRemarks?.TrimEx() ?? string.Empty;
        if (stored.IsNotEmpty() && !string.Equals(stored, DefaultDisplayName, StringComparison.Ordinal))
        {
            return stored;
        }

        return TryExtractProfileName(value, out var embeddedName)
            ? embeddedName
            : stored.IsNotEmpty() ? stored : DefaultDisplayName;
    }

    internal static bool TryExtractProfileName(string? value, out string name)
    {
        name = string.Empty;
        if (value.IsNullOrEmpty()
            || !value!.StartsWith(Global.SlipNetProtocolShare, StringComparison.Ordinal))
        {
            return false;
        }

        var encoded = value[Global.SlipNetProtocolShare.Length..];
        try
        {
            var decoded = new System.Text.UTF8Encoding(false, true)
                .GetString(Convert.FromBase64String(encoded));
            var fields = decoded.Split('|');
            // SlipNet v2.5.5 keeps the common header for v1..v28 and forward-parses
            // later versions with the highest known parser. Metadata extraction follows
            // that contract; the original CLI remains the authority for full validation.
            if (fields.Length < MinimumProfileFieldCount
                || !int.TryParse(fields[0], out var version)
                || version < MinSupportedProfileVersion)
            {
                return false;
            }

            var candidate = fields[ProfileNameFieldIndex];
            if (string.IsNullOrWhiteSpace(candidate) || candidate.Any(char.IsControl))
            {
                return false;
            }

            name = candidate;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or System.Text.DecoderFallbackException)
        {
            return false;
        }
    }

    public static string? ToUri(ProfileItem? item)
    {
        if (item?.ConfigType != EConfigType.SlipNet || !IsSupportedUri(item.Address))
        {
            return null;
        }

        return item.Address;
    }

    public static string MaskUri(string? value)
    {
        if (!IsSupportedUri(value))
        {
            return string.Empty;
        }

        var prefix = value!.StartsWith(Global.SlipNetEncryptedProtocolShare, StringComparison.Ordinal)
            ? Global.SlipNetEncryptedProtocolShare
            : Global.SlipNetProtocolShare;
        return $"{prefix}••••••••";
    }
}
