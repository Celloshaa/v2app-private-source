using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Handler.Fmt;

public class WireguardFmt : BaseFmt
{
	public static ProfileItem? Resolve(string str, out string msg)
	{
		msg = ResUI.ConfigurationFormatIncorrect;
		ProfileItem profileItem = new ProfileItem
		{
			ConfigType = EConfigType.WireGuard
		};
		Uri uri = Utils.TryUri(str);
		if (uri == null)
		{
			return null;
		}
		profileItem.Address = uri.IdnHost;
		profileItem.Port = uri.Port;
		profileItem.Remarks = uri.GetComponents(UriComponents.Fragment, UriFormat.Unescaped);
		profileItem.Password = Utils.UrlDecode(uri.UserInfo);
		NameValueCollection query = Utils.ParseQueryString(uri.Query);
		string queryDecoded = BaseFmt.GetQueryDecoded(query, "fm");
		if (queryDecoded.IsNotEmpty())
		{
			JsonNode jsonNode = JsonUtils.ParseJson(queryDecoded);
			profileItem.Finalmask = ((jsonNode != null) ? JsonUtils.Serialize(jsonNode, new JsonSerializerOptions
			{
				WriteIndented = true,
				DefaultIgnoreCondition = JsonIgnoreCondition.Never,
				Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
			}) : queryDecoded);
		}
		else
		{
			profileItem.Finalmask = string.Empty;
		}
		profileItem.SetProtocolExtra(profileItem.GetProtocolExtra()with
		{
			WgPublicKey = BaseFmt.GetQueryDecoded(query, "publickey"),
			WgPresharedKey = BaseFmt.GetQueryDecoded(query, "presharedkey"),
			WgReserved = BaseFmt.GetQueryDecoded(query, "reserved"),
			WgInterfaceAddress = BaseFmt.GetQueryDecoded(query, "address"),
			WgMtu = (int.TryParse(BaseFmt.GetQueryDecoded(query, "mtu"), out var result) ? new int?(result) : ((int?)null)),
			WgDns = BaseFmt.GetQueryDecoded(query, "dns")
		});
		return profileItem;
	}

	public static string? ToUri(ProfileItem? item)
	{
		if (item == null)
		{
			return null;
		}
		string remark = string.Empty;
		if (item.Remarks.IsNotEmpty())
		{
			remark = "#" + Utils.UrlEncode(item.Remarks);
		}
		ProtocolExtraItem protocolExtra = item.GetProtocolExtra();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		if (!protocolExtra.WgPublicKey.IsNullOrEmpty())
		{
			dictionary.Add("publickey", Utils.UrlEncode(protocolExtra.WgPublicKey));
		}
		if (!protocolExtra.WgPresharedKey.IsNullOrEmpty())
		{
			dictionary.Add("presharedkey", Utils.UrlEncode(protocolExtra.WgPresharedKey));
		}
		if (!protocolExtra.WgReserved.IsNullOrEmpty())
		{
			dictionary.Add("reserved", Utils.UrlEncode(protocolExtra.WgReserved));
		}
		if (!protocolExtra.WgInterfaceAddress.IsNullOrEmpty())
		{
			dictionary.Add("address", Utils.UrlEncode(protocolExtra.WgInterfaceAddress));
		}
		if (protocolExtra.WgMtu > 0)
		{
			dictionary.Add("mtu", protocolExtra.WgMtu.ToString());
		}
		if (!protocolExtra.WgDns.IsNullOrEmpty())
		{
			dictionary.Add("dns", Utils.UrlEncode(protocolExtra.WgDns));
		}
		if (item.Finalmask.IsNotEmpty())
		{
			JsonNode jsonNode = JsonUtils.ParseJson(item.Finalmask);
			string url = ((jsonNode != null) ? JsonUtils.Serialize(jsonNode, new JsonSerializerOptions
			{
				WriteIndented = false,
				DefaultIgnoreCondition = JsonIgnoreCondition.Never,
				Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
			}) : item.Finalmask);
			dictionary.Add("fm", Utils.UrlEncode(url));
		}
		return BaseFmt.ToUri(EConfigType.WireGuard, item.Address, item.Port, item.Password, dictionary, remark);
	}

