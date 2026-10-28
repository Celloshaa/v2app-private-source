using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Handler.Fmt;

public class Hysteria2Fmt : BaseFmt
{
	public static ProfileItem? Resolve(string str, out string msg)
	{
		msg = ResUI.ConfigurationFormatIncorrect;
		ProfileItem item = new ProfileItem
		{
			ConfigType = EConfigType.Hysteria2
		};
		Uri uri = Utils.TryUri(str);
		if (uri == null)
		{
			return null;
		}
		item.Address = uri.IdnHost;
		item.Port = ((uri.Port == -1) ? 443 : uri.Port);
		item.Remarks = uri.GetComponents(UriComponents.Fragment, UriFormat.Unescaped);
		item.Password = Utils.UrlDecode(uri.UserInfo);
		NameValueCollection query = Utils.ParseQueryString(uri.Query);
		BaseFmt.ResolveUriQuery(query, ref item);
		ResolveHy2UriQuery(query, ref item);
		return item;
	}

	public static string? ToUri(ProfileItem? item)
	{
		if (item == null)
		{
			return null;
		}
		if (!item.GetProtocolExtra().Hy2RealmUrl.TrimEx().IsNullOrEmpty())
		{
			return ToUriForRealm(item);
		}
		string remark = string.Empty;
		if (item.Remarks.IsNotEmpty())
		{
			remark = "#" + Utils.UrlEncode(item.Remarks);
		}
		Dictionary<string, string> dicQuery = new Dictionary<string, string>();
		BaseFmt.ToUriQueryLite(item, ref dicQuery);
		ToHy2UriQuery(item, ref dicQuery);
		return BaseFmt.ToUri(EConfigType.Hysteria2, item.Address, item.Port, item.Password, dicQuery, remark);
	}

	public static ProfileItem? ResolveFull2(string strData, string? subRemarks)
	{
		if (BaseFmt.Contains(strData, "server", "auth", "up", "down", "listen"))
		{
			string address = BaseFmt.WriteAllText(strData);
			return new ProfileItem
			{
				CoreType = ECoreType.hysteria2,
				Address = address,
				Remarks = (subRemarks ?? "hysteria2_custom")
			};
		}
		return null;
	}

	public static ProfileItem? ResolveRealm(string str, out string msg)
	{
		msg = ResUI.ConfigurationFormatIncorrect;
		ProfileItem item = new ProfileItem
		{
			ConfigType = EConfigType.Hysteria2
		};
		int length = "hysteria2+".Length;
		if (!HyRealm.TryParse(str.Substring(length, str.Length - length), out HyRealm realm) || realm == null)
		{
			return null;
		}
		Uri uri = Utils.TryUri(str);
		if (uri == null)
		{
			return null;
		}
		item.Address = realm.RendezvousHost;
		item.Port = realm.RendezvousPort;
		item.Remarks = uri.GetComponents(UriComponents.Fragment, UriFormat.Unescaped);
		NameValueCollection query = Utils.ParseQueryString(uri.Query);
		BaseFmt.ResolveUriQuery(query, ref item);
		string queryDecoded = BaseFmt.GetQueryDecoded(query, "auth");
		if (queryDecoded.IsNullOrEmpty())
		{
			return null;
		}
		item.Password = queryDecoded;
		ResolveHy2UriQuery(query, ref item);
		item.SetProtocolExtra(item.GetProtocolExtra()with
		{
			Hy2RealmUrl = realm.ToUri()
		});
		msg = string.Empty;
		return item;
	}

	public static string? ToUriForRealm(ProfileItem? item)
	{
		if (item == null)
		{
			return null;
		}
		if (!HyRealm.TryParse(item.GetProtocolExtra().Hy2RealmUrl, out HyRealm realm) || realm == null)
		{
			return null;
		}
		string value = string.Empty;
		if (item.Remarks.IsNotEmpty())
		{
			value = "#" + Utils.UrlEncode(item.Remarks);
		}
		Dictionary<string, string> dicQuery = new Dictionary<string, string>();
		BaseFmt.ToUriQueryLite(item, ref dicQuery);
		ToHy2UriQuery(item, ref dicQuery);
		dicQuery.Add("auth", Utils.UrlEncode(item.Password));
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append('?');
		foreach (KeyValuePair<string, string> item2 in dicQuery)
		{
			stringBuilder.Append(item2.Key);
			stringBuilder.Append('=');
			stringBuilder.Append(item2.Value);
			stringBuilder.Append('&');
		}
		foreach (string stun in realm.StunList)
		{
			stringBuilder.Append("stun=");
			stringBuilder.Append(Utils.UrlEncode(stun));
			stringBuilder.Append('&');
		}
		string value2 = stringBuilder.ToString().TrimEnd('&');
		string value3 = $"{Utils.UrlEncode(realm.Token)}@{BaseFmt.GetIpv6(realm.RendezvousHost)}:{realm.RendezvousPort}";
		string value4 = (realm.IsHttp ? "hysteria2+realm+http://" : "hysteria2+realm://");
		return $"{value4}{value3}/{realm.RealmName}{value2}{value}";
	}

