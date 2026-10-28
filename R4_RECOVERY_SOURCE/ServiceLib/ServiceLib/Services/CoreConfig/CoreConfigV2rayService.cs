using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Services.CoreConfig;

public class CoreConfigV2rayService(CoreConfigContext context)
{
	private static readonly string _tag = "CoreConfigV2rayService";

	private readonly Config _config = context.AppConfig;

	private readonly ProfileItem _node = context.Node;

	private V2rayConfig _coreConfig = new V2rayConfig();

	public RetResult GenerateClientConfigContent()
	{
		RetResult retResult = new RetResult();
		try
		{
			if (_node == null || !_node.IsValid())
			{
				retResult.Msg = ResUI.CheckServerSettings;
				return retResult;
			}
			if (_node.GetNetwork() == "quic")
			{
				retResult.Msg = ResUI.Incorrectconfiguration + " - " + _node.GetNetwork();
				return retResult;
			}
			retResult.Msg = ResUI.InitialConfiguration;
			string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleClientConfig");
			if (embedText.IsNullOrEmpty())
			{
				retResult.Msg = ResUI.FailedGetDefaultConfiguration;
				return retResult;
			}
			_coreConfig = JsonUtils.Deserialize<V2rayConfig>(embedText);
			if (_coreConfig == null)
			{
				retResult.Msg = ResUI.FailedGenDefaultConfiguration;
				return retResult;
			}
			GenLog();
			GenInbounds();
			GenOutbounds();
			GenRouting();
			GenDns();
			GenStatistic();
			if (_config.CoreBasicItem.EnableFragment)
			{
				ApplyOutboundFragment();
			}
			if (_config.CoreBasicItem.EnableFinalFragment)
			{
				ApplyFinalFragment();
			}
			RulesItem4Ray rulesItem4Ray = BuildFinalRule();
			if (!string.IsNullOrEmpty(rulesItem4Ray?.balancerTag))
			{
				_coreConfig.routing.rules.Add(rulesItem4Ray);
			}
			retResult.Msg = string.Format(ResUI.SuccessfulConfiguration, "");
			retResult.Success = true;
			retResult.Data = ApplyFinalConfigModifiers();
			return retResult;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			retResult.Msg = ResUI.FailedGenDefaultConfiguration;
			return retResult;
		}
	}

	public RetResult GenerateClientSpeedtestConfig(List<ServerTestItem> selecteds)
	{
		RetResult retResult = new RetResult();
		checked
		{
			try
			{
				retResult.Msg = ResUI.InitialConfiguration;
				string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleClientConfig");
				string embedText2 = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleOutbound");
				if (embedText.IsNullOrEmpty() || embedText2.IsNullOrEmpty())
				{
					retResult.Msg = ResUI.FailedGetDefaultConfiguration;
					return retResult;
				}
				_coreConfig = JsonUtils.Deserialize<V2rayConfig>(embedText);
				if (_coreConfig == null)
				{
					retResult.Msg = ResUI.FailedGenDefaultConfiguration;
					return retResult;
				}
				var (list, list2) = Utils.GetActiveNetworkInfo();
				GenLog();
				_coreConfig.inbounds.Clear();
				_coreConfig.outbounds.Clear();
				_coreConfig.routing.rules.Clear();
				int num = AppManager.Instance.GetLocalPort(EInboundProtocol.speedtest);
				foreach (ServerTestItem selected in selecteds)
				{
					if ((!Global.XraySupportConfigType.Contains(selected.ConfigType) && !selected.ConfigType.IsGroupType() && selected.ConfigType != EConfigType.Outbound) || (!selected.ConfigType.IsComplexType() && selected.Port <= 0))
					{
						continue;
					}
					string valueOrDefault = context.ServerTestItemMap.GetValueOrDefault(selected.IndexId, selected.IndexId);
					ProfileItem valueOrDefault2 = context.AllProxiesMap.GetValueOrDefault(valueOrDefault);
					if (valueOrDefault2 == null || valueOrDefault2.ConfigType == EConfigType.Custom || !valueOrDefault2.IsValid())
					{
						continue;
					}
					int port = num;
					int k;
					for (k = num; k < 65536; k++)
					{
						if ((list == null || list.FindIndex((IPEndPoint _it) => _it.Port == k) < 0) && (list2 == null || list2.FindIndex((TcpConnectionInformation _it) => _it.LocalEndPoint.Port == k) < 0))
						{
							port = k;
							num = port + 1;
							break;
						}
					}
					if (list == null || list.FindIndex((IPEndPoint _it) => _it.Port == port) < 0)
					{
						selected.Port = port;
						selected.AllowTest = true;
						Inbounds4Ray inbounds4Ray = new Inbounds4Ray
						{
							listen = "127.0.0.1",
							port = port,
							protocol = "mixed",
							settings = new Inboundsettings4Ray
							{
								udp = true,
								auth = "noauth"
							}
						};
						inbounds4Ray.tag = inbounds4Ray.protocol + inbounds4Ray.port;
						_coreConfig.inbounds.Add(inbounds4Ray);
						string tag = "proxy" + inbounds4Ray.port;
						bool flag = false;
						List<Outbounds4Ray> list3 = new CoreConfigV2rayService(context with
						{
							Node = valueOrDefault2
						}).BuildAllProxyOutbounds(tag);
						_coreConfig.outbounds.AddRange(list3);
						if (list3.Count((Outbounds4Ray n) => n.tag.StartsWith(tag)) > 1)
						{
							flag = true;
							EMultipleLoad valueOrDefault3 = _node.GetProtocolExtra().MultipleLoad.GetValueOrDefault();
							GenObservatory(valueOrDefault3, tag);
							GenBalancer(valueOrDefault3, tag);
						}
						RulesItem4Ray rulesItem4Ray = new RulesItem4Ray();
						int num2 = 1;
						List<string> list4 = new List<string>(num2);
						CollectionsMarshal.SetCount(list4, num2);
						Span<string> span = CollectionsMarshal.AsSpan(list4);
						int index = 0;
						span[index] = inbounds4Ray.tag;
						rulesItem4Ray.inboundTag = list4;
						rulesItem4Ray.outboundTag = tag;
						rulesItem4Ray.type = "field";
						RulesItem4Ray rulesItem4Ray2 = rulesItem4Ray;
						if (flag)
						{
							rulesItem4Ray2.balancerTag = tag + "-balancer";
							rulesItem4Ray2.outboundTag = null;
						}
						_coreConfig.routing.rules.Add(rulesItem4Ray2);
					}
				}
				if (_config.CoreBasicItem.EnableFragment)
				{
					ApplyOutboundFragment();
				}
				if (_config.CoreBasicItem.EnableFinalFragment)
				{
					ApplyFinalFragment();
				}
				ApplyOutboundBindInterface();
				ApplyOutboundSendThrough();
				retResult.Success = true;
				retResult.Data = ApplyCustomOutboundReplace();
				return retResult;
			}
			catch (Exception ex)
			{
				Logging.SaveLog(_tag, ex);
				retResult.Msg = ResUI.FailedGenDefaultConfiguration;
				return retResult;
			}
		}
	}

	public RetResult GenerateClientSpeedtestConfig(int port)
	{
		RetResult retResult = new RetResult();
		try
		{
			if (_node == null || !_node.IsValid())
			{
				retResult.Msg = ResUI.CheckServerSettings;
				return retResult;
			}
			if (_node.GetNetwork() == "quic")
			{
				retResult.Msg = ResUI.Incorrectconfiguration + " - " + _node.GetNetwork();
				return retResult;
			}
			string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleClientConfig");
			if (embedText.IsNullOrEmpty())
			{
				retResult.Msg = ResUI.FailedGetDefaultConfiguration;
				return retResult;
			}
			_coreConfig = JsonUtils.Deserialize<V2rayConfig>(embedText);
			if (_coreConfig == null)
			{
				retResult.Msg = ResUI.FailedGenDefaultConfiguration;
				return retResult;
			}
			GenLog();
			GenOutbounds();
			_coreConfig.routing.domainStrategy = "AsIs";
			_coreConfig.routing.rules.Clear();
			_coreConfig.inbounds.Clear();
			_coreConfig.inbounds.Add(new Inbounds4Ray
			{
				tag = $"{0}{port}",
				listen = "127.0.0.1",
				port = port,
				protocol = "mixed",
				settings = new Inboundsettings4Ray
				{
					udp = true,
					auth = "noauth"
				}
			});
			_coreConfig.routing.rules.Add(BuildFinalRule());
			if (_config.CoreBasicItem.EnableFragment)
			{
				ApplyOutboundFragment();
			}
			if (_config.CoreBasicItem.EnableFinalFragment)
			{
				ApplyFinalFragment();
			}
			ApplyOutboundBindInterface();
			ApplyOutboundSendThrough();
			retResult.Msg = string.Format(ResUI.SuccessfulConfiguration, "");
			retResult.Success = true;
			retResult.Data = ApplyCustomOutboundReplace();
			return retResult;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			retResult.Msg = ResUI.FailedGenDefaultConfiguration;
			return retResult;
		}
	}

	private void GenObservatory(EMultipleLoad multipleLoad, string baseTagName = "proxy")
	{
		List<string> list = new List<string>();
		list.AddRange(_coreConfig.burstObservatory?.subjectSelector ?? new List<string>());
		list.AddRange(_coreConfig.observatory?.subjectSelector ?? new List<string>());
		if (list.Any(baseTagName.StartsWith))
		{
			return;
		}
		string text = list.FirstOrDefault((string s) => s.StartsWith(baseTagName));
		if (text != null)
		{
			baseTagName = text;
			BurstObservatory4Ray? burstObservatory = _coreConfig.burstObservatory;
			if (burstObservatory != null && burstObservatory.subjectSelector?.Contains(baseTagName) == true)
			{
				_coreConfig.burstObservatory.subjectSelector.Remove(baseTagName);
				_coreConfig.burstObservatory.subjectSelector.Insert(0, baseTagName);
			}
			Observatory4Ray? observatory = _coreConfig.observatory;
			if (observatory != null && observatory.subjectSelector?.Contains(baseTagName) == true)
			{
				_coreConfig.observatory.subjectSelector.Remove(baseTagName);
				_coreConfig.observatory.subjectSelector.Insert(0, baseTagName);
			}
		}
		else if ((multipleLoad == EMultipleLoad.Fallback || multipleLoad == EMultipleLoad.LeastLoad) ? true : false)
		{
			if (_coreConfig.burstObservatory == null)
			{
				V2rayConfig coreConfig = _coreConfig;
				BurstObservatory4Ray burstObservatory4Ray = new BurstObservatory4Ray();
				int num = 1;
				List<string> list2 = new List<string>(num);
				CollectionsMarshal.SetCount(list2, num);
				Span<string> span = CollectionsMarshal.AsSpan(list2);
				int index = 0;
				span[index] = baseTagName;
				burstObservatory4Ray.subjectSelector = list2;
				burstObservatory4Ray.pingConfig = new BurstObservatoryPingConfig4Ray
				{
					destination = AppManager.Instance.Config.SpeedTestItem.SpeedPingTestUrl,
					interval = "5m",
					timeout = "30s",
					sampling = 2
				};
				coreConfig.burstObservatory = burstObservatory4Ray;
			}
			else
			{
				BurstObservatory4Ray burstObservatory2 = _coreConfig.burstObservatory;
				if (burstObservatory2.subjectSelector == null)
				{
					List<string> list3 = (burstObservatory2.subjectSelector = new List<string>());
				}
				_coreConfig.burstObservatory.subjectSelector.Add(baseTagName);
			}
		}
		else
		{
			if (multipleLoad != EMultipleLoad.LeastPing)
			{
				return;
			}
			if (_coreConfig.observatory == null)
			{
				V2rayConfig coreConfig2 = _coreConfig;
				Observatory4Ray observatory4Ray = new Observatory4Ray();
				int index = 1;
				List<string> list5 = new List<string>(index);
				CollectionsMarshal.SetCount(list5, index);
				Span<string> span2 = CollectionsMarshal.AsSpan(list5);
				int num = 0;
				span2[num] = baseTagName;
				observatory4Ray.subjectSelector = list5;
				observatory4Ray.probeUrl = AppManager.Instance.Config.SpeedTestItem.SpeedPingTestUrl;
				observatory4Ray.probeInterval = "3m";
				observatory4Ray.enableConcurrency = true;
				coreConfig2.observatory = observatory4Ray;
			}
			else
			{
				Observatory4Ray observatory2 = _coreConfig.observatory;
				if (observatory2.subjectSelector == null)
				{
					List<string> list3 = (observatory2.subjectSelector = new List<string>());
				}
				_coreConfig.observatory.subjectSelector.Add(baseTagName);
			}
		}
	}