	public static List<ProfileItem>? ResolveConfig(string strData)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		List<Dictionary<string, string>> list = new List<Dictionary<string, string>>();
		Dictionary<string, string> dictionary2 = dictionary;
		using (StringReader stringReader = new StringReader(strData))
		{
			while (true)
			{
				string text = stringReader.ReadLine();
				if (text == null)
				{
					break;
				}
				if (text.IsNullOrEmpty())
				{
					continue;
				}
				string text2 = text.Trim();
				if (text2.Equals("[Interface]", StringComparison.OrdinalIgnoreCase))
				{
					dictionary2 = dictionary;
				}
				else if (text2.Equals("[Peer]", StringComparison.OrdinalIgnoreCase))
				{
					Dictionary<string, string> dictionary3 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
					list.Add(dictionary3);
					dictionary2 = dictionary3;
				}
				else
				{
					if (text2.StartsWith('[') || text2.StartsWith('#') || text2.StartsWith(';'))
					{
						continue;
					}
					int num = text.IndexOf('=');
					if (num > 0)
					{
						string key = text.Substring(0, num).Trim();
						string text3 = text;
						int num2 = checked(num + 1);
						string text4 = text3.Substring(num2, text3.Length - num2).Trim();
						int num3 = text4.IndexOfAny(new char[2] { '#', ';' });
						if (num3 >= 0)
						{
							text4 = text4.Substring(0, num3).TrimEnd();
						}
						dictionary2[key] = text4;
					}
				}
			}
		}
		if (!dictionary.TryGetValue("PrivateKey", out var value) || value.IsNullOrEmpty())
		{
			return null;
		}
		string value2;
		int result;
		int num4 = ((dictionary.TryGetValue("MTU", out value2) && int.TryParse(value2, out result)) ? result : 0);
		string value3;
		string wgInterfaceAddress = (dictionary.TryGetValue("Address", out value3) ? value3 : string.Empty);
		string value4;
		string wgDns = (dictionary.TryGetValue("DNS", out value4) ? value4 : string.Empty);
		int num5 = 0;
		List<ProfileItem> list2 = new List<ProfileItem>();
		checked
		{
			foreach (Dictionary<string, string> item in list)
			{
				if (item.TryGetValue("Endpoint", out var value5) && !value5.IsNullOrEmpty() && TryParseEndpoint(value5, out string address, out int port))
				{
					string value6;
					string value7;
					string value8;
					ProtocolExtraItem protocolExtra = new ProtocolExtraItem
					{
						WgPublicKey = (item.TryGetValue("PublicKey", out value6) ? value6 : string.Empty).NullIfEmpty(),
						WgPresharedKey = (item.TryGetValue("PresharedKey", out value7) ? value7 : string.Empty).NullIfEmpty(),
						WgInterfaceAddress = wgInterfaceAddress,
						WgReserved = (item.TryGetValue("Reserved", out value8) ? value8 : string.Empty).NullIfEmpty(),
						WgMtu = ((num4 > 0) ? new int?(num4) : ((int?)null)),
						WgDns = wgDns
					};
					ProfileItem profileItem = new ProfileItem
					{
						Remarks = $"{"WireGuard"} Peer {num5 + 1}",
						ConfigType = EConfigType.WireGuard,
						Address = address,
						Port = port,
						Password = value
					};
					profileItem.SetProtocolExtra(protocolExtra);
					list2.Add(profileItem);
					num5++;
				}
			}
			return list2;
		}
	}

	private static bool TryParseEndpoint(string endpoint, out string address, out int port)
	{
		address = string.Empty;
		port = 2408;
		string text = endpoint.Trim();
		if (text.IsNullOrEmpty())
		{
			return false;
		}
		string text2;
		int num3;
		if (text[0] == '[')
		{
			int num = text.IndexOf(']');
			if (num <= 1)
			{
				return false;
			}
			address = text.Substring(1, num - 1).Trim();
			int num2 = checked(num + 1);
			if (num2 < text.Length && text[num2] == ':')
			{
				text2 = text;
				num3 = checked(num2 + 1);
				if (int.TryParse(text2.Substring(num3, text2.Length - num3).Trim(), out var result) && result > 0 && result <= 65535)
				{
					port = result;
				}
			}
			return address.IsNotEmpty();
		}
		int num4 = text.LastIndexOf(':');
		if (num4 <= 0)
		{
			address = text;
			return true;
		}
		address = text.Substring(0, num4).Trim();
		text2 = text;
		num3 = checked(num4 + 1);
		string s = text2.Substring(num3, text2.Length - num3).Trim();
		if (address.IsNullOrEmpty())
		{
			return false;
		}
		if (int.TryParse(s, out var result2) && result2 > 0 && result2 <= 65535)
		{
			port = result2;
			return true;
		}
		address = text;
		return true;
	}
}