	private static void ResolveHy2UriQuery(NameValueCollection query, ref ProfileItem item)
	{
		if (BaseFmt.GetQueryValue(query, "insecure") == "1")
		{
			item.AllowInsecure = "true";
		}
		if (item.CertSha.IsNullOrEmpty())
		{
			string queryDecoded = BaseFmt.GetQueryDecoded(query, "pinSHA256");
			item.CertSha = queryDecoded;
			if (!queryDecoded.IsNullOrEmpty())
			{
				item.AllowInsecure = "true";
			}
		}
		item.EchConfigList = BaseFmt.GetQueryDecoded(query, "ech");
		item.SetProtocolExtra(item.GetProtocolExtra()with
		{
			Ports = BaseFmt.GetQueryDecoded(query, "mport"),
			SalamanderPass = BaseFmt.GetQueryDecoded(query, "obfs-password"),
			GeckoMinPacketSize = BaseFmt.GetQueryDecoded(query, "minPacketSize"),
			GeckoMaxPacketSize = BaseFmt.GetQueryDecoded(query, "maxPacketSize")
		});
		if (BaseFmt.GetQueryDecoded(query, "obfs") == "gecko")
		{
			ProtocolExtraItem protocolExtraItem = item.GetProtocolExtra();
			if (protocolExtraItem.GeckoMinPacketSize.IsNullOrEmpty())
			{
				protocolExtraItem = protocolExtraItem with
				{
					GeckoMinPacketSize = "512"
				};
			}
			if (protocolExtraItem.GeckoMaxPacketSize.IsNullOrEmpty())
			{
				protocolExtraItem = protocolExtraItem with
				{
					GeckoMaxPacketSize = "1200"
				};
			}
			item.SetProtocolExtra(protocolExtraItem);
		}
	}

	private static void ToHy2UriQuery(ProfileItem item, ref Dictionary<string, string> dicQuery)
	{
		if (item.GetAllowInsecure())
		{
			dicQuery.Add("insecure", "1");
		}
		if (!item.CertSha.IsNullOrEmpty() && !item.CertSha.Contains(','))
		{
			string certSha = item.CertSha;
			dicQuery.Add("pinSHA256", Utils.UrlEncode(certSha));
		}
		else if (!item.Cert.IsNullOrEmpty())
		{
			string leafCertSha256Thumbprint = CertPemManager.GetLeafCertSha256Thumbprint(item.Cert);
			if (leafCertSha256Thumbprint != null && leafCertSha256Thumbprint.Length > 0)
			{
				dicQuery.Add("pinSHA256", Utils.UrlEncode(leafCertSha256Thumbprint));
			}
		}
		if (!item.EchConfigList.IsNullOrEmpty())
		{
			dicQuery.Add("ech", Utils.UrlEncode(item.EchConfigList));
		}
		ProtocolExtraItem protocolExtra = item.GetProtocolExtra();
		bool flag = !protocolExtra.GeckoMinPacketSize.IsNullOrEmpty() || !protocolExtra.GeckoMaxPacketSize.IsNullOrEmpty();
		if (!protocolExtra.SalamanderPass.IsNullOrEmpty())
		{
			dicQuery.Add("obfs", flag ? "gecko" : "salamander");
			dicQuery.Add("obfs-password", Utils.UrlEncode(protocolExtra.SalamanderPass));
			if (flag)
			{
				dicQuery.Add("minPacketSize", protocolExtra.GeckoMinPacketSize);
				dicQuery.Add("maxPacketSize", protocolExtra.GeckoMaxPacketSize);
			}
		}
		if (!protocolExtra.Ports.IsNullOrEmpty())
		{
			dicQuery.Add("mport", Utils.UrlEncode(protocolExtra.Ports.Replace(':', '-')));
		}
	}
}