	private void GenBalancer(EMultipleLoad multipleLoad, string selector = "proxy")
	{
		string text = multipleLoad switch
		{
			EMultipleLoad.Random => "random", 
			EMultipleLoad.RoundRobin => "roundRobin", 
			EMultipleLoad.LeastPing => "leastPing", 
			EMultipleLoad.LeastLoad => "leastLoad", 
			EMultipleLoad.Fallback => "leastLoad", 
			_ => "roundRobin", 
		};
		string tag = selector + "-balancer";
		BalancersItem4Ray balancersItem4Ray = new BalancersItem4Ray();
		int num = 1;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		int index = 0;
		span[index] = selector;
		balancersItem4Ray.selector = list;
		balancersItem4Ray.strategy = new BalancersStrategy4Ray
		{
			type = text,
			settings = ((text == "leastLoad") ? new BalancersStrategySettings4Ray
			{
				expected = 1,
				tolerance = ((multipleLoad == EMultipleLoad.Fallback) ? new double?(0.2) : ((double?)null)),
				maxRTT = ((multipleLoad == EMultipleLoad.Fallback) ? "5000ms" : null)
			} : null)
		};
		balancersItem4Ray.tag = tag;
		BalancersItem4Ray item = balancersItem4Ray;
		Routing4Ray routing = _coreConfig.routing;
		if (routing.balancers == null)
		{
			List<BalancersItem4Ray> list2 = (routing.balancers = new List<BalancersItem4Ray>());
		}
		_coreConfig.routing.balancers.Add(item);
	}

	private string ApplyFinalConfigModifiers()
	{
		ApplyOutboundBindInterface();
		ApplyOutboundSendThrough();
		string coreConfigContent = ApplyCustomOutboundReplace();
		return ApplyFullConfigTemplate(coreConfigContent);
	}

	private string ApplyCustomOutboundReplace()
	{
		string text = JsonUtils.Serialize(_coreConfig);
		if (context.CustomOutboundMap.Count == 0)
		{
			return text;
		}
		JsonObject jsonObject = JsonNode.Parse(text) as JsonObject;
		JsonArray jsonArray = (jsonObject?["outbounds"] as JsonArray) ?? new JsonArray();
		foreach (Outbounds4Ray item in _coreConfig.outbounds ?? new List<Outbounds4Ray>())
		{
			if (!context.CustomOutboundMap.TryGetValue(item, out string value))
			{
				continue;
			}
			string outboundTag = item.tag;
			string text2 = item.streamSettings?.sockopt?.dialerProxy ?? string.Empty;
			string text3 = item.streamSettings?.sockopt?.Interface ?? string.Empty;
			string text4 = context.CustomOutboundContent[value];
			bool flag = text4.Contains("{{tag}}");
			bool flag2 = text4.Contains("{{detour}}");
			bool flag3 = text4.Contains("{{interface}}");
			JsonObject jsonObject2 = JsonUtils.ParseJson(text4.Replace("{{tag}}", outboundTag).Replace("{{detour}}", text2).Replace("{{interface}}", text3)) as JsonObject;
			if (!flag && jsonObject2 != null)
			{
				jsonObject2["tag"] = outboundTag;
			}
			if (!flag2 && !text2.IsNullOrEmpty())
			{
				JsonObject jsonObject3 = jsonObject2;
				JsonNode jsonNode;
				if (jsonObject3["streamSettings"] == null)
				{
					jsonNode = (jsonObject3["streamSettings"] = new JsonObject());
				}
				jsonNode = jsonObject2["streamSettings"];
				if (jsonNode["sockopt"] == null)
				{
					JsonNode jsonNode3 = (jsonNode["sockopt"] = new JsonObject());
				}
				jsonObject2["streamSettings"]["sockopt"]["dialerProxy"] = text2;
				if (jsonObject2["streamSettings"]?["xhttpSettings"]?["extra"]?["downloadSettings"] is JsonObject jsonObject4)
				{
					jsonObject3 = jsonObject4;
					if (jsonObject3["sockopt"] == null)
					{
						jsonNode = (jsonObject3["sockopt"] = new JsonObject());
					}
					jsonObject4["sockopt"]["dialerProxy"] = text2;
				}
			}
			else if (text2.IsNullOrEmpty())
			{
				(jsonObject2?["streamSettings"]?["sockopt"] as JsonObject)?.Remove("dialerProxy");
			}
			if (!flag3 && !text3.IsNullOrEmpty())
			{
				JsonObject jsonObject3 = jsonObject2;
				JsonNode jsonNode;
				if (jsonObject3["streamSettings"] == null)
				{
					jsonNode = (jsonObject3["streamSettings"] = new JsonObject());
				}
				jsonNode = jsonObject2["streamSettings"];
				if (jsonNode["sockopt"] == null)
				{
					JsonNode jsonNode3 = (jsonNode["sockopt"] = new JsonObject());
				}
				jsonObject2["streamSettings"]["sockopt"]["interface"] = text3;
				if (jsonObject2["streamSettings"]?["xhttpSettings"]?["extra"]?["downloadSettings"] is JsonObject jsonObject5)
				{
					jsonObject3 = jsonObject5;
					if (jsonObject3["sockopt"] == null)
					{
						jsonNode = (jsonObject3["sockopt"] = new JsonObject());
					}
					jsonObject5["sockopt"]["interface"] = text3;
				}
			}
			int num = jsonArray.Select((JsonNode node, int idx) => new { node, idx }).FirstOrDefault(x => x.node?["tag"]?.ToString() == outboundTag)?.idx ?? (-1);
			if (num != -1)
			{
				jsonArray[num] = jsonObject2;
			}
		}
		return JsonUtils.Serialize(jsonObject);
	}

	private string ApplyFullConfigTemplate(string coreConfigContent)
	{
		FullConfigTemplateItem fullConfigTemplate = context.FullConfigTemplate;
		if (fullConfigTemplate == null || !fullConfigTemplate.Enabled)
		{
			return coreConfigContent;
		}
		string text = (context.IsTunEnabled ? fullConfigTemplate.TunConfig : fullConfigTemplate.Config);
		if (text.IsNullOrEmpty())
		{
			return coreConfigContent;
		}
		JsonNode jsonNode = JsonNode.Parse(text);
		if (jsonNode == null)
		{
			return coreConfigContent;
		}
		Routing4Ray routing = _coreConfig.routing;
		if (routing != null && routing.balancers?.Count > 0)
		{
			BalancersItem4Ray balancersItem4Ray = _coreConfig.routing.balancers.FirstOrDefault((BalancersItem4Ray b) => b.tag == "proxy-balancer", null);
			if (balancersItem4Ray != null)
			{
				JsonNode jsonNode2 = jsonNode["routing"]?["rules"];
				if (jsonNode2 != null)
				{
					foreach (JsonNode item in jsonNode2.AsArray())
					{
						if (item["outboundTag"]?.GetValue<string>() == "proxy")
						{
							item.AsObject().Remove("outboundTag");
							item["balancerTag"] = balancersItem4Ray.tag;
						}
					}
				}
			}
			JsonNode jsonNode3 = jsonNode;
			if (jsonNode3["routing"] == null)
			{
				JsonNode jsonNode4 = (jsonNode3["routing"] = new JsonObject());
			}
			if (jsonNode["routing"]["balancers"] is JsonArray jsonArray)
			{
				if (JsonNode.Parse(JsonUtils.Serialize(_coreConfig.routing.balancers)) is JsonArray jsonArray2)
				{
					foreach (JsonNode item2 in jsonArray2)
					{
						jsonArray.Add(item2?.DeepClone());
					}
				}
			}
			else
			{
				jsonNode["routing"]["balancers"] = JsonNode.Parse(JsonUtils.Serialize(_coreConfig.routing.balancers));
			}
		}
		if (_coreConfig.observatory != null)
		{
			if (jsonNode["observatory"] == null)
			{
				jsonNode["observatory"] = JsonNode.Parse(JsonUtils.Serialize(_coreConfig.observatory));
			}
			else
			{
				List<string> subjectSelector = _coreConfig.observatory.subjectSelector;
				subjectSelector?.AddRange(jsonNode["observatory"]?["subjectSelector"]?.AsArray()?.Select((JsonNode x) => x?.GetValue<string>()) ?? Array.Empty<string>());
				JsonNode? jsonNode6 = jsonNode["observatory"];
				if (jsonNode6 != null)
				{
					jsonNode6["subjectSelector"] = JsonNode.Parse(JsonUtils.Serialize(subjectSelector?.Distinct().ToList()));
				}
			}
		}
		if (_coreConfig.burstObservatory != null)
		{
			if (jsonNode["burstObservatory"] == null)
			{
				jsonNode["burstObservatory"] = JsonNode.Parse(JsonUtils.Serialize(_coreConfig.burstObservatory));
			}
			else
			{
				List<string> subjectSelector2 = _coreConfig.burstObservatory.subjectSelector;
				subjectSelector2?.AddRange(jsonNode["burstObservatory"]?["subjectSelector"]?.AsArray()?.Select((JsonNode x) => x?.GetValue<string>()) ?? Array.Empty<string>());
				JsonNode? jsonNode7 = jsonNode["burstObservatory"];
				if (jsonNode7 != null)
				{
					jsonNode7["subjectSelector"] = JsonNode.Parse(JsonUtils.Serialize(subjectSelector2?.Distinct().ToList()));
				}
			}
		}
		JsonArray jsonArray3 = new JsonArray();
		foreach (JsonNode item3 in (JsonNode.Parse(coreConfigContent)?["outbounds"] as JsonArray) ?? new JsonArray())
		{
			bool flag;
			switch (item3?["protocol"]?.ToString()?.ToLower())
			{
			case "blackhole":
			case "dns":
			case "freedom":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				if (fullConfigTemplate.AddProxyOnly == true)
				{
					continue;
				}
			}
			else if (!fullConfigTemplate.ProxyDetour.IsNullOrEmpty() && (item3["streamSettings"]?["sockopt"]?["dialerProxy"].ToString().IsNullOrEmpty() ?? true) && !Utils.IsPrivateNetwork(item3["settings"]?["servers"]?.AsArray()?.FirstOrDefault()?["address"]?.ToString() ?? item3["settings"]?["vnext"]?.AsArray()?.FirstOrDefault()?["address"]?.ToString() ?? string.Empty))
			{
				JsonNode jsonNode3 = item3;
				if (jsonNode3["streamSettings"] == null)
				{
					JsonNode jsonNode4 = (jsonNode3["streamSettings"] = new JsonObject());
				}
				jsonNode3 = item3["streamSettings"];
				if (jsonNode3["sockopt"] == null)
				{
					JsonNode jsonNode4 = (jsonNode3["sockopt"] = new JsonObject());
				}
				item3["streamSettings"]["sockopt"]["dialerProxy"] = fullConfigTemplate.ProxyDetour;
				if (item3["streamSettings"]?["xhttpSettings"]?["extra"]?["downloadSettings"] is JsonObject jsonObject)
				{
					JsonObject jsonObject2 = jsonObject;
					if (jsonObject2["sockopt"] == null)
					{
						jsonNode3 = (jsonObject2["sockopt"] = new JsonObject());
					}
					jsonObject["sockopt"]["dialerProxy"] = fullConfigTemplate.ProxyDetour;
				}
			}
			jsonArray3.Add(JsonUtils.DeepCopy(item3));
		}
		if (jsonNode["outbounds"] is JsonArray jsonArray4)
		{
			foreach (JsonNode item4 in jsonArray4)
			{
				jsonArray3.Add(item4?.DeepClone());
			}
		}
		jsonNode["outbounds"] = jsonArray3;
		return JsonUtils.Serialize(jsonNode);
	}

	private void ApplyOutboundBindInterface()
	{
		string text = _config.CoreBasicItem.BindInterface?.TrimEx();
		if (text.IsNullOrEmpty())
		{
			return;
		}
		foreach (Outbounds4Ray item in _coreConfig.outbounds ?? new List<Outbounds4Ray>())
		{
			if (ShouldBindNet(item))
			{
				Outbounds4Ray outbounds4Ray = item;
				StreamSettings4Ray streamSettings4Ray;
				if (outbounds4Ray.streamSettings == null)
				{
					streamSettings4Ray = (outbounds4Ray.streamSettings = new StreamSettings4Ray());
				}
				streamSettings4Ray = item.streamSettings;
				if (streamSettings4Ray.sockopt == null)
				{
					Sockopt4Ray sockopt4Ray = (streamSettings4Ray.sockopt = new Sockopt4Ray());
				}
				item.streamSettings.sockopt.Interface = text;
				if (item?.streamSettings?.xhttpSettings?.extra != null && JsonUtils.ParseJson(JsonUtils.Serialize(item.streamSettings.xhttpSettings.extra)) is JsonObject jsonObject && jsonObject["downloadSettings"] is JsonObject jsonObject2)
				{
					JsonObject jsonObject3 = (jsonObject2["sockopt"] as JsonObject) ?? new JsonObject();
					jsonObject3["interface"] = text;
					jsonObject2["sockopt"] = jsonObject3;
					item.streamSettings.xhttpSettings.extra = jsonObject;
				}
			}
		}
	}

