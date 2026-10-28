using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler.Fmt;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Handler.Builder;

public class NodeValidator
{
	private class ValidationContext
	{
		public List<string> Errors { get; } = new List<string>();

		public List<string> Warnings { get; } = new List<string>();

		public void Error(string message)
		{
			Errors.Add(message);
		}

		public void Warning(string message)
		{
			Warnings.Add(message);
		}

		public void Assert(bool condition, string errorMsg)
		{
			if (!condition)
			{
				Error(errorMsg);
			}
		}

		public NodeValidatorResult ToResult()
		{
			return new NodeValidatorResult(Errors, Warnings);
		}
	}

	private static readonly HashSet<string> SingboxUnsupportedTransports = new HashSet<string> { "kcp", "xhttp" };

	private static readonly HashSet<EConfigType> SingboxTransportSupportedProtocols = new HashSet<EConfigType>
	{
		EConfigType.VMess,
		EConfigType.VLESS,
		EConfigType.Trojan,
		EConfigType.Shadowsocks
	};

	private static readonly HashSet<string> SingboxShadowsocksAllowedTransports = new HashSet<string> { "raw", "ws" };

	public static NodeValidatorResult Validate(ProfileItem item, ECoreType coreType)
	{
		ValidationContext validationContext = new ValidationContext();
		ValidateNodeAndCoreSupport(item, coreType, validationContext);
		return validationContext.ToResult();
	}

	private static void ValidateNodeAndCoreSupport(ProfileItem item, ECoreType coreType, ValidationContext v)
	{
		if (item.ConfigType == EConfigType.Custom)
		{
			return;
		}
		if (item.ConfigType == EConfigType.SlipNet)
		{
			v.Assert(SlipNetFmt.IsSupportedUri(item.Address), string.Format(ResUI.MsgInvalidProperty, ResUI.TbAddress));
		}
		else if (item.ConfigType == EConfigType.Outbound)
		{
			if (item.CoreType != coreType)
			{
				v.Error(string.Format(ResUI.MsgCoreNotSupportProtocol, coreType.ToString(), item.ConfigType));
			}
		}
		else
		{
			if (item.ConfigType.IsGroupType())
			{
				return;
			}
			v.Assert(!item.Address.IsNullOrEmpty(), string.Format(ResUI.MsgInvalidProperty, ResUI.TbAddress));
			int port = item.Port;
			v.Assert(port > 0 && port <= 65535, string.Format(ResUI.MsgInvalidProperty, ResUI.TbPort));
			string network = item.GetNetwork();
			switch (coreType)
			{
			case ECoreType.sing_box:
			{
				string text = ValidateSingboxTransport(item.ConfigType, network);
				if (text != null)
				{
					v.Error(text);
				}
				if (!Global.SingboxSupportConfigType.Contains(item.ConfigType))
				{
					v.Error(string.Format(ResUI.MsgCoreNotSupportProtocol, "sing_box", item.ConfigType));
				}
				break;
			}
			case ECoreType.Xray:
				if (!Global.XraySupportConfigType.Contains(item.ConfigType))
				{
					v.Error(string.Format(ResUI.MsgCoreNotSupportProtocol, "Xray", item.ConfigType));
				}
				break;
			}
			ProtocolExtraItem protocolExtra = item.GetProtocolExtra();
			switch (item.ConfigType)
			{
			case EConfigType.VMess:
				v.Assert(!item.Password.IsNullOrEmpty() && Utils.IsGuidByParse(item.Password), string.Format(ResUI.MsgInvalidProperty, ResUI.TbId));
				break;
			case EConfigType.VLESS:
				v.Assert(!item.Password.IsNullOrEmpty() && (Utils.IsGuidByParse(item.Password) || item.Password.Length <= 30), string.Format(ResUI.MsgInvalidProperty, ResUI.TbId5));
				v.Assert(Global.Flows.Contains(protocolExtra.Flow ?? string.Empty), string.Format(ResUI.MsgInvalidProperty, ResUI.TbFlow5));
				break;
			case EConfigType.Shadowsocks:
				v.Assert(!item.Password.IsNullOrEmpty(), string.Format(ResUI.MsgInvalidProperty, ResUI.TbId3));
				v.Assert(!string.IsNullOrEmpty(protocolExtra.SsMethod) && Global.SsSecuritiesInSingbox.Contains(protocolExtra.SsMethod), string.Format(ResUI.MsgInvalidProperty, ResUI.TbSecurity3));
				break;
			}
			if (coreType == ECoreType.Xray && (protocolExtra.Flow ?? string.Empty).StartsWith("xtls", StringComparison.OrdinalIgnoreCase) && item.MuxEnabled == true)
			{
				v.Warning(string.Format(ResUI.MsgOptionsConflict, "XTLS", "Mux.Cool"));
			}
			bool flag = item.GetNetwork() == "ws" && item.EchConfigList.IsNullOrEmpty();
			if (flag)
			{
				string text2 = item.GetAlpn()?.FirstOrDefault();
				bool flag2 = ((text2 == "h3" || text2 == "h2") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				v.Warning("WebSocket but ALPN is set to " + item.Alpn + ", the core may ignore the ALPN setting or cause unexpected issues.");
			}
			if (item.StreamSecurity == "tls")
			{
				bool flag3 = !item.Cert.IsNullOrEmpty();
				if (!item.Cert.IsNullOrEmpty() && CertPemManager.ParsePemChain(item.Cert).Count == 0)
				{
					v.Error(string.Format(ResUI.MsgInvalidProperty, ResUI.TbFullCertTips));
					flag3 = false;
				}
				if ((coreType == ECoreType.Xray && item.GetAllowInsecure() && !flag3 && item.CertSha.IsNullOrEmpty()) || (coreType == ECoreType.sing_box && item.GetAllowInsecure() && !flag3))
				{
					if (coreType == ECoreType.Xray)
					{
						v.Warning(ResUI.MsgAllowInsecureDeprecated);
					}
					v.Warning(ResUI.MsgInsecureConfiguration);
				}
			}
			if (item.StreamSecurity == "reality")
			{
				v.Assert(!item.PublicKey.IsNullOrEmpty(), string.Format(ResUI.MsgInvalidProperty, ResUI.TbPublicKey));
			}
			TransportExtraItem transportExtra = item.GetTransportExtra();
			if (item.Network == "xhttp" && !transportExtra.XhttpExtra.IsNullOrEmpty() && !(JsonUtils.ParseJson(transportExtra.XhttpExtra) is JsonObject))
			{
				v.Error(string.Format(ResUI.MsgInvalidProperty, ResUI.TransportExtra));
			}
			if (!item.Finalmask.IsNullOrEmpty() && !(JsonUtils.ParseJson(item.Finalmask) is JsonObject))
			{
				v.Error(string.Format(ResUI.MsgInvalidProperty, ResUI.TbFinalmask));
			}
		}
	}

	private static string? ValidateSingboxTransport(EConfigType configType, string net)
	{
		if (SingboxUnsupportedTransports.Contains(net))
		{
			return string.Format(ResUI.MsgCoreNotSupportNetwork, "sing_box", net);
		}
		if (!SingboxTransportSupportedProtocols.Contains(configType) && net != "raw")
		{
			return string.Format(ResUI.MsgCoreNotSupportProtocolTransport, "sing_box", configType.ToString(), net);
		}
		if (configType == EConfigType.Shadowsocks && !SingboxShadowsocksAllowedTransports.Contains(net))
		{
			return string.Format(ResUI.MsgCoreNotSupportProtocolTransport, "sing_box", configType.ToString(), net);
		}
		return null;
	}
}
