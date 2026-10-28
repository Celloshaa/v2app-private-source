using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models.Entities;

namespace ServiceLib.Handler.Fmt;

public class SingboxFmt : BaseFmt
{
	public static List<ProfileItem> ResolveToCustom(string strData, string? subRemarks)
	{
		return ResolveCommon(JsonUtils.ParseJson(strData), subRemarks, isOutbound: false);
	}

	public static List<ProfileItem> ResolveToCustomOutbound(string strData, string? subRemarks)
	{
		return ResolveCommon(JsonUtils.ParseJson(strData), subRemarks, isOutbound: true);
	}

	private static List<ProfileItem> ResolveCommon(JsonNode? jsonNode, string? subRemarks, bool isOutbound)
	{
		if (jsonNode is JsonArray source)
		{
			return (from item in source
				select ResolveCommon(item, subRemarks, isOutbound) into list2
				where list2 != null && list2.Count > 0
				select list2).SelectMany((List<ProfileItem> result) => result).ToList();
		}
		if (!(jsonNode is JsonObject jsonObject))
		{
			return new List<ProfileItem>();
		}
		List<ProfileItem> list = new List<ProfileItem>();
		if (!isOutbound)
		{
			ProfileItem profileItem = ResolveFull(jsonObject, subRemarks);
			if (profileItem != null)
			{
				list.Add(profileItem);
				return list;
			}
		}
		list.AddRange(ResolveFullToOutbound(jsonObject, subRemarks));
		if (list.Count != 0)
		{
			return list;
		}
		ProfileItem profileItem2 = ResolveOutbound(jsonObject, subRemarks);
		if (profileItem2 != null)
		{
			list.Add(profileItem2);
		}
		return list;
	}

	private static ProfileItem? ResolveFull(JsonObject jsonObject, string? subRemarks)
	{
		if (jsonObject?["inbounds"] == null || jsonObject["outbounds"] == null)
		{
			return null;
		}
		if (jsonObject["outbounds"] is JsonArray source)
		{
			if (!source.Any(IsValidSingboxOutbound))
			{
				return null;
			}
			string address = BaseFmt.WriteAllText(JsonUtils.Serialize(jsonObject));
			return new ProfileItem
			{
				ConfigType = EConfigType.Custom,
				CoreType = ECoreType.sing_box,
				Address = address,
				Remarks = (subRemarks ?? "singbox_custom")
			};
		}
		return null;
	}

	private static List<ProfileItem> ResolveFullToOutbound(JsonObject jsonObject, string? subRemarks)
	{
		if (!(jsonObject?["outbounds"] is JsonArray jsonArray))
		{
			return new List<ProfileItem>();
		}
		List<ProfileItem> list = new List<ProfileItem>();
		foreach (JsonNode item in jsonArray)
		{
			if (item is JsonObject jsonObject2)
			{
				ProfileItem profileItem = ResolveOutbound(jsonObject2, subRemarks);
				if (profileItem != null)
				{
					list.Add(profileItem);
				}
			}
		}
		return list;
	}

	private static ProfileItem? ResolveOutbound(JsonObject jsonObject, string? subRemarks)
	{
		if (!IsValidSingboxOutbound(jsonObject))
		{
			return null;
		}
		string text = jsonObject["type"]?.ToString();
		bool flag;
		switch (text)
		{
		case null:
		case "direct":
		case "block":
		case "dns":
		case "selector":
		case "urltest":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return null;
		}
		string text2 = jsonObject["tag"]?.ToString();
		string remarks = text + "_" + text2;
		string address = BaseFmt.WriteAllText(JsonUtils.Serialize(jsonObject));
		return new ProfileItem
		{
			ConfigType = EConfigType.Outbound,
			CoreType = ECoreType.sing_box,
			Address = address,
			Remarks = remarks
		};
	}

	private static bool IsValidSingboxOutbound(JsonNode? jsonNode)
	{
		if (!(jsonNode is JsonObject jsonObject))
		{
			return false;
		}
		int num = 0;
		if (string.IsNullOrEmpty(jsonObject["type"]?.ToString()))
		{
			return false;
		}
		checked
		{
			num++;
			if (!string.IsNullOrEmpty(jsonObject["tag"]?.ToString()))
			{
				num++;
			}
			if (!string.IsNullOrEmpty(jsonObject["server"]?.ToString()))
			{
				num++;
			}
			if (!string.IsNullOrEmpty(jsonObject["server_port"]?.ToString()))
			{
				num++;
			}
			if (!string.IsNullOrEmpty(jsonObject["tls"]?.ToString()))
			{
				num++;
			}
			return num >= 2;
		}
	}
}
