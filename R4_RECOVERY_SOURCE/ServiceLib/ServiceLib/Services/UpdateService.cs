using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.Services;

public class UpdateService(Config config, Func<bool, string, Task> updateFunc)
{
	private readonly Config? _config = config;

	private readonly Func<bool, string, Task>? _updateFunc = updateFunc;

	private static readonly string _tag = "UpdateService";

	public async Task CheckUpdateGuiN(bool preRelease, bool blProxy = true, CancellationToken cancellationToken = default(CancellationToken))
	{
		_ = string.Empty;
		string fileName = string.Empty;
		DownloadService downloadHandle = new DownloadService();
		downloadHandle.UpdateCompleted += delegate(object? sender2, UpdateResult args)
		{
			if (args.Success)
			{
				UpdateFunc(notify: false, ResUI.MsgDownloadV2rayCoreSuccessfully);
				UpdateFunc(notify: true, Utils.UrlEncode(fileName));
			}
			else
			{
				UpdateFunc(notify: false, args.Msg);
			}
		};
		downloadHandle.Error += delegate(object sender2, ErrorEventArgs args)
		{
			UpdateFunc(notify: false, args.GetException().Message);
		};
		await UpdateFunc(notify: false, string.Format(ResUI.MsgStartUpdating, ECoreType.v2rayN));
		UpdateResult result = await CheckUpdateAsync(downloadHandle, ECoreType.v2rayN, preRelease, blProxy);
		if (result.Success)
		{
			await UpdateFunc(notify: false, string.Format(ResUI.MsgParsingSuccessfully, ECoreType.v2rayN));
			await UpdateFunc(notify: false, result.Msg);
			string url = result.Url;
			fileName = Utils.GetTempPath(Utils.GetGuid());
			await downloadHandle.DownloadFileAsync(new FileDownloadRequest
			{
				FileUrl = url,
				FilePath = fileName
			}, blProxy, cancellationToken);
		}
		else
		{
			await UpdateFunc(notify: false, result.Msg);
		}
	}

	public async Task CheckUpdateCore(ECoreType type, bool preRelease, bool blProxy = true, CancellationToken cancellationToken = default(CancellationToken))
	{
		_ = string.Empty;
		string fileName = string.Empty;
		DownloadService downloadHandle = new DownloadService();
		downloadHandle.UpdateCompleted += delegate(object? sender2, UpdateResult args)
		{
			if (args.Success)
			{
				UpdateFunc(notify: false, ResUI.MsgDownloadV2rayCoreSuccessfully);
				UpdateFunc(notify: false, ResUI.MsgUnpacking);
				try
				{
					UpdateFunc(notify: true, fileName);
					return;
				}
				catch (Exception ex)
				{
					UpdateFunc(notify: false, ex.Message);
					return;
				}
			}
			UpdateFunc(notify: false, args.Msg);
		};
		downloadHandle.Error += delegate(object sender2, ErrorEventArgs args)
		{
			UpdateFunc(notify: false, args.GetException().Message);
		};
		await UpdateFunc(notify: false, string.Format(ResUI.MsgStartUpdating, type));
		UpdateResult result = await CheckUpdateAsync(downloadHandle, type, preRelease, blProxy);
		if (result.Success)
		{
			await UpdateFunc(notify: false, string.Format(ResUI.MsgParsingSuccessfully, type));
			await UpdateFunc(notify: false, result.Msg);
			string url = result.Url;
			string text = (url.Contains(".tar.gz") ? ".tar.gz" : Path.GetExtension(url));
			fileName = Utils.GetTempPath(Utils.GetGuid() + text);
			await downloadHandle.DownloadFileAsync(new FileDownloadRequest
			{
				FileUrl = url,
				FilePath = fileName
			}, blProxy, cancellationToken);
		}
		else if (!result.Msg.IsNullOrEmpty())
		{
			await UpdateFunc(notify: false, result.Msg);
		}
	}

