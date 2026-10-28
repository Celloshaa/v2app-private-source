using System;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Handler.Fmt;

public static class SlipNetFmt
{
	public static bool IsSupportedUri(string? value)
	{
		if (value.IsNullOrEmpty())
		{
			return false;
		}
		if (!value.StartsWith("slipnet://", StringComparison.Ordinal))
		{
			return value.StartsWith("slipnet-enc://", StringComparison.Ordinal);
		}
		return true;
	}

	public static ProfileItem? Resolve(string str, out string msg)
	{
		msg = ResUI.ConfigurationFormatIncorrect;
		string text = str.TrimEx();
		if (!IsSupportedUri(text))
		{
			return null;
		}
		msg = string.Empty;
		return new ProfileItem
		{
			ConfigType = EConfigType.SlipNet,
			CoreType = ECoreType.Xray,
			Remarks = "SlipNet",
			Address = text,
			Port = 0,
			Network = string.Empty,
			StreamSecurity = string.Empty
		};
	}

	public static string? ToUri(ProfileItem? item)
	{
		if (item == null || item.ConfigType != EConfigType.SlipNet || !IsSupportedUri(item.Address))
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
		return (value.StartsWith("slipnet-enc://", StringComparison.Ordinal) ? "slipnet-enc://" : "slipnet://") + "••••••••";
	}
}