	private void ApplyOutboundSendThrough()
	{
		string text = _config.CoreBasicItem.SendThrough?.TrimEx();
		if (text.IsNullOrEmpty())
		{
			return;
		}
		foreach (Outbounds4Ray item in _coreConfig.outbounds ?? new List<Outbounds4Ray>())
		{
			item.sendThrough = (ShouldBindNet(item) ? text : null);
		}
	}

	private static bool ShouldBindNet(Outbounds4Ray outbound)
	{
		bool flag;
		switch (outbound.protocol)
		{
		case "freedom":
		case "blackhole":
		case "dns":
		case "loopback":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return false;
		}
		StreamSettings4Ray streamSettings = outbound.streamSettings;
		if (streamSettings != null && streamSettings.sockopt?.dialerProxy.IsNullOrEmpty() == false)
		{
			return false;
		}
		string text = outbound.settings?.address?.ToString() ?? outbound.settings?.peers?.FirstOrDefault()?.endpoint ?? string.Empty;
		if (text.Equals("localhost", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (IPAddress.TryParse(text, out IPAddress address))
		{
			return !IPAddress.IsLoopback(address);
		}
		return true;
	}

	private void GenDns()
	{
		try
		{
			DNSItem rawDnsItem = context.RawDnsItem;
			int index;
			int num;
			if (rawDnsItem != null && rawDnsItem.Enabled)
			{
				GenDnsCustom();
				if (!(_coreConfig.routing.domainStrategy != "IPIfNonMatch"))
				{
					JsonNode jsonNode = JsonUtils.SerializeToNode(_coreConfig.dns);
					if (jsonNode != null)
					{
						jsonNode["tag"] = "dns-module";
						_coreConfig.dns = JsonUtils.Deserialize<Dns4Ray>(JsonUtils.Serialize(jsonNode));
						List<RulesItem4Ray> rules = _coreConfig.routing.rules;
						RulesItem4Ray obj = new RulesItem4Ray
						{
							type = "field"
						};
						num = 1;
						List<string> list = new List<string>(num);
						CollectionsMarshal.SetCount(list, num);
						Span<string> span = CollectionsMarshal.AsSpan(list);
						index = 0;
						span[index] = "dns-module";
						obj.inboundTag = list;
						obj.outboundTag = "proxy";
						rules.Add(obj);
					}
				}
				return;
			}
			SimpleDNSItem simpleDnsItem = context.SimpleDnsItem;
			Dns4Ray dns4Ray = (_coreConfig.dns as Dns4Ray) ?? new Dns4Ray();
			string text = simpleDnsItem?.Strategy4Freedom ?? "AsIs";
			if (text.IsNotEmpty() && text != "AsIs")
			{
				Outbounds4Ray outbounds4Ray = _coreConfig.outbounds.FirstOrDefault((Outbounds4Ray t) => t != null && t.protocol == "freedom" && t.tag == "direct");
				if (outbounds4Ray != null)
				{
					FillSockoptDomainStrategy(outbounds4Ray, text);
				}
			}
			string strategy4Proxy = simpleDnsItem?.Strategy4Proxy ?? "AsIs";
			if (strategy4Proxy.IsNotEmpty() && strategy4Proxy != "AsIs")
			{
				HashSet<string> xraySupportConfigTypeNames = Global.XraySupportConfigType.Select((EConfigType x) => (x != EConfigType.Hysteria2) ? Global.ProtocolTypes[x] : "hysteria").ToHashSet();
				_coreConfig.outbounds.Where((Outbounds4Ray t) => xraySupportConfigTypeNames.Contains(t.protocol)).ToList().ForEach(delegate(Outbounds4Ray outbound)
				{
					outbound.targetStrategy = strategy4Proxy;
				});
			}
			string strategy4DialProxy = simpleDnsItem?.Strategy4ProxyDial ?? "AsIs";
			if (strategy4DialProxy.IsNotEmpty() && strategy4DialProxy != "AsIs")
			{
				HashSet<string> xraySupportConfigTypeNames2 = Global.XraySupportConfigType.Select((EConfigType x) => (x != EConfigType.Hysteria2) ? Global.ProtocolTypes[x] : "hysteria").ToHashSet();
				_coreConfig.outbounds.Where((Outbounds4Ray t) => xraySupportConfigTypeNames2.Contains(t.protocol)).ToList().ForEach(delegate(Outbounds4Ray outbound)
				{
					FillSockoptDomainStrategy(outbound, strategy4DialProxy);
				});
			}
			FillDnsServers(dns4Ray);
			FillDnsHosts(dns4Ray);
			dns4Ray.serveStale = ((simpleDnsItem?.ServeStale ?? false) ? new bool?(true) : ((bool?)null));
			dns4Ray.enableParallelQuery = ((simpleDnsItem?.ParallelQuery ?? false) ? new bool?(true) : ((bool?)null));
			if (simpleDnsItem.BlockAAAAQuery == true)
			{
				dns4Ray.queryStrategy = "UseIPv4";
			}
			string value;
			List<string> list2 = (from server in dns4Ray.servers
				select (!((server as JsonObject)?["tag"] is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out value)) ? null : value into tag
				where tag?.StartsWith("direct-dns", StringComparison.Ordinal) ?? false
				select (tag)).ToList();
			if (list2.Count > 0)
			{
				_coreConfig.routing.rules.Add(new RulesItem4Ray
				{
					type = "field",
					inboundTag = list2,
					outboundTag = "direct"
				});
			}
			RulesItem4Ray rulesItem4Ray = BuildFinalRule();
			dns4Ray.tag = "dns-module";
			List<RulesItem4Ray> rules2 = _coreConfig.routing.rules;
			RulesItem4Ray obj2 = new RulesItem4Ray
			{
				type = "field"
			};
			index = 1;
			List<string> list3 = new List<string>(index);
			CollectionsMarshal.SetCount(list3, index);
			Span<string> span2 = CollectionsMarshal.AsSpan(list3);
			num = 0;
			span2[num] = "dns-module";
			obj2.inboundTag = list3;
			obj2.outboundTag = rulesItem4Ray.outboundTag;
			obj2.balancerTag = rulesItem4Ray.balancerTag;
			rules2.Add(obj2);
			_coreConfig.dns = dns4Ray;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void GenFakeDns()
	{
		string text = (_config.SimpleDNSItem.FakeIPRange.IsNullOrEmpty() ? Global.FakeIPRanges.First() : _config.SimpleDNSItem.FakeIPRange);
		long value = 65535L;
		try
		{
			BigInteger total = IPNetwork2.Parse(text).Total;
			total -= (BigInteger)1;
			if (total > 0L)
			{
				value = ((total >= long.MaxValue) ? long.MaxValue : ((long)total));
			}
		}
		catch
		{
		}
		_coreConfig.fakedns = new FakeDns4Ray
		{
			ipPool = text,
			poolSize = value
		};
	}

	private void FillDnsServers(Dns4Ray dnsItem)
	{
		SimpleDNSItem simpleDnsItem = context.SimpleDnsItem;
		List<string> list = ParseDnsAddresses(simpleDnsItem?.DirectDNS, Global.DomainDirectDNSAddress.First());
		List<string> list2 = ParseDnsAddresses(simpleDnsItem?.RemoteDNS, Global.DomainRemoteDNSAddress.First());
		HashSet<string> hashSet = new HashSet<string>();
		HashSet<string> hashSet2 = new HashSet<string>();
		HashSet<string> hashSet3 = new HashSet<string>();
		HashSet<string> hashSet4 = new HashSet<string>();
		HashSet<string> hashSet5 = new HashSet<string>();
		HashSet<string> hashSet6 = new HashSet<string>();
		string text = string.Empty;
		List<string> dnsAddresses = ParseDnsAddresses(simpleDnsItem?.BootstrapDNS, Global.DomainPureIPDNSAddress.First());
		HashSet<string> hashSet7 = new HashSet<string>();
		foreach (string item6 in list)
		{
			string item = Utils.ParseUrl(item6).domain;
			if (!(item == "localhost") && Utils.IsDomain(item))
			{
				hashSet7.Add("full:" + item);
			}
		}
		foreach (string item7 in list2)
		{
			string item2 = Utils.ParseUrl(item7).domain;
			if (!(item2 == "localhost") && Utils.IsDomain(item2))
			{
				hashSet7.Add("full:" + item2);
			}
		}
		if (!string.IsNullOrEmpty(simpleDnsItem?.DirectExpectedIPs))
		{
			hashSet6 = (from s in Utils.String2List(simpleDnsItem.DirectExpectedIPs) ?? new List<string>()
				select s.Trim() into s
				where !string.IsNullOrEmpty(s)
				select s).ToHashSet();
			foreach (string item8 in from region in hashSet6.Where((string ip) => ip.StartsWith("geoip:", StringComparison.OrdinalIgnoreCase)).Select(delegate(string ip)
				{
					int length = "geoip:".Length;
					return ip.Substring(length, ip.Length - length);
				})
				where !string.IsNullOrEmpty(region)
				select region)
			{
				text = item8;
			}
		}
		RoutingItem? routingItem = context.RoutingItem;
		List<RulesItem> list3 = null;
		list3 = JsonUtils.Deserialize<List<RulesItem>>(routingItem?.RuleSet) ?? new List<RulesItem>();
		foreach (RulesItem item9 in list3)
		{
			if (!item9.Enabled || item9.Domain == null || item9.Domain.Count == 0 || item9.RuleType == ERuleType.Routing)
			{
				continue;
			}
			foreach (string item10 in item9.Domain)
			{
				if (item10.StartsWith('#'))
				{
					continue;
				}
				string text2 = item10.Replace("<COMMA>", ",");
				if (item9.OutboundTag == "direct")
				{
					if (text2.StartsWith("geosite:") || text2.StartsWith("ext:"))
					{
						((!text.IsNullOrEmpty() && (text2.EndsWith("-" + text) || text2.EndsWith("@" + text) || text2 == "geosite:" + text)) ? hashSet5 : hashSet2).Add(text2);
					}
					else
					{
						hashSet.Add(text2);
					}
				}
				else if (item9.OutboundTag != "block")
				{
					if (text2.StartsWith("geosite:") || text2.StartsWith("ext:"))
					{
						hashSet4.Add(text2);
					}
					else
					{
						hashSet3.Add(text2);
					}
				}
			}
		}
		Dns4Ray dns4Ray = dnsItem;
		if (dns4Ray.servers == null)
		{
			List<object> list4 = (dns4Ray.servers = new List<object>());
		}
		int directDnsTagIndex = 1;
		if (hashSet7.Count > 0)
		{
			AddDnsServers(dnsAddresses, hashSet7);
		}
		if (context.ProtectDomainList.Count > 0)
		{
			AddDnsServers(list, context.ProtectDomainList, isDirectDns: true);
		}
		if (simpleDnsItem.FakeIP == true)
		{
			HashSet<string> hashSet8 = new HashSet<string>(hashSet3);
			hashSet8.UnionWith(hashSet4);
			if (simpleDnsItem.GlobalFakeIp != false)
			{
				hashSet8.UnionWith(hashSet);
				hashSet8.UnionWith(hashSet2);
				hashSet8.UnionWith(hashSet5);
			}
			if (hashSet8.Count > 0)
			{
				GenFakeDns();
				int num = 1;
				List<string> list6 = new List<string>(num);
				CollectionsMarshal.SetCount(list6, num);
				Span<string> span = CollectionsMarshal.AsSpan(list6);
				int index = 0;
				span[index] = "fakedns";
				AddDnsServers(list6, hashSet8);
			}
		}
		AddDnsServers(list2, hashSet3);
		AddDnsServers(list, hashSet, isDirectDns: true);
		AddDnsServers(list2, hashSet4);
		AddDnsServers(list, hashSet2, isDirectDns: true);
		AddDnsServers(list, hashSet5, isDirectDns: true, hashSet6);
		bool flag = false;
		RulesItem rulesItem = list3?.LastOrDefault();
		if (rulesItem != null && rulesItem.OutboundTag == "direct")
		{
			bool num2 = rulesItem.Domain == null || rulesItem.Domain.Count == 0;
			bool flag2 = rulesItem.Process == null || rulesItem.Process.Count == 0;
			bool flag3 = rulesItem.Ip == null || rulesItem.Ip.Count == 0 || rulesItem.Ip.Contains("0.0.0.0/0");
			bool flag4 = string.IsNullOrEmpty(rulesItem.Port) || rulesItem.Port == "0-65535";
			bool flag5 = string.IsNullOrEmpty(rulesItem.Network) || rulesItem.Network == "tcp,udp";
			flag = num2 && flag2 && flag3 && flag4 && flag5;
		}
		if (!flag)
		{
			dnsItem.servers.AddRange(list2);
			return;
		}
		foreach (string item11 in list)
		{
			DnsServer4Ray dnsServer4Ray = CreateDnsServer(item11, new HashSet<string>());
			dnsServer4Ray.tag = $"{"direct-dns"}-{checked(directDnsTagIndex++)}";
			dnsServer4Ray.skipFallback = false;
			dnsItem.servers.Add(JsonUtils.SerializeToNode(dnsServer4Ray, new JsonSerializerOptions
			{
				DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
			}));
		}
		void AddDnsServers(List<string> list7, HashSet<string> domains, bool isDirectDns = false, HashSet<string>? expectedIPs = null)
		{
			if (domains.Count <= 0)
			{
				return;
			}
			foreach (string item12 in list7)
			{
				DnsServer4Ray dnsServer4Ray2 = CreateDnsServer(item12, domains, expectedIPs);
				if (isDirectDns)
				{
					dnsServer4Ray2.tag = $"{"direct-dns"}-{checked(directDnsTagIndex++)}";
				}
				JsonNode item3 = JsonUtils.SerializeToNode(dnsServer4Ray2, new JsonSerializerOptions
				{
					DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
				});
				dnsItem.servers.Add(item3);
			}
		}
		static DnsServer4Ray CreateDnsServer(string dnsAddress, HashSet<string> domains, HashSet<string>? expectedIPs = null)
		{
			(string domain, string scheme, int port, string path) tuple = Utils.ParseUrl(dnsAddress);
			string item3 = tuple.domain;
			string item4 = tuple.scheme;
			int item5 = tuple.port;
			string address = dnsAddress;
			int? port = null;
			if (item4.IsNullOrEmpty() || item4.StartsWith("udp", StringComparison.OrdinalIgnoreCase))
			{
				address = item3;
				port = ((item5 > 0) ? new int?(item5) : ((int?)null));
			}
			else if (item4.StartsWith("tcp", StringComparison.OrdinalIgnoreCase))
			{
				address = item4 + "://" + item3;
				port = ((item5 > 0) ? new int?(item5) : ((int?)null));
			}
			return new DnsServer4Ray
			{
				address = address,
				port = port,
				skipFallback = true,
				domains = ((domains.Count > 0) ? domains.ToList() : null),
				expectedIPs = ((expectedIPs != null && expectedIPs.Count > 0) ? expectedIPs.ToList() : null)
			};
		}
		static List<string> ParseDnsAddresses(string? dnsInput, string defaultAddress)
		{
			List<string> list7 = (from addr in Utils.String2List(dnsInput) ?? new List<string>()
				select addr.Trim() into addr
				where !string.IsNullOrEmpty(addr)
				select (!addr.StartsWith("dhcp", StringComparison.OrdinalIgnoreCase)) ? addr : "localhost").Distinct().ToList();
			if (list7 == null)
			{
				int num3 = 1;
				list7 = new List<string>(num3);
				CollectionsMarshal.SetCount(list7, num3);
				Span<string> span2 = CollectionsMarshal.AsSpan(list7);
				int index2 = 0;
				span2[index2] = defaultAddress;
			}
			List<string> list8 = list7;
			if (list8.Count <= 0)
			{
				return new List<string> { defaultAddress };
			}
			return list8;
		}
	}

	private void FillDnsHosts(Dns4Ray dnsItem)
	{
		SimpleDNSItem simpleDnsItem = context.SimpleDnsItem;
		if (simpleDnsItem.AddCommonHosts == false && simpleDnsItem.UseSystemHosts == false && simpleDnsItem.Hosts.IsNullOrEmpty())
		{
			return;
		}
		if (dnsItem.hosts == null)
		{
			Dictionary<string, object> dictionary = (dnsItem.hosts = new Dictionary<string, object>());
		}
		if (simpleDnsItem.AddCommonHosts == true)
		{
			dnsItem.hosts = Global.PredefinedHosts.ToDictionary<KeyValuePair<string, List<string>>, string, object>((KeyValuePair<string, List<string>> kvp) => kvp.Key, (KeyValuePair<string, List<string>> kvp) => kvp.Value);
		}
		if (simpleDnsItem.UseSystemHosts == true)
		{
			Dictionary<string, string> systemHosts = Utils.GetSystemHosts();
			Dictionary<string, object> hosts = dnsItem.hosts;
			if (hosts != null && systemHosts != null && systemHosts.Count > 0)
			{
				foreach (KeyValuePair<string, string> item in systemHosts)
				{
					hosts.TryAdd(item.Key, new List<string> { item.Value });
				}
			}
		}
		foreach (KeyValuePair<string, List<string>> item2 in Utils.ParseHostsToDictionary(simpleDnsItem.Hosts))
		{
			dnsItem.hosts[item2.Key] = item2.Value;
		}
	}

	private void GenDnsCustom()
	{
		try
		{
			DNSItem rawDnsItem = context.RawDnsItem;
			string text = ((!context.IsTunEnabled) ? rawDnsItem?.NormalDNS : rawDnsItem?.TunDNS);
			string text2 = rawDnsItem?.DomainStrategy4Freedom;
			if (text.IsNullOrEmpty())
			{
				text = EmbedUtils.GetEmbedText("ServiceLib.Sample.dns_v2ray_normal");
			}
			if (text2.IsNotEmpty())
			{
				Outbounds4Ray outbounds4Ray = _coreConfig.outbounds.FirstOrDefault((Outbounds4Ray t) => t != null && t.protocol == "freedom" && t.tag == "direct");
				if (outbounds4Ray != null)
				{
					Outbounds4Ray outbounds4Ray2 = outbounds4Ray;
					StreamSettings4Ray streamSettings4Ray;
					if (outbounds4Ray2.streamSettings == null)
					{
						streamSettings4Ray = (outbounds4Ray2.streamSettings = new StreamSettings4Ray());
					}
					streamSettings4Ray = outbounds4Ray.streamSettings;
					if (streamSettings4Ray.sockopt == null)
					{
						Sockopt4Ray sockopt4Ray = (streamSettings4Ray.sockopt = new Sockopt4Ray());
					}
					outbounds4Ray.streamSettings.sockopt.domainStrategy = text2;
				}
			}
			JsonNode jsonNode = JsonUtils.ParseJson(text);
			if (jsonNode == null)
			{
				List<string> list = new List<string>();
				string[] array = text.Split(',');
				foreach (string item in array)
				{
					list.Add(item);
				}
				jsonNode = JsonUtils.ParseJson("{}");
				jsonNode["servers"] = JsonUtils.SerializeToNode(list);
			}
			if (rawDnsItem.UseSystemHosts)
			{
				Dictionary<string, string> systemHosts = Utils.GetSystemHosts();
				if (systemHosts.Count > 0)
				{
					JsonNode jsonNode2 = jsonNode["hosts"];
					if (jsonNode2 != null)
					{
						foreach (KeyValuePair<string, string> item2 in systemHosts)
						{
							if (jsonNode2[item2.Key] == null)
							{
								jsonNode2[item2.Key] = item2.Value;
							}
						}
					}
				}
			}
			JsonNode jsonNode3 = jsonNode["hosts"];
			if (jsonNode3 != null)
			{
				foreach (KeyValuePair<string, JsonNode> item3 in jsonNode3.AsObject().ToList())
				{
					if (item3.Value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value))
					{
						string key = item3.Key;
						JsonNode reference = value;
						jsonNode3[key] = new JsonArray(new ReadOnlySpan<JsonNode>(in reference));
					}
				}
			}
			FillDnsDomainsCustom(jsonNode);
			_coreConfig.dns = jsonNode;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void FillDnsDomainsCustom(JsonNode dns)
	{
		JsonNode jsonNode = dns["servers"];
		if (jsonNode != null)
		{
			HashSet<string> protectDomainList = context.ProtectDomainList;
			if (protectDomainList.Count > 0)
			{
				DNSItem rawDnsItem = context.RawDnsItem;
				DnsServer4Ray obj = new DnsServer4Ray
				{
					address = (string.IsNullOrEmpty(rawDnsItem?.DomainDNSAddress) ? Global.DomainPureIPDNSAddress.FirstOrDefault() : rawDnsItem?.DomainDNSAddress),
					skipFallback = true,
					domains = protectDomainList.ToList()
				};
				jsonNode.AsArray().Add(JsonUtils.SerializeToNode(obj));
			}
		}
	}

	private void FillSockoptDomainStrategy(Outbounds4Ray outbound, string? domainStrategy, bool skipHappyEyeballs = false)
	{
		if (domainStrategy.IsNullOrEmpty())
		{
			return;
		}
		StreamSettings4Ray streamSettings4Ray;
		if (outbound.streamSettings == null)
		{
			streamSettings4Ray = (outbound.streamSettings = new StreamSettings4Ray());
		}
		streamSettings4Ray = outbound.streamSettings;
		if (streamSettings4Ray.sockopt == null)
		{
			Sockopt4Ray sockopt4Ray = (streamSettings4Ray.sockopt = new Sockopt4Ray());
		}
		Sockopt4Ray sockopt = outbound.streamSettings.sockopt;
		sockopt.domainStrategy = domainStrategy;
		if (!skipHappyEyeballs && _config.SimpleDNSItem.EnableHappyEyeballs == true)
		{
			HappyEyeballs4RayItem happyEyeballs4RayItem = _config.HappyEyeballs4RayItem;
			Sockopt4Ray sockopt4Ray = sockopt;
			if (sockopt4Ray.happyEyeballs == null)
			{
				HappyEyeballs4Ray happyEyeballs4Ray = (sockopt4Ray.happyEyeballs = new HappyEyeballs4Ray());
			}
			HappyEyeballs4Ray? happyEyeballs = sockopt.happyEyeballs;
			happyEyeballs.tryDelayMs = happyEyeballs4RayItem.TryDelayMs;
			happyEyeballs.prioritizeIPv6 = happyEyeballs4RayItem.PrioritizeIPv6;
			happyEyeballs.interleave = happyEyeballs4RayItem.Interleave;
			happyEyeballs.maxConcurrentTry = happyEyeballs4RayItem.MaxConcurrentTry;
		}
	}

	private void GenInbounds()
	{
		try
		{
			string listen = "0.0.0.0";
			InItem inItem = _config.Inbound.First();
			int localPort = inItem.LocalPort;
			_coreConfig.inbounds = new List<Inbounds4Ray>();
			Inbounds4Ray inbounds4Ray = BuildInbound(inItem, EInboundProtocol.socks, bSocks: true);
			bool flag = _node.Address == "127.0.0.1" && _node.Port == localPort;
			int num;
			int index;
			if (!context.IsTunEnabled || !flag)
			{
				_coreConfig.inbounds.Add(inbounds4Ray);
				if (inItem.SecondLocalPortEnabled)
				{
					Inbounds4Ray item = BuildInbound(inItem, EInboundProtocol.socks2, bSocks: true);
					_coreConfig.inbounds.Add(item);
				}
				if (inItem.AllowLANConn)
				{
					if (inItem.NewPort4LAN)
					{
						Inbounds4Ray inbounds4Ray2 = BuildInbound(inItem, EInboundProtocol.socks3, bSocks: true);
						inbounds4Ray2.listen = listen;
						_coreConfig.inbounds.Add(inbounds4Ray2);
						if (inItem.User.IsNotEmpty() && inItem.Pass.IsNotEmpty())
						{
							inbounds4Ray2.settings.auth = "password";
							Inboundsettings4Ray settings = inbounds4Ray2.settings;
							num = 1;
							List<AccountsItem4Ray> list = new List<AccountsItem4Ray>(num);
							CollectionsMarshal.SetCount(list, num);
							Span<AccountsItem4Ray> span = CollectionsMarshal.AsSpan(list);
							index = 0;
							span[index] = new AccountsItem4Ray
							{
								user = inItem.User,
								pass = inItem.Pass
							};
							settings.accounts = list;
						}
					}
					else
					{
						inbounds4Ray.listen = listen;
					}
				}
			}
			if (!context.IsTunEnabled)
			{
				return;
			}
			if (_config.TunModeItem.Mtu <= 0)
			{
				_config.TunModeItem.Mtu = Global.TunMtus.First();
			}
			Inbounds4Ray inbounds4Ray3 = JsonUtils.Deserialize<Inbounds4Ray>(EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleTunInbound")) ?? new Inbounds4Ray();
			inbounds4Ray3.settings.name = (context.IsMacOS ? $"utun{new Random().Next(99)}" : "xray_tun");
			inbounds4Ray3.settings.MTU = _config.TunModeItem.Mtu;
			string text = _config.TunModeItem.IPv4Address.NullIfEmpty() ?? Global.TunIPv4Address.First();
			Inboundsettings4Ray settings2 = inbounds4Ray3.settings;
			index = 1;
			List<string> list2 = new List<string>(index);
			CollectionsMarshal.SetCount(list2, index);
			Span<string> span2 = CollectionsMarshal.AsSpan(list2);
			num = 0;
			span2[num] = text;
			settings2.gateway = list2;
			bool flag2 = _config.TunModeItem.EnableIPv6Address || context.HasGlobalIPv6Address;
			Inboundsettings4Ray settings3 = inbounds4Ray3.settings;
			List<string> list3;
			if (!flag2)
			{
				num = 1;
				list3 = new List<string>(num);
				CollectionsMarshal.SetCount(list3, num);
				Span<string> span3 = CollectionsMarshal.AsSpan(list3);
				index = 0;
				span3[index] = "0.0.0.0/0";
			}
			else
			{
				index = 2;
				list3 = new List<string>(index);
				CollectionsMarshal.SetCount(list3, index);
				Span<string> span4 = CollectionsMarshal.AsSpan(list3);
				num = 0;
				span4[num] = "0.0.0.0/0";
				num++;
				span4[num] = "::/0";
			}
			settings3.autoSystemRoutingTable = list3;
			if (_config.TunModeItem.EnableIPv6Address)
			{
				string item2 = _config.TunModeItem.IPv6Address.NullIfEmpty() ?? Global.TunIPv6Address.First();
				inbounds4Ray3.settings.gateway.Add(item2);
			}
			string text2 = _config.CoreBasicItem.BindInterface?.TrimEx();
			if (!text2.IsNullOrEmpty())
			{
				inbounds4Ray3.settings.autoOutboundsInterface = text2;
			}
			inbounds4Ray3.sniffing = inbounds4Ray.sniffing;
			inbounds4Ray3.sniffing.routeOnly = true;
			if (context.IsWindows && _config.TunModeItem.StrictRoute)
			{
				Inboundsettings4Ray settings4 = inbounds4Ray3.settings;
				num = 2;
				List<string> list4 = new List<string>(num);
				CollectionsMarshal.SetCount(list4, num);
				Span<string> span5 = CollectionsMarshal.AsSpan(list4);
				index = 0;
				span5[index] = "dns";
				index++;
				span5[index] = "misconfigtun";
				settings4.autoSystemWfpBlockLeak = list4;
			}
			if (context.IsLinux)
			{
				inbounds4Ray3.settings.autoSystemDnsToGateway = true;
			}
			List<string> routeExcludeAddress = _config.TunModeItem.RouteExcludeAddress;
			if (routeExcludeAddress != null && routeExcludeAddress.Count > 0)
			{
				IPNetwork2 item3 = IPNetwork2.Parse("0.0.0.0/0");
				IPNetwork2 item4 = IPNetwork2.Parse("::/0");
				List<IPNetwork2> list5 = (from x in _config.TunModeItem.RouteExcludeAddress.Select(IPNetwork2.Parse)
					where x != null
					select x).ToList();
				List<IPNetwork2> list6 = new List<IPNetwork2> { item3 };
				List<IPNetwork2> list7 = (flag2 ? new List<IPNetwork2> { item4 } : new List<IPNetwork2>());
				foreach (IPNetwork2 item5 in list5)
				{
					List<IPNetwork2> list8 = new List<IPNetwork2>();
					if (item5.AddressFamily == AddressFamily.InterNetwork)
					{
						foreach (IPNetwork2 item6 in list6)
						{
							list8.AddRange(item6.Subtract(item5));
						}
						list6 = list8;
					}
					else
					{
						if (item5.AddressFamily != AddressFamily.InterNetworkV6)
						{
							continue;
						}
						foreach (IPNetwork2 item7 in list7)
						{
							list8.AddRange(item7.Subtract(item5));
						}
						list7 = list8;
					}
				}
				list6 = IPNetwork2.Supernet(list6.ToArray()).ToList();
				list7 = IPNetwork2.Supernet(list7.ToArray()).ToList();
				inbounds4Ray3.settings.autoSystemRoutingTable = list6.Select((IPNetwork2 x) => x.ToString()).Concat(list7.Select((IPNetwork2 x) => x.ToString())).ToList();
			}
			_coreConfig.inbounds.Add(inbounds4Ray3);
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private Inbounds4Ray BuildInbound(InItem inItem, EInboundProtocol protocol, bool bSocks)
	{
		string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleInbound");
		if (embedText.IsNullOrEmpty())
		{
			return new Inbounds4Ray();
		}
		Inbounds4Ray inbounds4Ray = JsonUtils.Deserialize<Inbounds4Ray>(embedText);
		if (inbounds4Ray == null)
		{
			return new Inbounds4Ray();
		}
		inbounds4Ray.tag = protocol.ToString();
		inbounds4Ray.port = (int)checked(inItem.LocalPort + protocol);
		inbounds4Ray.protocol = "mixed";
		inbounds4Ray.settings.udp = inItem.UdpEnabled;
		inbounds4Ray.sniffing.enabled = inItem.SniffingEnabled;
		inbounds4Ray.sniffing.destOverride = inItem.DestOverride;
		inbounds4Ray.sniffing.routeOnly = inItem.RouteOnly;
		if (_config.SimpleDNSItem.FakeIP == true)
		{
			Sniffing4Ray sniffing = inbounds4Ray.sniffing;
			if (sniffing.destOverride == null)
			{
				List<string> list = (sniffing.destOverride = new List<string>());
			}
			if (!inbounds4Ray.sniffing.destOverride.Contains("fakedns"))
			{
				inbounds4Ray.sniffing.destOverride.Add("fakedns");
			}
		}
		return inbounds4Ray;
	}

	private void GenLog()
	{
		try
		{
			if (_config.CoreBasicItem.LogEnabled)
			{
				DateTime now = DateTime.Now;
				_coreConfig.log.loglevel = _config.CoreBasicItem.Loglevel;
				_coreConfig.log.access = Utils.GetLogPath($"Vaccess_{now:yyyy-MM-dd}.txt");
				_coreConfig.log.error = Utils.GetLogPath($"Verror_{now:yyyy-MM-dd}.txt");
			}
			else
			{
				_coreConfig.log.loglevel = _config.CoreBasicItem.Loglevel;
				_coreConfig.log.access = null;
				_coreConfig.log.error = null;
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void GenOutbounds()
	{
		List<Outbounds4Ray> list = BuildAllProxyOutbounds();
		_coreConfig.outbounds.InsertRange(0, list);
		if (list.Count((Outbounds4Ray n) => n.tag.StartsWith("proxy")) > 1)
		{
			EMultipleLoad valueOrDefault = _node.GetProtocolExtra().MultipleLoad.GetValueOrDefault();
			GenObservatory(valueOrDefault);
			GenBalancer(valueOrDefault);
		}
		if (context.IsTunEnabled)
		{
			_coreConfig.outbounds.Add(BuildDnsOutbound());
		}
	}

	private List<Outbounds4Ray> BuildAllProxyOutbounds(string baseTagName = "proxy")
	{
		List<Outbounds4Ray> list = new List<Outbounds4Ray>();
		if (_node.ConfigType.IsGroupType())
		{
			list.AddRange(BuildGroupProxyOutbounds(baseTagName));
		}
		else
		{
			list.Add(BuildProxyOutbound(baseTagName));
		}
		return list;
	}

	private List<Outbounds4Ray> BuildGroupProxyOutbounds(string baseTagName = "proxy")
	{
		List<Outbounds4Ray> list = new List<Outbounds4Ray>();
		switch (_node.ConfigType)
		{
		case EConfigType.PolicyGroup:
			list.AddRange(BuildOutboundsList(baseTagName));
			break;
		case EConfigType.ProxyChain:
			list.AddRange(BuildChainOutboundsList(baseTagName));
			break;
		}
		return list;
	}

	private Outbounds4Ray BuildProxyOutbound(string baseTagName = "proxy")
	{
		Outbounds4Ray outbounds4Ray = JsonUtils.Deserialize<Outbounds4Ray>(EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleOutbound"));
		if (_node.ConfigType == EConfigType.Outbound)
		{
			outbounds4Ray.tag = baseTagName;
			context.CustomOutboundMap[outbounds4Ray] = _node.IndexId;
			return outbounds4Ray;
		}
		FillOutbound(outbounds4Ray);
		outbounds4Ray.tag = baseTagName;
		return outbounds4Ray;
	}

	private void FillOutbound(Outbounds4Ray outbound)
	{
		try
		{
			ProtocolExtraItem protocolExtra = _node.GetProtocolExtra();
			bool valueOrDefault = _node.MuxEnabled == true;
			Outboundsettings4Ray settings = outbound.settings;
			switch (_node.ConfigType)
			{
			case EConfigType.VMess:
			{
				settings.address = _node.Address;
				settings.port = _node.Port;
				settings.id = _node.Password;
				settings.alterId = (int.TryParse(protocolExtra?.AlterId, out var result) ? result : 0);
				settings.email = "t@t.tt";
				if (Global.VmessSecurities.Contains(protocolExtra.VmessSecurity))
				{
					settings.security = protocolExtra.VmessSecurity;
				}
				else
				{
					settings.security = "auto";
				}
				FillOutboundMux(outbound, valueOrDefault, valueOrDefault);
				break;
			}
			case EConfigType.Shadowsocks:
				settings.address = _node.Address;
				settings.port = _node.Port;
				settings.password = _node.Password;
				settings.method = (AppManager.Instance.GetShadowsocksSecurities(_node).Contains(protocolExtra.SsMethod) ? protocolExtra.SsMethod : "none");
				settings.uot = ((protocolExtra.Uot == true) ? new bool?(true) : ((bool?)null));
				settings.ota = false;
				settings.level = 1;
				FillOutboundMux(outbound);
				break;
			case EConfigType.SOCKS:
				settings.address = _node.Address;
				settings.port = _node.Port;
				if (_node.Username.IsNotEmpty() && _node.Password.IsNotEmpty())
				{
					settings.user = _node.Username;
					settings.pass = _node.Password;
					settings.level = 1;
					settings.email = "t@t.tt";
				}
				FillOutboundMux(outbound);
				break;
			case EConfigType.HTTP:
				settings.address = _node.Address;
				settings.port = _node.Port;
				if (protocolExtra.HttpHeaders.IsNotEmpty())
				{
					settings.headers = JsonUtils.ParseJson(protocolExtra.HttpHeaders);
				}
				if (_node.Username.IsNotEmpty() && _node.Password.IsNotEmpty())
				{
					settings.user = _node.Username;
					settings.pass = _node.Password;
					settings.level = 1;
					settings.email = "t@t.tt";
				}
				FillOutboundMux(outbound);
				break;
			case EConfigType.VLESS:
				settings.address = _node.Address;
				settings.port = _node.Port;
				settings.id = _node.Password;
				settings.email = "t@t.tt";
				settings.encryption = protocolExtra.VlessEncryption;
				if (protocolExtra.Flow.IsNullOrEmpty())
				{
					FillOutboundMux(outbound, valueOrDefault, valueOrDefault);
					break;
				}
				settings.flow = protocolExtra.Flow;
				FillOutboundMux(outbound, enabledTCP: false, valueOrDefault);
				break;
			case EConfigType.Trojan:
				settings.address = _node.Address;
				settings.port = _node.Port;
				settings.password = _node.Password;
				settings.ota = false;
				settings.level = 1;
				FillOutboundMux(outbound);
				break;
			case EConfigType.Hysteria2:
				settings.address = _node.Address;
				settings.port = _node.Port;
				settings.version = 2;
				break;
			case EConfigType.MASQUE:
				settings.address = _node.Address;
				settings.port = _node.Port;
				break;
			case EConfigType.WireGuard:
			{
				string text = _node.Address;
				if (Utils.IsIpv6(text))
				{
					text = "[" + text + "]";
				}
				WireguardPeer4Ray wireguardPeer4Ray = new WireguardPeer4Ray
				{
					publicKey = (protocolExtra.WgPublicKey ?? ""),
					endpoint = text + ":" + _node.Port,
					preSharedKey = protocolExtra.WgPresharedKey
				};
				Outboundsettings4Ray outboundsettings4Ray = new Outboundsettings4Ray();
				object obj = Utils.String2List(protocolExtra.WgInterfaceAddress)?.Select((string s) => s.Trim()).ToList();
				int index;
				int num;
				if (obj == null)
				{
					num = 1;
					obj = new List<string>(num);
					CollectionsMarshal.SetCount((List<string>)obj, num);
					Span<string> span = CollectionsMarshal.AsSpan((List<string>?)obj);
					index = 0;
					span[index] = "172.16.0.2/32";
				}
				outboundsettings4Ray.address = obj;
				outboundsettings4Ray.secretKey = _node.Password;
				outboundsettings4Ray.reserved = Utils.String2List(protocolExtra.WgReserved)?.Select((string s) => s.Trim()).Select(int.Parse).ToList();
				outboundsettings4Ray.mtu = ((protocolExtra.WgMtu > 0) ? protocolExtra.WgMtu : new int?(Global.TunMtus.First()));
				outboundsettings4Ray.remoteDNS = Utils.String2List(protocolExtra.WgDns)?.Select((string s) => s.Trim()).ToList();
				index = 1;
				List<WireguardPeer4Ray> list = new List<WireguardPeer4Ray>(index);
				CollectionsMarshal.SetCount(list, index);
				Span<WireguardPeer4Ray> span2 = CollectionsMarshal.AsSpan(list);
				num = 0;
				span2[num] = wireguardPeer4Ray;
				outboundsettings4Ray.peers = list;
				Outboundsettings4Ray settings2 = outboundsettings4Ray;
				outbound.settings = settings2;
				break;
			}
			}
			outbound.protocol = Global.ProtocolTypes[_node.ConfigType];
			if (_node.ConfigType == EConfigType.Hysteria2)
			{
				outbound.protocol = "hysteria";
			}
			FillBoundStreamSettings(outbound);
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void FillOutboundMux(Outbounds4Ray outbound, bool enabledTCP = false, bool enabledUDP = false)
	{
		try
		{
			outbound.mux.enabled = false;
			outbound.mux.concurrency = -1;
			if (enabledTCP)
			{
				outbound.mux.enabled = true;
				outbound.mux.concurrency = _config.Mux4RayItem.Concurrency;
			}
			else if (enabledUDP)
			{
				outbound.mux.enabled = true;
				outbound.mux.xudpConcurrency = _config.Mux4RayItem.XudpConcurrency;
				outbound.mux.xudpProxyUDP443 = _config.Mux4RayItem.XudpProxyUDP443;
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void FillBoundStreamSettings(Outbounds4Ray outbound)
	{
		try
		{
			StreamSettings4Ray streamSettings = outbound.streamSettings;
			string text = _node.GetNetwork();
			if (_node.ConfigType == EConfigType.Hysteria2)
			{
				text = "hysteria";
			}
			else if (_node.ConfigType == EConfigType.MASQUE)
			{
				text = "masque";
			}
			streamSettings.network = text;
			TransportExtraItem transportExtra = _node.GetTransportExtra();
			ProtocolExtraItem protocolExtra = _node.GetProtocolExtra();
			string text2 = string.Empty;
			string text3 = string.Empty;
			string value = string.Empty;
			int mtu = 0;
			string text4 = string.Empty;
			string text5 = string.Empty;
			switch (text)
			{
			case "raw":
				text2 = transportExtra.Host?.TrimEx() ?? string.Empty;
				text3 = transportExtra.Path?.TrimEx() ?? string.Empty;
				text4 = transportExtra.RawHeaderType?.TrimEx() ?? string.Empty;
				break;
			case "kcp":
				value = transportExtra.KcpSeed?.TrimEx() ?? string.Empty;
				text4 = transportExtra.KcpHeaderType?.TrimEx() ?? string.Empty;
				mtu = ((transportExtra.KcpMtu > 0) ? transportExtra.KcpMtu.Value : _config.KcpItem.Mtu);
				break;
			case "ws":
				text2 = transportExtra.Host?.TrimEx() ?? string.Empty;
				text3 = transportExtra.Path?.TrimEx() ?? string.Empty;
				break;
			case "httpupgrade":
				text2 = transportExtra.Host?.TrimEx() ?? string.Empty;
				text3 = transportExtra.Path?.TrimEx() ?? string.Empty;
				break;
			case "xhttp":
				text2 = transportExtra.Host?.TrimEx() ?? string.Empty;
				text3 = transportExtra.Path?.TrimEx() ?? string.Empty;
				text4 = transportExtra.XhttpMode?.TrimEx() ?? string.Empty;
				text5 = transportExtra.XhttpExtra?.TrimEx() ?? string.Empty;
				break;
			case "grpc":
				text2 = transportExtra.GrpcAuthority?.TrimEx() ?? string.Empty;
				text3 = transportExtra.GrpcServiceName?.TrimEx() ?? string.Empty;
				text4 = transportExtra.GrpcMode?.TrimEx() ?? string.Empty;
				break;
			}
			string text6 = _node.Sni.TrimEx();
			string text7 = _config.CoreBasicItem.DefUserAgent ?? string.Empty;
			if (_node.StreamSecurity == "tls")
			{
				streamSettings.security = _node.StreamSecurity;
				TlsSettings4Ray tlsSettings4Ray = new TlsSettings4Ray
				{
					alpn = _node.GetAlpn(),
					fingerprint = (_node.Fingerprint.IsNullOrEmpty() ? _config.CoreBasicItem.DefFingerprint : _node.Fingerprint),
					echConfigList = _node.EchConfigList.NullIfEmpty(),
					cipherSuites = _node.TlsCipherSuites.NullIfEmpty(),
					verifyPeerCertByName = _node.VerifyPeerCertByName.NullIfEmpty()
				};
				if (text6.IsNotEmpty())
				{
					tlsSettings4Ray.serverName = text6;
				}
				else if (text2.IsNotEmpty())
				{
					tlsSettings4Ray.serverName = Utils.String2List(text2)?.First();
				}
				if (!tlsSettings4Ray.echConfigList.IsNullOrEmpty())
				{
					tlsSettings4Ray.echForceQuery = "full";
				}
				List<string> list = CertPemManager.ParsePemChain(_node.Cert);
				if (list.Count > 0)
				{
					List<CertificateSettings4Ray> list2 = new List<CertificateSettings4Ray>();
					foreach (string item in list)
					{
						List<string> certificate = item.Split("\n").ToList();
						list2.Add(new CertificateSettings4Ray
						{
							certificate = certificate,
							usage = "verify"
						});
					}
					tlsSettings4Ray.certificates = list2;
					tlsSettings4Ray.disableSystemRoot = true;
				}
				else if (!_node.CertSha.IsNullOrEmpty())
				{
					tlsSettings4Ray.pinnedPeerCertSha256 = _node.CertSha;
				}
				streamSettings.tlsSettings = tlsSettings4Ray;
			}
			if (_node.StreamSecurity == "reality")
			{
				streamSettings.security = _node.StreamSecurity;
				TlsSettings4Ray realitySettings = new TlsSettings4Ray
				{
					fingerprint = (_node.Fingerprint.IsNullOrEmpty() ? _config.CoreBasicItem.DefFingerprint : _node.Fingerprint),
					serverName = text6,
					publicKey = _node.PublicKey,
					shortId = _node.ShortId,
					spiderX = _node.SpiderX,
					mldsa65Verify = _node.Mldsa65Verify,
					show = false
				};
				streamSettings.realitySettings = realitySettings;
			}
			string text8;
			int value8;
			int? num2;
			int value9;
			string interval;
			Finalmask4Ray finalmask4Ray;
			QuicParams4Ray quicParams4Ray;
			int? num3;
			Finalmask4Ray finalmask4Ray2;
			HyRealm realm;
			int? num;
			switch (text)
			{
			case "kcp":
			{
				KcpSettings4Ray kcpSettings = new KcpSettings4Ray
				{
					mtu = mtu,
					tti = _config.KcpItem.Tti,
					uplinkCapacity = _config.KcpItem.UplinkCapacity,
					downlinkCapacity = _config.KcpItem.DownlinkCapacity,
					cwndMultiplier = _config.KcpItem.CwndMultiplier,
					maxSendingWindow = _config.KcpItem.MaxSendingWindow
				};
				Finalmask4Ray finalmask4Ray3 = new Finalmask4Ray();
				if (Global.KcpHeaderMaskMap.TryGetValue(text4, out string value10))
				{
					int num5 = 1;
					List<Mask4Ray> list5 = new List<Mask4Ray>(num5);
					CollectionsMarshal.SetCount(list5, num5);
					Span<Mask4Ray> span = CollectionsMarshal.AsSpan(list5);
					int index = 0;
					span[index] = new Mask4Ray
					{
						type = "mkcp-legacy",
						settings = new MaskSettings4Ray
						{
							header = value10
						}
					};
					finalmask4Ray3.udp = list5;
				}
				finalmask4Ray2 = finalmask4Ray3;
				if (finalmask4Ray2.udp == null)
				{
					List<Mask4Ray> list3 = (finalmask4Ray2.udp = new List<Mask4Ray>());
				}
				if (value.IsNullOrEmpty())
				{
					finalmask4Ray3.udp.Add(new Mask4Ray
					{
						type = "mkcp-legacy"
					});
				}
				else
				{
					finalmask4Ray3.udp.Add(new Mask4Ray
					{
						type = "mkcp-legacy",
						settings = new MaskSettings4Ray
						{
							value = value
						}
					});
				}
				finalmask4Ray3.udp?.Reverse();
				streamSettings.kcpSettings = kcpSettings;
				streamSettings.finalmask = finalmask4Ray3;
				break;
			}
			case "ws":
			{
				WsSettings4Ray wsSettings4Ray = new WsSettings4Ray();
				if (text2.IsNotEmpty())
				{
					wsSettings4Ray.host = text2;
				}
				if (text3.IsNotEmpty())
				{
					wsSettings4Ray.path = text3;
				}
				if (text7.IsNotEmpty())
				{
					WsSettings4Ray wsSettings4Ray2 = wsSettings4Ray;
					if (wsSettings4Ray2.headers == null)
					{
						Headers4Ray headers4Ray = (wsSettings4Ray2.headers = new Headers4Ray());
					}
					wsSettings4Ray.headers.UserAgent = text7;
				}
				streamSettings.wsSettings = wsSettings4Ray;
				break;
			}
			case "httpupgrade":
			{
				HttpupgradeSettings4Ray httpupgradeSettings4Ray = new HttpupgradeSettings4Ray();
				if (text2.IsNotEmpty())
				{
					httpupgradeSettings4Ray.host = text2;
				}
				if (text3.IsNotEmpty())
				{
					httpupgradeSettings4Ray.path = text3;
				}
				if (text7.IsNotEmpty())
				{
					HttpupgradeSettings4Ray httpupgradeSettings4Ray2 = httpupgradeSettings4Ray;
					if (httpupgradeSettings4Ray2.headers == null)
					{
						Headers4Ray headers4Ray = (httpupgradeSettings4Ray2.headers = new Headers4Ray());
					}
					httpupgradeSettings4Ray.headers.UserAgent = text7;
				}
				streamSettings.httpupgradeSettings = httpupgradeSettings4Ray;
				break;
			}
			case "xhttp":
			{
				streamSettings.network = "xhttp";
				XhttpSettings4Ray xhttpSettings4Ray = new XhttpSettings4Ray();
				if (text3.IsNotEmpty())
				{
					xhttpSettings4Ray.path = text3;
				}
				if (text2.IsNotEmpty())
				{
					xhttpSettings4Ray.host = text2;
				}
				if (text4.IsNotEmpty() && Global.XhttpMode.Contains(text4))
				{
					xhttpSettings4Ray.mode = text4;
				}
				if (text5.IsNotEmpty())
				{
					xhttpSettings4Ray.extra = JsonUtils.ParseJson(text5);
				}
				streamSettings.xhttpSettings = xhttpSettings4Ray;
				FillOutboundMux(outbound);
				break;
			}
			case "grpc":
			{
				GrpcSettings4Ray grpcSettings = new GrpcSettings4Ray
				{
					authority = text2.NullIfEmpty(),
					serviceName = text3,
					multiMode = (text4 == "multi"),
					idle_timeout = _config.GrpcItem.IdleTimeout,
					health_check_timeout = _config.GrpcItem.HealthCheckTimeout,
					permit_without_stream = _config.GrpcItem.PermitWithoutStream,
					initial_windows_size = _config.GrpcItem.InitialWindowsSize,
					user_agent = text7.NullIfEmpty()
				};
				streamSettings.grpcSettings = grpcSettings;
				break;
			}
			case "hysteria":
				text8 = protocolExtra?.Ports;
				num = protocolExtra?.UpMbps;
				if (num.HasValue)
				{
					int valueOrDefault2 = num.GetValueOrDefault();
					if (valueOrDefault2 >= 0)
					{
						value8 = valueOrDefault2;
						goto IL_0a70;
					}
				}
				value8 = _config.HysteriaItem.UpMbps;
				goto IL_0a70;
			case "masque":
			{
				Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				string value6 = "Basic " + Utils.Base64Encode(_node.Username + ":" + _node.Password);
				dictionary.Add("Authorization", value6);
				if (!string.IsNullOrEmpty(protocolExtra?.MasqueHeaders))
				{
					Dictionary<string, string> dictionary2 = Utils.ParseHeaders(protocolExtra.MasqueHeaders).GroupBy<(string, string), string>(((string, string) x) => x.Item1, StringComparer.OrdinalIgnoreCase).ToDictionary<IGrouping<string, (string, string)>, string, string>((IGrouping<string, (string, string)> g) => g.Key, (IGrouping<string, (string, string)> g) => string.Join(", ", g.Select(((string, string) x) => x.Item2)), StringComparer.OrdinalIgnoreCase);
					if (dictionary2.TryGetValue("Authorization", out var value7))
					{
						dictionary["Authorization"] = value7;
					}
					dictionary = dictionary2;
				}
				streamSettings.masqueSettings = new MasqueSettings4Ray
				{
					path = protocolExtra?.MasquePath.NullIfEmpty(),
					headers = ((dictionary.Count > 0) ? dictionary : null)
				};
				break;
			}
			default:
				{
					if (text4 == "http")
					{
						RawSettings4Ray rawSettings4Ray = new RawSettings4Ray
						{
							header = new Header4Ray
							{
								type = text4
							}
						};
						string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleHttpRequest");
						string valueOrDefault = Global.RawHttpUserAgentTexts.GetValueOrDefault(text7, text7);
						string[] value2 = text2.Split(',');
						string value3 = string.Join(",".AppendQuotes(), value2);
						embedText = embedText.Replace("$requestHost$", value3.AppendQuotes() ?? "");
						embedText = embedText.Replace("$requestUserAgent$", valueOrDefault.AppendQuotes() ?? "");
						string value4 = "/";
						if (text3.IsNotEmpty())
						{
							string[] value5 = text3.Split(',');
							value4 = string.Join(",".AppendQuotes(), value5);
						}
						embedText = embedText.Replace("$requestPath$", value4.AppendQuotes() ?? "");
						rawSettings4Ray.header.request = JsonUtils.Deserialize<object>(embedText);
						streamSettings.rawSettings = rawSettings4Ray;
					}
					break;
				}
				IL_0ab9:
				num2 = value9;
				interval = ((!protocolExtra.HopInterval.IsNullOrEmpty()) ? protocolExtra.HopInterval : ((_config.HysteriaItem.HopInterval >= 5) ? _config.HysteriaItem.HopInterval : 30).ToString());
				finalmask4Ray = new Finalmask4Ray();
				quicParams4Ray = new QuicParams4Ray();
				if (!text8.IsNullOrEmpty() && (text8.Contains(':') || text8.Contains('-') || text8.Contains(',')))
				{
					UdpHop4Ray udpHop = new UdpHop4Ray
					{
						ports = text8.Replace(':', '-'),
						interval = interval
					};
					quicParams4Ray.udpHop = udpHop;
				}
				if (num3 > 0 || num2 > 0)
				{
					quicParams4Ray.congestion = "brutal";
					quicParams4Ray.brutalUp = ((num3 > 0) ? $"{num3}mbps" : null);
					quicParams4Ray.brutalDown = ((num2 > 0) ? $"{num2}mbps" : null);
				}
				else
				{
					quicParams4Ray.congestion = "bbr";
				}
				finalmask4Ray.quicParams = quicParams4Ray;
				finalmask4Ray2 = finalmask4Ray;
				if (finalmask4Ray2.udp == null)
				{
					List<Mask4Ray> list3 = (finalmask4Ray2.udp = new List<Mask4Ray>());
				}
				if (HyRealm.TryParse(protocolExtra.Hy2RealmUrl, out realm) && (object)realm != null)
				{
					finalmask4Ray.udp.Add(new Mask4Ray
					{
						type = "realm",
						settings = new MaskSettings4Ray
						{
							url = realm.ToUriForFinalmask(),
							stunServers = realm.StunList
						}
					});
				}
				if (!protocolExtra.SalamanderPass.IsNullOrEmpty())
				{
					bool num4 = !protocolExtra.GeckoMinPacketSize.IsNullOrEmpty() || !protocolExtra.GeckoMaxPacketSize.IsNullOrEmpty();
					MaskSettings4Ray maskSettings4Ray = new MaskSettings4Ray
					{
						password = protocolExtra.SalamanderPass.TrimEx()
					};
					if (num4)
					{
						maskSettings4Ray.packetSize = protocolExtra.GeckoMinPacketSize + "-" + protocolExtra.GeckoMaxPacketSize;
					}
					finalmask4Ray.udp.Add(new Mask4Ray
					{
						type = "salamander",
						settings = maskSettings4Ray
					});
				}
				streamSettings.hysteriaSettings = new HysteriaSettings4Ray
				{
					version = 2,
					auth = _node.Password
				};
				finalmask4Ray.udp?.Reverse();
				streamSettings.finalmask = finalmask4Ray;
				break;
				IL_0a70:
				num3 = value8;
				num = protocolExtra?.DownMbps;
				if (num.HasValue)
				{
					int valueOrDefault3 = num.GetValueOrDefault();
					if (valueOrDefault3 >= 0)
					{
						value9 = valueOrDefault3;
						goto IL_0ab9;
					}
				}
				value9 = _config.HysteriaItem.DownMbps;
				goto IL_0ab9;
			}
			if (!_node.Finalmask.IsNullOrEmpty())
			{
				streamSettings.finalmask = JsonUtils.ParseJson(_node.Finalmask);
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private List<Outbounds4Ray> BuildOutboundsList(string baseTagName = "proxy")
	{
		List<ProfileItem> list = new List<ProfileItem>();
		foreach (string item in Utils.String2List(_node.GetProtocolExtra().ChildItems) ?? new List<string>())
		{
			if (context.AllProxiesMap.TryGetValue(item, out ProfileItem value))
			{
				list.Add(value);
			}
		}
		List<Outbounds4Ray> list2 = new List<Outbounds4Ray>();
		checked
		{
			for (int i = 0; i < list.Count; i++)
			{
				ProfileItem profileItem = list[i];
				string text = $"{baseTagName}-{i + 1}-{profileItem.Remarks}";
				if (list.Count == 1)
				{
					text = baseTagName;
				}
				if (profileItem.ConfigType.IsGroupType())
				{
					List<Outbounds4Ray> collection = new CoreConfigV2rayService(context with
					{
						Node = profileItem
					}).BuildGroupProxyOutbounds(text);
					list2.AddRange(collection);
				}
				else
				{
					Outbounds4Ray outbounds4Ray = new CoreConfigV2rayService(context with
					{
						Node = profileItem
					}).BuildProxyOutbound();
					outbounds4Ray.tag = text;
					list2.Add(outbounds4Ray);
				}
			}
			return list2;
		}
	}

	private List<Outbounds4Ray> BuildChainOutboundsList(string baseTagName = "proxy")
	{
		List<ProfileItem> list = new List<ProfileItem>();
		foreach (string item in Utils.String2List(_node.GetProtocolExtra().ChildItems) ?? new List<string>())
		{
			if (context.AllProxiesMap.TryGetValue(item, out ProfileItem value))
			{
				list.Add(value);
			}
		}
		List<ProfileItem> list2 = list.AsEnumerable().Reverse().ToList();
		List<Outbounds4Ray> list3 = new List<Outbounds4Ray>();
		checked
		{
			for (int i = 0; i < list2.Count; i++)
			{
				ProfileItem profileItem = list2[i];
				string currentTag = ((i == 0) ? baseTagName : $"chain-{baseTagName}-{i}-{profileItem.Remarks}");
				string text = ((i != list2.Count - 1) ? $"chain-{baseTagName}-{i + 1}-{list2[i + 1].Remarks}" : null);
				if (profileItem.ConfigType.IsGroupType())
				{
					List<Outbounds4Ray> list4 = new CoreConfigV2rayService(context with
					{
						Node = profileItem
					}).BuildGroupProxyOutbounds(currentTag);
					if (!text.IsNullOrEmpty())
					{
						foreach (Outbounds4Ray item2 in list4.Where((Outbounds4Ray n) => n?.streamSettings?.sockopt?.dialerProxy?.IsNullOrEmpty() ?? true))
						{
							FillDialerProxy(item2, text);
						}
					}
					if (i != 0)
					{
						List<Outbounds4Ray> list5 = list4.Where((Outbounds4Ray n) => n.tag.StartsWith(currentTag)).ToList();
						if (list5.Count == 1)
						{
							string tag = list5.First().tag;
							foreach (Outbounds4Ray item3 in list3.Where((Outbounds4Ray n) => n.streamSettings?.sockopt?.dialerProxy == currentTag))
							{
								FillDialerProxy(item3, tag);
							}
						}
						else if (list5.Count > 1)
						{
							List<Outbounds4Ray> outbounds = CloneOutbounds(list3);
							list3.Clear();
							int num = 0;
							foreach (Outbounds4Ray item4 in list5)
							{
								List<Outbounds4Ray> list6 = CloneOutbounds(outbounds);
								foreach (Outbounds4Ray item5 in list6)
								{
									string tag2 = $"{item5.tag}-clone-{num + 1}";
									item5.tag = tag2;
								}
								for (int num2 = 0; num2 < list6.Count; num2++)
								{
									Outbounds4Ray outbounds4Ray = list6[num2];
									string text2 = outbounds4Ray.streamSettings?.sockopt?.dialerProxy;
									string text3 = ((num2 + 1 < list6.Count) ? list6[num2 + 1].tag : item4.tag);
									FillDialerProxy(outbounds4Ray, (text2 == currentTag) ? item4.tag : text3);
									list3.Add(outbounds4Ray);
								}
								num++;
							}
						}
					}
					list3.AddRange(list4);
				}
				else
				{
					Outbounds4Ray outbounds4Ray2 = new CoreConfigV2rayService(context with
					{
						Node = profileItem
					}).BuildProxyOutbound();
					outbounds4Ray2.tag = currentTag;
					if (!text.IsNullOrEmpty())
					{
						FillDialerProxy(outbounds4Ray2, text);
					}
					list3.Add(outbounds4Ray2);
				}
			}
			return list3;
		}
	}

	private static void FillDialerProxy(Outbounds4Ray outbound, string dialerProxyTag)
	{
		StreamSettings4Ray streamSettings4Ray;
		if (outbound.streamSettings == null)
		{
			streamSettings4Ray = (outbound.streamSettings = new StreamSettings4Ray());
		}
		streamSettings4Ray = outbound.streamSettings;
		if (streamSettings4Ray.sockopt == null)
		{
			Sockopt4Ray sockopt4Ray = (streamSettings4Ray.sockopt = new Sockopt4Ray());
		}
		outbound.streamSettings.sockopt.dialerProxy = dialerProxyTag;
		if (outbound?.streamSettings?.xhttpSettings?.extra != null && JsonUtils.ParseJson(JsonUtils.Serialize(outbound.streamSettings.xhttpSettings.extra)) is JsonObject jsonObject && jsonObject["downloadSettings"] is JsonObject jsonObject2)
		{
			JsonObject jsonObject3 = (jsonObject2["sockopt"] as JsonObject) ?? new JsonObject();
			jsonObject3["dialerProxy"] = dialerProxyTag;
			jsonObject2["sockopt"] = jsonObject3;
			outbound.streamSettings.xhttpSettings.extra = jsonObject;
		}
	}

	private static Outbounds4Ray BuildDnsOutbound()
	{
		return new Outbounds4Ray
		{
			tag = "dns",
			protocol = "dns"
		};
	}

	private void ApplyOutboundFragment()
	{
		List<Outbounds4Ray> list = _coreConfig.outbounds.Where(delegate(Outbounds4Ray n)
		{
			StreamSettings4Ray streamSettings = n.streamSettings;
			return streamSettings != null && !streamSettings.security.IsNullOrEmpty() && (n.streamSettings?.sockopt?.dialerProxy?.IsNullOrEmpty() ?? true);
		}).ToList();
		Mask4Ray obj = BuildFragmentsMasks();
		foreach (Outbounds4Ray item in list)
		{
			JsonObject jsonObject = (JsonUtils.ParseJson(JsonUtils.Serialize(item.streamSettings?.finalmask)) as JsonObject) ?? new JsonObject();
			JsonArray jsonArray = (jsonObject["tcp"] as JsonArray) ?? new JsonArray();
			if (jsonArray.Count == 0)
			{
				jsonArray.Add(JsonUtils.SerializeToNode(obj));
				jsonObject["tcp"] = jsonArray;
			}
			item.streamSettings.finalmask = jsonObject;
		}
	}

	private void ApplyFinalFragment()
	{
		Mask4Ray mask4Ray = BuildFragmentsMasks();
		List<Outbounds4Ray> list = _coreConfig.outbounds.Where((Outbounds4Ray n) => n.tag.StartsWith("proxy")).ToList();
		Outbounds4Ray obj = new Outbounds4Ray
		{
			tag = "proxy-fragment-freedom",
			protocol = "freedom"
		};
		StreamSettings4Ray streamSettings4Ray = new StreamSettings4Ray();
		Finalmask4Ray finalmask4Ray = new Finalmask4Ray();
		int num = 1;
		List<Mask4Ray> list2 = new List<Mask4Ray>(num);
		CollectionsMarshal.SetCount(list2, num);
		Span<Mask4Ray> span = CollectionsMarshal.AsSpan(list2);
		int index = 0;
		span[index] = mask4Ray;
		finalmask4Ray.tcp = list2;
		streamSettings4Ray.finalmask = finalmask4Ray;
		obj.streamSettings = streamSettings4Ray;
		Outbounds4Ray obj2 = obj;
		foreach (Outbounds4Ray item in list)
		{
			int index2 = _coreConfig.outbounds.IndexOf(item);
			string tag = item.tag;
			string text = "fragment-" + tag;
			Outbounds4Ray outbounds4Ray = JsonUtils.DeepCopy(obj2);
			outbounds4Ray.tag = tag;
			StreamSettings4Ray streamSettings = outbounds4Ray.streamSettings;
			if (streamSettings.sockopt == null)
			{
				Sockopt4Ray sockopt4Ray = (streamSettings.sockopt = new Sockopt4Ray());
			}
			outbounds4Ray.streamSettings.sockopt.dialerProxy = text;
			item.tag = text;
			_coreConfig.outbounds.Insert(index2, outbounds4Ray);
		}
	}

	private Mask4Ray BuildFragmentsMasks()
	{
		string packets = _config.Fragment4RayItem?.Packets.NullIfEmpty() ?? "tlshello";
		List<string> list = _config.Fragment4RayItem?.Lengths ?? new List<string>();
		List<string> list2 = _config.Fragment4RayItem?.Delays ?? new List<string>();
		string? obj = _config.Fragment4RayItem?.MaxSplit.NullIfEmpty() ?? "0";
		if (list.Count == 0)
		{
			int num = 1;
			List<string> list3 = new List<string>(num);
			CollectionsMarshal.SetCount(list3, num);
			Span<string> span = CollectionsMarshal.AsSpan(list3);
			int index = 0;
			span[index] = "50-100";
			list = list3;
		}
		if (list2.Count == 0)
		{
			int index = 1;
			List<string> list4 = new List<string>(index);
			CollectionsMarshal.SetCount(list4, index);
			Span<string> span2 = CollectionsMarshal.AsSpan(list4);
			int num = 0;
			span2[num] = "10-20";
			list2 = list4;
		}
		int value = 0;
		string[] array = obj.Split('-');
		if (array.Length != 0 && int.TryParse(array[0], out var result))
		{
			value = result;
		}
		return new Mask4Ray
		{
			type = "fragment",
			settings = new MaskSettings4Ray
			{
				packets = packets,
				lengths = list,
				delays = list2,
				maxSplit = value,
				length = list.FirstOrDefault(),
				delay = list2.FirstOrDefault()
			}
		};
	}

	private List<Outbounds4Ray> CloneOutbounds(List<Outbounds4Ray> outbounds)
	{
		List<Outbounds4Ray> list = new List<Outbounds4Ray>();
		foreach (Outbounds4Ray outbound in outbounds)
		{
			Outbounds4Ray outbounds4Ray = JsonUtils.DeepCopy(outbound);
			list.Add(outbounds4Ray);
			if (context.CustomOutboundMap.ContainsKey(outbound))
			{
				context.CustomOutboundMap[outbounds4Ray] = context.CustomOutboundMap[outbound];
			}
		}
		return list;
	}

	private void GenRouting()
	{
		try
		{
			if (context.IsTunEnabled)
			{
				List<RulesItem4Ray> list = JsonUtils.Deserialize<List<RulesItem4Ray>>(EmbedUtils.GetEmbedText("ServiceLib.Sample.SampleTunRules"));
				if (list != null)
				{
					_coreConfig.routing.rules.AddRange(list);
				}
				List<string> list2 = BuildRoutingDirectExe();
				if (list2.Count > 0)
				{
					_coreConfig.routing.rules.Add(new RulesItem4Ray
					{
						port = "53",
						process = list2,
						outboundTag = "dns"
					});
					_coreConfig.routing.rules.Add(new RulesItem4Ray
					{
						process = list2,
						outboundTag = "direct"
					});
				}
				List<RulesItem4Ray> rules = _coreConfig.routing.rules;
				RulesItem4Ray rulesItem4Ray = new RulesItem4Ray();
				int num = 1;
				List<string> list3 = new List<string>(num);
				CollectionsMarshal.SetCount(list3, num);
				Span<string> span = CollectionsMarshal.AsSpan(list3);
				int index = 0;
				span[index] = "tun";
				rulesItem4Ray.inboundTag = list3;
				rulesItem4Ray.port = "53";
				rulesItem4Ray.outboundTag = "dns";
				rules.Add(rulesItem4Ray);
			}
			if (_coreConfig.routing?.rules == null)
			{
				return;
			}
			_coreConfig.routing.domainStrategy = _config.RoutingBasicItem.DomainStrategy;
			RoutingItem routingItem = context.RoutingItem;
			if (routingItem != null)
			{
				if (routingItem.DomainStrategy.IsNotEmpty())
				{
					_coreConfig.routing.domainStrategy = routingItem.DomainStrategy;
				}
				foreach (RulesItem item in JsonUtils.Deserialize<List<RulesItem>>(routingItem.RuleSet))
				{
					if (item.Enabled && item.RuleType != ERuleType.DNS)
					{
						RulesItem4Ray userRule = JsonUtils.Deserialize<RulesItem4Ray>(JsonUtils.Serialize(item));
						GenRoutingUserRule(userRule);
					}
				}
			}
			List<string> balancerTagList = _coreConfig.routing.balancers?.Select((BalancersItem4Ray p) => p.tag).ToList() ?? new List<string>();
			if (balancerTagList.Count <= 0)
			{
				return;
			}
			foreach (RulesItem4Ray item2 in _coreConfig.routing.rules.Where((RulesItem4Ray r) => balancerTagList.Contains(r.outboundTag + "-balancer")))
			{
				item2.balancerTag = item2.outboundTag + "-balancer";
				item2.outboundTag = null;
			}
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private void GenRoutingUserRule(RulesItem4Ray? userRule)
	{
		checked
		{
			try
			{
				if (userRule == null)
				{
					return;
				}
				userRule.outboundTag = GenRoutingUserRuleOutbound(userRule.outboundTag ?? "proxy");
				if (userRule.port.IsNullOrEmpty())
				{
					userRule.port = null;
				}
				if (userRule.network.IsNullOrEmpty())
				{
					userRule.network = null;
				}
				List<string>? domain = userRule.domain;
				if (domain != null && domain.Count == 0)
				{
					userRule.domain = null;
				}
				List<string>? ip = userRule.ip;
				if (ip != null && ip.Count == 0)
				{
					userRule.ip = null;
				}
				List<string>? protocol = userRule.protocol;
				if (protocol != null && protocol.Count == 0)
				{
					userRule.protocol = null;
				}
				List<string>? inboundTag = userRule.inboundTag;
				if (inboundTag != null && inboundTag.Count == 0)
				{
					userRule.inboundTag = null;
				}
				List<string>? process = userRule.process;
				if (process != null && process.Count == 0)
				{
					userRule.process = null;
				}
				bool flag = false;
				List<string>? domain2 = userRule.domain;
				if (domain2 != null && domain2.Count > 0)
				{
					RulesItem4Ray rulesItem4Ray = JsonUtils.DeepCopy(userRule);
					rulesItem4Ray.ip = null;
					rulesItem4Ray.process = null;
					rulesItem4Ray.type = "field";
					for (int num = rulesItem4Ray.domain.Count - 1; num >= 0; num--)
					{
						if (rulesItem4Ray.domain[num].StartsWith('#'))
						{
							rulesItem4Ray.domain.RemoveAt(num);
						}
						rulesItem4Ray.domain[num] = rulesItem4Ray.domain[num].Replace("<COMMA>", ",");
					}
					_coreConfig.routing.rules.Add(rulesItem4Ray);
					flag = true;
				}
				List<string>? ip2 = userRule.ip;
				if (ip2 != null && ip2.Count > 0)
				{
					RulesItem4Ray rulesItem4Ray2 = JsonUtils.DeepCopy(userRule);
					rulesItem4Ray2.domain = null;
					rulesItem4Ray2.process = null;
					rulesItem4Ray2.type = "field";
					_coreConfig.routing.rules.Add(rulesItem4Ray2);
					flag = true;
				}
				List<string>? process2 = userRule.process;
				if (process2 != null && process2.Count > 0)
				{
					RulesItem4Ray rulesItem4Ray3 = JsonUtils.DeepCopy(userRule);
					rulesItem4Ray3.domain = null;
					rulesItem4Ray3.ip = null;
					rulesItem4Ray3.type = "field";
					_coreConfig.routing.rules.Add(rulesItem4Ray3);
					flag = true;
				}
				if (flag)
				{
					return;
				}
				if (!userRule.port.IsNotEmpty())
				{
					List<string>? protocol2 = userRule.protocol;
					if (protocol2 == null || protocol2.Count <= 0)
					{
						List<string>? inboundTag2 = userRule.inboundTag;
						if ((inboundTag2 == null || inboundTag2.Count <= 0) && userRule.network == null)
						{
							return;
						}
					}
				}
				RulesItem4Ray rulesItem4Ray4 = JsonUtils.DeepCopy(userRule);
				rulesItem4Ray4.type = "field";
				_coreConfig.routing.rules.Add(rulesItem4Ray4);
			}
			catch (Exception ex)
			{
				Logging.SaveLog(_tag, ex);
			}
		}
	}

	private string GenRoutingUserRuleOutbound(string outboundTag)
	{
		if (Global.OutboundTags.Contains(outboundTag))
		{
			return outboundTag;
		}
		ProfileItem valueOrDefault = context.AllProxiesMap.GetValueOrDefault("remark:" + outboundTag);
		if (valueOrDefault == null || (!Global.XraySupportConfigType.Contains(valueOrDefault.ConfigType) && !valueOrDefault.ConfigType.IsGroupType() && valueOrDefault.ConfigType != EConfigType.Outbound))
		{
			return "proxy";
		}
		string tag = $"{valueOrDefault.IndexId}-{"proxy"}-{valueOrDefault.Remarks}";
		if (_coreConfig.outbounds.Any((Outbounds4Ray p) => p.tag.StartsWith(tag)))
		{
			return tag;
		}
		List<Outbounds4Ray> list = new CoreConfigV2rayService(context with
		{
			Node = valueOrDefault
		}).BuildAllProxyOutbounds(tag);
		_coreConfig.outbounds.AddRange(list);
		if (list.Count((Outbounds4Ray n) => n.tag.StartsWith(tag)) > 1)
		{
			EMultipleLoad valueOrDefault2 = valueOrDefault.GetProtocolExtra().MultipleLoad.GetValueOrDefault();
			GenObservatory(valueOrDefault2, tag);
			GenBalancer(valueOrDefault2, tag);
		}
		return tag;
	}

	private RulesItem4Ray BuildFinalRule()
	{
		RulesItem4Ray rulesItem4Ray = new RulesItem4Ray
		{
			type = "field",
			network = "tcp,udp",
			outboundTag = "proxy"
		};
		BalancersItem4Ray balancersItem4Ray = _coreConfig?.routing?.balancers?.FirstOrDefault((BalancersItem4Ray b) => b.tag == "proxy-balancer", null);
		string obj = _coreConfig.routing?.domainStrategy ?? "AsIs";
		if (balancersItem4Ray != null)
		{
			rulesItem4Ray.outboundTag = null;
			rulesItem4Ray.balancerTag = balancersItem4Ray.tag;
		}
		if (obj == "IPIfNonMatch")
		{
			rulesItem4Ray.network = null;
			int num = 2;
			List<string> list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<string> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = "0.0.0.0/0";
			num2++;
			span[num2] = "::/0";
			rulesItem4Ray.ip = list;
		}
		return rulesItem4Ray;
	}

	private List<string> BuildRoutingDirectExe()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CoreInfo item in CoreInfoManager.Instance.GetCoreInfo())
		{
			if (!context.ProtectCoreTypeList.Contains(item.CoreType) || item.CoreType == ECoreType.v2rayN || item.CoreExes == null)
			{
				continue;
			}
			if (item.CoreType == ECoreType.Xray)
			{
				hashSet.Add("xray/");
				continue;
			}
			foreach (string coreEx in item.CoreExes)
			{
				_ = coreEx;
				string msg;
				string coreExecFile = CoreInfoManager.Instance.GetCoreExecFile(item, out msg);
				if (!coreExecFile.IsNullOrEmpty())
				{
					hashSet.Add(coreExecFile);
				}
			}
		}
		hashSet.Add("self/");
		return hashSet.ToList();
	}

	private void GenStatistic()
	{
		if (_config.GuiItem.EnableStatistics || _config.GuiItem.DisplayRealTimeSpeed)
		{
			Metrics4Ray metrics4Ray = new Metrics4Ray();
			Policy4Ray policy4Ray = new Policy4Ray();
			SystemPolicy4Ray systemPolicy4Ray = new SystemPolicy4Ray();
			_coreConfig.stats = new Stats4Ray();
			metrics4Ray.listen = $"{"127.0.0.1"}:{AppManager.Instance.StatePort}";
			_coreConfig.metrics = metrics4Ray;
			systemPolicy4Ray.statsOutboundDownlink = true;
			systemPolicy4Ray.statsOutboundUplink = true;
			policy4Ray.system = systemPolicy4Ray;
			_coreConfig.policy = policy4Ray;
		}
	}
}