	public async Task<UpdateResult> CheckHasUpdateOnly(ECoreType type, bool preRelease, bool blProxy = true, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!CoreInfoManager.Instance.IsCheckUpdateSupported(type))
		{
			return new UpdateResult(success: false, ResUI.MsgNotSupport);
		}
		DownloadService downloadHandle = new DownloadService();
		bool checkPreRelease = CoreInfoManager.Instance.GetCheckPreRelease(type, preRelease);
		return await CheckUpdateAsync(downloadHandle, type, checkPreRelease, blProxy, cancellationToken);
	}

	public async Task<List<string>> CheckHasUpdateOnlyAll(bool blProxy = true, CancellationToken cancellationToken = default(CancellationToken))
	{
		List<string> msgs = new List<string>();
		foreach (ECoreType type in CoreInfoManager.Instance.GetCheckUpdateCoreTypes())
		{
			if (config.CheckUpdateItem.SelectedCoreTypes?.Contains(type.ToString()) ?? true)
			{
				bool preRelease = config.CheckUpdateItem.CheckPreReleaseCoreTypes?.Contains(type.ToString()) ?? false;
				UpdateResult updateResult = await CheckHasUpdateOnly(type, preRelease, blProxy, cancellationToken);
				if (updateResult.Success && updateResult.Version != null)
				{
					string text = string.Format(ResUI.MsgCheckUpdateHasNewVersion, type, updateResult.Version);
					msgs.Add(text);
					AppManager.Instance.SetLastCheckUpdateResult(type, text);
				}
				else
				{
					AppManager.Instance.SetLastCheckUpdateResult(type, updateResult.Msg);
				}
			}
		}
		return msgs;
	}

	public async Task UpdateGeoFileAll(bool blProxy = true, CancellationToken cancellationToken = default(CancellationToken))
	{
		List<FileDownloadRequest> requests = new List<FileDownloadRequest>();
		requests.AddRange(GetGeoFilesRequest());
		requests.AddRange(GetOtherFilesRequest());
		List<FileDownloadRequest> list = requests;
		list.AddRange(await GetSrsFileAllRequest());
		requests.Reverse();
		await DownloadGeoFiles(requests, blProxy, cancellationToken);
		await UpdateFunc(notify: true, string.Format(ResUI.MsgDownloadGeoFileSuccessfully, "geo"));
	}

	private async Task<UpdateResult> CheckUpdateAsync(DownloadService downloadHandle, ECoreType type, bool preRelease, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			UpdateResult updateResult = await GetRemoteVersion(downloadHandle, type, preRelease, blProxy, cancellationToken);
			if (!updateResult.Success || updateResult.Version == null)
			{
				return updateResult;
			}
			return await ParseDownloadUrl(type, updateResult, cancellationToken);
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			await UpdateFunc(notify: false, ex.Message);
			return new UpdateResult(success: false, ex.Message);
		}
	}

	private async Task<UpdateResult> GetRemoteVersion(DownloadService downloadHandle, ECoreType type, bool preRelease, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
		_ = string.Empty;
		string version;
		if (preRelease || coreInfo?.LockedMaxVersion != null)
		{
			string url = coreInfo?.ReleaseApiUrl;
			string text = await downloadHandle.TryDownloadString(url, blProxy, "v2rayN", cancellationToken);
			if (text.IsNullOrEmpty())
			{
				return new UpdateResult(success: false, "");
			}
			List<GitHubRelease> list = JsonUtils.Deserialize<List<GitHubRelease>>(text);
			version = ((!preRelease) ? list?.First((GitHubRelease r) => !r.Prerelease) : list?.First())?.TagName;
			if (coreInfo?.LockedMaxVersion != null)
			{
				SemanticVersion lockedMaxVersion = coreInfo.LockedMaxVersion;
				if (new SemanticVersion(version) > lockedMaxVersion)
				{
					version = ((from r in list?.Where((GitHubRelease r) => preRelease || !r.Prerelease)
						select new
						{
							Release = r,
							IsValid = SemanticVersion.TryParse(r.TagName, out SemanticVersion result),
							Version = result
						} into x
						where x.IsValid && x.Version <= coreInfo.LockedMaxVersion
						select x).MaxBy(x => x.Version)?.Release)?.TagName;
				}
			}
		}
		else
		{
			string url2 = Path.Combine(coreInfo.Url, "latest");
			string text2 = await downloadHandle.UrlRedirectAsync(url2, blProxy, cancellationToken);
			if (text2 == null)
			{
				return new UpdateResult(success: false, "");
			}
			version = text2?.Split("/tag/").LastOrDefault();
		}
		return new UpdateResult(success: true, new SemanticVersion(version));
	}

	[GeneratedRegex("v?(?<version>\\d+\\.\\d+\\.\\d+(?:-[0-9a-zA-Z.-]+)?(?:\\+[0-9a-zA-Z.-]+)?)", RegexOptions.IgnoreCase)]
	[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.504")]
	private static Regex SemVerRegex()
	{
		return _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__SemVerRegex_0.Instance;
	}

	private async Task<SemanticVersion> GetCoreVersion(ECoreType type, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
			string text = string.Empty;
			foreach (string coreEx in coreInfo.CoreExes)
			{
				string binPath = Utils.GetBinPath(Utils.GetExeName(coreEx), coreInfo.CoreType.ToString());
				if (File.Exists(binPath))
				{
					text = binPath;
					break;
				}
			}
			if (!File.Exists(text))
			{
				string.Format(ResUI.NotFoundCore, "", "", "");
				return new SemanticVersion("");
			}
			string input = (await Utils.GetCliWrapOutput(text, coreInfo.VersionArg, cancellationToken)) ?? "";
			return new SemanticVersion(SemVerRegex().Match(input).Groups["version"].Value);
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			await UpdateFunc(notify: false, ex.Message);
			return new SemanticVersion("");
		}
	}

	private async Task<UpdateResult> ParseDownloadUrl(ECoreType type, UpdateResult result, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			SemanticVersion version = result.Version ?? new SemanticVersion(0, 0, 0);
			CoreInfo coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
			string coreUrl = (await GetUrlFromCore(coreInfo)) ?? string.Empty;
			SemanticVersion semanticVersion;
			string msg;
			string url;
			switch (type)
			{
			case ECoreType.v2fly:
			case ECoreType.Xray:
			case ECoreType.v2fly_v5:
			case ECoreType.mihomo:
				semanticVersion = await GetCoreVersion(type, cancellationToken);
				msg = string.Format(ResUI.IsLatestCore, type, semanticVersion.ToStandardVersionString("v"));
				url = string.Format(coreUrl, version);
				break;
			case ECoreType.sing_box:
				semanticVersion = await GetCoreVersion(type, cancellationToken);
				msg = string.Format(ResUI.IsLatestCore, type, semanticVersion.ToStandardVersionString("v"));
				url = string.Format(coreUrl, version, version.ToString().RemovePrefix("v"));
				break;
			case ECoreType.v2rayN:
				semanticVersion = new SemanticVersion(Utils.GetVersionInfo());
				msg = string.Format(ResUI.IsLatestN, type, semanticVersion.ToStandardVersionString("v"));
				url = string.Format(coreUrl, version);
				break;
			default:
				throw new ArgumentException("Type");
			}
			if (semanticVersion >= version && !version.Equals(new SemanticVersion(0, 0, 0)))
			{
				return new UpdateResult(success: false, msg);
			}
			result.Url = url;
			return result;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			await UpdateFunc(notify: false, ex.Message);
			return new UpdateResult(success: false, ex.Message);
		}
	}

	private async Task<string?> GetUrlFromCore(CoreInfo? coreInfo)
	{
		if (Utils.IsWindows())
		{
			string text = RuntimeInformation.ProcessArchitecture switch
			{
				Architecture.Arm64 => coreInfo?.DownloadUrlWinArm64, 
				Architecture.X64 => coreInfo?.DownloadUrlWin64, 
				_ => null, 
			};
			if (coreInfo == null || coreInfo.CoreType != ECoreType.v2rayN)
			{
				return text;
			}
			if (File.Exists(Path.Combine(Utils.GetBaseDirectory(), "libHarfBuzzSharp.dll")))
			{
				return text?.Replace(".zip", "-desktop.zip");
			}
			return text;
		}
		if (Utils.IsLinux())
		{
			return RuntimeInformation.ProcessArchitecture switch
			{
				Architecture.Arm64 => coreInfo?.DownloadUrlLinuxArm64, 
				Architecture.RiscV64 => coreInfo?.DownloadUrlLinuxRiscV64, 
				Architecture.LoongArch64 => coreInfo?.DownloadUrlLinuxLoong64, 
				Architecture.X64 => coreInfo?.DownloadUrlLinux64, 
				_ => null, 
			};
		}
		if (Utils.IsMacOS())
		{
			return RuntimeInformation.ProcessArchitecture switch
			{
				Architecture.Arm64 => coreInfo?.DownloadUrlOSXArm64, 
				Architecture.X64 => coreInfo?.DownloadUrlOSX64, 
				_ => null, 
			};
		}
		return await Task.FromResult("");
	}

	private List<FileDownloadRequest> GetGeoFilesRequest()
	{
		string geoUrl = (string.IsNullOrEmpty(config?.ConstItem.GeoSourceUrl) ? "https://github.com/Loyalsoldier/v2ray-rules-dat/releases/latest/download/{0}.dat" : config.ConstItem.GeoSourceUrl);
		int num = 2;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		int num2 = 0;
		span[num2] = "geosite";
		num2++;
		span[num2] = "geoip";
		return (from geoName in list
			let fileName = geoName + ".dat"
			let targetPath = Utils.GetBinPath(fileName ?? "")
			let url = string.Format(geoUrl, geoName)
			select new FileDownloadRequest
			{
				FileUrl = url,
				FilePath = targetPath,
				DisplayFileName = fileName
			}).ToList();
	}

	private List<FileDownloadRequest> GetOtherFilesRequest()
	{
		if (config.ConstItem.GeoSourceUrl.IsNotEmpty())
		{
			return new List<FileDownloadRequest>();
		}
		return Global.OtherGeoUrls.Select(delegate(string url)
		{
			string fileName = Path.GetFileName(url);
			string binPath = Utils.GetBinPath(fileName ?? "");
			return new FileDownloadRequest
			{
				FileUrl = url,
				FilePath = binPath,
				DisplayFileName = fileName
			};
		}).ToList();
	}

	private async Task<List<FileDownloadRequest>> GetSrsFileAllRequest()
	{
		List<string> geoipFiles = new List<string>();
		List<string> geoSiteFiles = new List<string>();
		foreach (RoutingItem item in await AppManager.Instance.RoutingItems())
		{
			foreach (RulesItem item2 in JsonUtils.Deserialize<List<RulesItem>>(item.RuleSet) ?? new List<RulesItem>())
			{
				AddPrefixedItems(item2.Ip, "geoip:", geoipFiles);
				AddPrefixedItems(item2.Domain, "geosite:", geoSiteFiles);
			}
		}
		DNSItem dNSItem = await AppManager.Instance.GetDNSItem(ECoreType.sing_box);
		if (dNSItem != null)
		{
			ExtractDnsRuleSets(dNSItem.NormalDNS, geoipFiles, geoSiteFiles);
			ExtractDnsRuleSets(dNSItem.TunDNS, geoipFiles, geoSiteFiles);
		}
		geoSiteFiles.AddRange(new global::_003C_003Ez__ReadOnlyArray<string>(new string[4] { "google", "cn", "geolocation-cn", "category-ads-all" }));
		string binPath = Utils.GetBinPath("srss");
		if (!Directory.Exists(binPath))
		{
			Directory.CreateDirectory(binPath);
		}
		return (from item in (from f in geoipFiles.Distinct()
				select (type: "geoip", file: f)).Concat(from f in geoSiteFiles.Distinct()
				select (type: "geosite", file: f))
			select GetSrsFileRequest(item.type, item.file)).ToList();
	}

	private void AddPrefixedItems(List<string>? items, string prefix, List<string> output)
	{
		if (items == null)
		{
			return;
		}
		foreach (string item in items)
		{
			if (item.StartsWith(prefix))
			{
				output.Add(item.Substring(prefix.Length));
			}
		}
	}

	private void ExtractDnsRuleSets(string? dnsJson, List<string> geoipFiles, List<string> geoSiteFiles)
	{
		if (string.IsNullOrEmpty(dnsJson))
		{
			return;
		}
		try
		{
			Dns4Sbox dns4Sbox = JsonUtils.Deserialize<Dns4Sbox>(dnsJson);
			if (dns4Sbox?.rules == null)
			{
				return;
			}
			foreach (Rule4Sbox rule in dns4Sbox.rules)
			{
				ExtractSrsRuleSets(rule, geoipFiles, geoSiteFiles);
			}
		}
		catch
		{
		}
	}

	private void ExtractSrsRuleSets(Rule4Sbox? rule, List<string> geoipFiles, List<string> geoSiteFiles)
	{
		if (rule == null)
		{
			return;
		}
		AddPrefixedItems(rule.rule_set, "geosite-", geoSiteFiles);
		AddPrefixedItems(rule.rule_set, "geoip-", geoipFiles);
		if (rule.rules == null)
		{
			return;
		}
		foreach (Rule4Sbox rule2 in rule.rules)
		{
			ExtractSrsRuleSets(rule2, geoipFiles, geoSiteFiles);
		}
	}

	private FileDownloadRequest GetSrsFileRequest(string type, string srsName)
	{
		string format = (string.IsNullOrEmpty(config.ConstItem.SrsSourceUrl) ? "https://raw.githubusercontent.com/2dust/sing-box-rules/rule-set-{0}/{1}.srs" : config.ConstItem.SrsSourceUrl);
		string text = type + "-" + srsName + ".srs";
		string filePath = Path.Combine(Utils.GetBinPath("srss"), text);
		string fileUrl = string.Format(format, type, type + "-" + srsName, srsName);
		return new FileDownloadRequest
		{
			FileUrl = fileUrl,
			FilePath = filePath,
			DisplayFileName = text
		};
	}

	private async Task DownloadGeoFiles(List<FileDownloadRequest> requests, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		Dictionary<string, string> tmpFilePathDict = new Dictionary<string, string>();
		List<FileDownloadRequest> list = new List<FileDownloadRequest>();
		foreach (FileDownloadRequest request in requests)
		{
			string tempPath = Utils.GetTempPath(Utils.GetGuid());
			tmpFilePathDict[request.FilePath] = tempPath;
			list.Add(request with
			{
				FilePath = tempPath
			});
		}
		DownloadService downloadService = new DownloadService();
		downloadService.UpdateCompleted += delegate(object? sender2, UpdateResult args)
		{
			if (args.Success)
			{
				foreach (FileDownloadRequest request2 in requests)
				{
					try
					{
						string text = tmpFilePathDict[request2.FilePath];
						if (File.Exists(text))
						{
							File.Copy(text, request2.FilePath, overwrite: true);
							File.Delete(text);
						}
					}
					catch (Exception ex)
					{
						UpdateFunc(notify: false, ex.Message);
					}
				}
				return;
			}
			UpdateFunc(notify: false, args.Msg);
		};
		downloadService.Error += delegate(object sender2, ErrorEventArgs args)
		{
			UpdateFunc(notify: false, args.GetException().Message);
		};
		await downloadService.DownloadSmallFilesAsync(list, blProxy, cancellationToken);
	}

	private async Task UpdateFunc(bool notify, string msg)
	{
		await (updateFunc?.Invoke(notify, msg));
	}
}
