namespace ServiceLib.Handler.Fmt;

public static class SlipNetFmt
{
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
            Remarks = "SlipNet",
            Address = raw,
            Port = 0,
            Network = string.Empty,
            StreamSecurity = string.Empty
        };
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
