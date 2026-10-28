using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ServiceLib.Common;

namespace ServiceLib.Models.Dto;

public record HyRealm(bool IsHttp, string Token, string RendezvousHost, int RendezvousPort, string RealmName, List<string> StunList)
{
	public string RendezvousHostPort
	{
		get
		{
			if (RendezvousPort <= 0)
			{
				return RendezvousHost;
			}
			return $"{RendezvousHost}:{RendezvousPort}";
		}
	}

	public string ToServerUrl()
	{
		return (IsHttp ? "http" : "https") + "://" + RendezvousHostPort;
	}

	public static bool TryParse(string? str, out HyRealm? realm)
	{
		realm = null;
		if (str == null)
		{
			return false;
		}
		try
		{
			bool flag = str.StartsWith("realm+http://");
			string value = (flag ? "realm+http://" : "realm://");
			if (!str.StartsWith(value))
			{
				return false;
			}
			Uri uri = new Uri(str);
			string token = Utils.UrlDecode(uri.UserInfo);
			string host = uri.Host;
			int rendezvousPort = ((!uri.IsDefaultPort) ? uri.Port : (flag ? 80 : 443));
			string realmName = uri.AbsolutePath.TrimStart('/');
			List<string> list = new List<string>();
			string text = uri.Query;
			if (!text.IsNullOrEmpty())
			{
				if (text.StartsWith('?'))
				{
					text = text.Substring(1);
				}
				string[] array = text.Split('&', StringSplitOptions.RemoveEmptyEntries);
				foreach (string text2 in array)
				{
					int num = text2.IndexOf('=');
					if (num > 0 && text2.Substring(0, num).Equals("stun", StringComparison.OrdinalIgnoreCase))
					{
						string url = text2.Substring(checked(num + 1));
						list.Add(Utils.UrlDecode(url));
					}
				}
			}
			realm = new HyRealm(flag, token, host, rendezvousPort, realmName, list);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public string ToUri()
	{
		string obj = (IsHttp ? "realm+http://" : "realm://");
		UriBuilder uriBuilder = new UriBuilder
		{
			Scheme = (IsHttp ? "http" : "realm"),
			Host = RendezvousHost,
			Port = RendezvousPort,
			Path = "/" + RealmName,
			UserName = Utils.UrlEncode(Token)
		};
		List<string> stunList = StunList;
		if (stunList != null && stunList.Count > 0)
		{
			string query = string.Join('&', StunList.Select((string s) => "stun=" + s));
			uriBuilder.Query = query;
		}
		return obj + uriBuilder.Uri.GetComponents(UriComponents.StrongAuthority | UriComponents.PathAndQuery, UriFormat.UriEscaped);
	}

	public string ToUriForFinalmask()
	{
		string value = (IsHttp ? "realm+http://" : "realm://");
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(value);
		stringBuilder.Append(Utils.UrlEncode(Token));
		stringBuilder.Append('@');
		stringBuilder.Append(RendezvousHostPort);
		stringBuilder.Append('/');
		stringBuilder.Append(Utils.UrlEncode(RealmName));
		return stringBuilder.ToString();
	}
}
