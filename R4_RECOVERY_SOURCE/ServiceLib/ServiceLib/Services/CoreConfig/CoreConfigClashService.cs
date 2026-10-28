using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ServiceLib.Services.CoreConfig;

public class CoreConfigClashService(Config config, bool isTunEnabled)
{
	private static readonly string _tag = "CoreConfigClashService";

	public async Task<RetResult> GenerateClientCustomConfig(ProfileItem node, string? fileName)
	{
		RetResult ret = new RetResult();
		if (node == null || fileName == null)
		{
			ret.Msg = ResUI.CheckServerSettings;
			return ret;
		}
		ret.Msg = ResUI.InitialConfiguration;
		try
		{
			if (node == null)
			{
				ret.Msg = ResUI.CheckServerSettings;
				return ret;
			}
			if (File.Exists(fileName))
			{
				File.Delete(fileName);
			}
			string text = node.Address;
			if (text.IsNullOrEmpty())
			{
				ret.Msg = ResUI.FailedGetDefaultConfiguration;
				return ret;
			}
			if (!File.Exists(text))
			{
				text = Path.Combine(Utils.GetConfigPath(), text);
			}
			if (!File.Exists(text))
			{
				ret.Msg = ResUI.FailedReadConfiguration + "1";
				return ret;
			}
			string tagYamlStr1 = "!<str>";
			string tagYamlStr2 = "__strn__";
			string tagYamlStr3 = "!!str";
			string text2 = (await File.ReadAllTextAsync(text)).Replace(tagYamlStr1, tagYamlStr2);
			if (text2.Contains("<<:") && text2.Contains('*') && text2.Contains('&'))
			{
				text2 = YamlUtils.PreprocessYaml(text2);
			}
			Dictionary<string, object> fileContent = YamlUtils.FromYaml<Dictionary<string, object>>(text2);
			if (fileContent == null)
			{
				ret.Msg = ResUI.FailedConversionConfiguration;
				return ret;
			}
			fileContent["mixed-port"] = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
			fileContent["log-level"] = GetLogLevel(config.CoreBasicItem.Loglevel);
			fileContent["external-controller"] = $"{"127.0.0.1"}:{AppManager.Instance.StatePort2}";
			fileContent.Remove("secret");
			if (config.Inbound.First().AllowLANConn)
			{
				fileContent["allow-lan"] = "true";
				fileContent["bind-address"] = "*";
			}
			else
			{
				fileContent["allow-lan"] = "false";
			}
			fileContent["ipv6"] = config.ClashUIItem.EnableIPv6;
			fileContent.TryAdd("mode", "Rule");
			if (isTunEnabled)
			{
				string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.clash_tun_yaml");
				if (embedText.IsNotEmpty())
				{
					Dictionary<string, object> dictionary = YamlUtils.FromYaml<Dictionary<string, object>>(embedText);
					if (dictionary != null)
					{
						fileContent["tun"] = dictionary["tun"];
					}
				}
			}
			try
			{
				await MixinContent(fileContent, node);
			}
			catch (Exception ex)
			{
				Logging.SaveLog(_tag + "-Mixin", ex);
			}
			List<(Dictionary<object, object>, string)> list = new List<(Dictionary<object, object>, string)>();
			if (fileContent.GetValueOrDefault("proxies") is List<object> source)
			{
				foreach (Dictionary<object, object> item3 in source.OfType<Dictionary<object, object>>())
				{
					if (item3.GetValueOrDefault("reality-opts") is Dictionary<object, object> dictionary2 && dictionary2.GetValueOrDefault("short-id") is string text3 && !text3.StartsWith(tagYamlStr2, StringComparison.Ordinal))
					{
						list.Add((dictionary2, text3));
						dictionary2["short-id"] = new YamlScalarNode(text3)
						{
							Style = ScalarStyle.DoubleQuoted
						};
					}
				}
			}
			string contents = YamlUtils.ToYaml(fileContent).Replace(tagYamlStr2, tagYamlStr3);
			foreach (var item4 in list)
			{
				Dictionary<object, object> item = item4.Item1;
				string item2 = item4.Item2;
				item["short-id"] = item2;
			}
			await File.WriteAllTextAsync(fileName, contents);
			if (!File.Exists(fileName))
			{
				ret.Msg = ResUI.FailedReadConfiguration + "2";
				return ret;
			}
			ret.Msg = string.Format(ResUI.SuccessfulConfiguration, node.GetSummary() ?? "");
			ret.Success = true;
			return ret;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			ret.Msg = ResUI.FailedGenDefaultConfiguration;
			return ret;
		}
	}

	private async Task MixinContent(Dictionary<string, object> fileContent, ProfileItem node)
	{
		if (!config.ClashUIItem.EnableMixinContent)
		{
			return;
		}
		string configPath = Utils.GetConfigPath("Mixin.yaml");
		if (!File.Exists(configPath))
		{
			string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.clash_mixin_yaml");
			await File.AppendAllTextAsync(configPath, embedText);
		}
		Dictionary<string, object> dictionary = YamlUtils.FromYaml<Dictionary<string, object>>(await File.ReadAllTextAsync(Utils.GetConfigPath("Mixin.yaml")));
		if (dictionary == null)
		{
			return;
		}
		foreach (KeyValuePair<string, object> item in dictionary)
		{
			if (isTunEnabled || !(item.Key == "tun"))
			{
				if (item.Key.StartsWith("prepend-") || item.Key.StartsWith("append-") || item.Key.StartsWith("removed-"))
				{
					ModifyContentMerge(fileContent, item.Key, item.Value);
				}
				else
				{
					fileContent[item.Key] = item.Value;
				}
			}
		}
	}

	private void ModifyContentMerge(Dictionary<string, object> fileContent, string key, object value)
	{
		bool flag = false;
		bool flag2 = false;
		if (key.StartsWith("prepend-"))
		{
			flag = true;
			key = key.Replace("prepend-", "");
		}
		else if (key.StartsWith("append-"))
		{
			flag = false;
			key = key.Replace("append-", "");
		}
		else
		{
			if (!key.StartsWith("removed-"))
			{
				return;
			}
			flag2 = true;
			key = key.Replace("removed-", "");
		}
		if (!flag2 && fileContent.TryAdd(key, value))
		{
			return;
		}
		List<object> lstOri = (List<object>)fileContent[key];
		List<object> list = (List<object>)value;
		if (flag2)
		{
			foreach (object item in list)
			{
				lstOri.RemoveAll((object t) => t.ToString().StartsWith(item.ToString()));
			}
			return;
		}
		if (flag)
		{
			list.Reverse();
			list.ForEach(delegate(object item2)
			{
				lstOri.Insert(0, item2);
			});
		}
		else
		{
			list.ForEach(lstOri.Add);
		}
	}

	private string GetLogLevel(string level)
	{
		if (level == "none")
		{
			return "silent";
		}
		return level;
	}
}
