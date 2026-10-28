using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Resx;

namespace ServiceLib.Manager;

public sealed class CoreInfoManager
{
	private static readonly Lazy<CoreInfoManager> _instance = new Lazy<CoreInfoManager>(() => new CoreInfoManager());

	private List<CoreInfo>? _coreInfo;

	public static CoreInfoManager Instance => _instance.Value;

	public CoreInfoManager()
	{
		InitCoreInfo();
	}

	public CoreInfo? GetCoreInfo(ECoreType coreType)
	{
		if (_coreInfo == null)
		{
			InitCoreInfo();
		}
		return _coreInfo?.FirstOrDefault((CoreInfo t) => t.CoreType == coreType);
	}

	public List<CoreInfo> GetCoreInfo()
	{
		if (_coreInfo == null)
		{
			InitCoreInfo();
		}
		return _coreInfo ?? new List<CoreInfo>();
	}

	public string GetCoreExecFile(CoreInfo? coreInfo, out string msg)
	{
		string text = string.Empty;
		msg = string.Empty;
		foreach (string item in coreInfo?.CoreExes)
		{
			string binPath = Utils.GetBinPath(Utils.GetExeName(item), coreInfo.CoreType.ToString());
			if (File.Exists(binPath))
			{
				text = binPath;
				break;
			}
		}
		if (text.IsNullOrEmpty())
		{
			msg = string.Format(ResUI.NotFoundCore, Utils.GetBinPath("", coreInfo?.CoreType.ToString()), coreInfo?.CoreExes?.LastOrDefault(), coreInfo?.Url);
			Logging.SaveLog(msg);
		}
		return text;
	}

	public List<ECoreType> GetCheckUpdateCoreTypes()
	{
		List<ECoreType> list = new List<ECoreType>();
		if (RuntimeInformation.ProcessArchitecture != Architecture.X86)
		{
			if (IsCheckUpdateSupported(ECoreType.v2rayN))
			{
				list.Add(ECoreType.v2rayN);
			}
			if (!Utils.IsWindows() || Environment.OSVersion.Version.Major >= 10)
			{
				list.Add(ECoreType.Xray);
				list.Add(ECoreType.mihomo);
				list.Add(ECoreType.sing_box);
			}
		}
		return list;
	}

	public bool IsCheckUpdateSupported(ECoreType type)
	{
		return type switch
		{
			ECoreType.v2rayN => !Utils.IsPackagedInstall(), 
			ECoreType.Xray => true, 
			ECoreType.mihomo => true, 
			ECoreType.sing_box => true, 
			_ => false, 
		};
	}

	public bool GetCheckPreRelease(ECoreType type, bool preRelease)
	{
		return type switch
		{
			ECoreType.v2rayN => preRelease, 
			ECoreType.Xray => preRelease, 
			_ => false, 
		};
	}

	private void InitCoreInfo()
	{
		string coreUrl = GetCoreUrl(ECoreType.v2rayN);
		string coreUrl2 = GetCoreUrl(ECoreType.Xray);
		string coreUrl3 = GetCoreUrl(ECoreType.mihomo);
		string coreUrl4 = GetCoreUrl(ECoreType.sing_box);
		int num = 15;
		List<CoreInfo> list = new List<CoreInfo>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<CoreInfo> span = CollectionsMarshal.AsSpan(list);
		int num2 = 0;
		span[num2] = new CoreInfo
		{
			CoreType = ECoreType.v2rayN,
			Url = GetCoreUrl(ECoreType.v2rayN),
			ReleaseApiUrl = coreUrl.Replace("https://github.com", "https://api.github.com/repos"),
			DownloadUrlWin64 = coreUrl + "/download/{0}/v2rayN-windows-64.zip",
			DownloadUrlWinArm64 = coreUrl + "/download/{0}/v2rayN-windows-arm64.zip",
			DownloadUrlLinux64 = coreUrl + "/download/{0}/v2rayN-linux-64.zip",
			DownloadUrlLinuxArm64 = coreUrl + "/download/{0}/v2rayN-linux-arm64.zip",
			DownloadUrlLinuxRiscV64 = coreUrl + "/download/{0}/v2rayN-linux-riscv64.zip",
			DownloadUrlLinuxLoong64 = coreUrl + "/download/{0}/v2rayN-linux-loong64.zip",
			DownloadUrlOSX64 = coreUrl + "/download/{0}/v2rayN-macos-64.zip",
			DownloadUrlOSXArm64 = coreUrl + "/download/{0}/v2rayN-macos-arm64.zip"
		};
		num2++;
		ref CoreInfo reference = ref span[num2];
		CoreInfo obj = new CoreInfo
		{
			CoreType = ECoreType.v2fly
		};
		int num3 = 1;
		List<string> list2 = new List<string>(num3);
		CollectionsMarshal.SetCount(list2, num3);
		Span<string> span2 = CollectionsMarshal.AsSpan(list2);
		int index = 0;
		span2[index] = "v2ray";
		obj.CoreExes = list2;
		obj.Arguments = "{0}";
		obj.Url = GetCoreUrl(ECoreType.v2fly);
		obj.Match = "V2Ray";
		obj.VersionArg = "-version";
		obj.Environment = new Dictionary<string, string> { 
		{
			"V2RAY_LOCATION_ASSET",
			Utils.GetBinPath("")
		} };
		reference = obj;
		num2++;
		ref CoreInfo reference2 = ref span[num2];
		CoreInfo obj2 = new CoreInfo
		{
			CoreType = ECoreType.v2fly_v5
		};
		index = 1;
		List<string> list3 = new List<string>(index);
		CollectionsMarshal.SetCount(list3, index);
		Span<string> span3 = CollectionsMarshal.AsSpan(list3);
		num3 = 0;
		span3[num3] = "v2ray";
		obj2.CoreExes = list3;
		obj2.Arguments = "run -c {0} -format jsonv5";
		obj2.Url = GetCoreUrl(ECoreType.v2fly_v5);
		obj2.Match = "V2Ray";
		obj2.VersionArg = "version";
		obj2.Environment = new Dictionary<string, string> { 
		{
			"V2RAY_LOCATION_ASSET",
			Utils.GetBinPath("")
		} };
		reference2 = obj2;
		num2++;
		ref CoreInfo reference3 = ref span[num2];
		CoreInfo obj3 = new CoreInfo
		{
			CoreType = ECoreType.Xray
		};
		num3 = 1;
		List<string> list4 = new List<string>(num3);
		CollectionsMarshal.SetCount(list4, num3);
		Span<string> span4 = CollectionsMarshal.AsSpan(list4);
		index = 0;
		span4[index] = "xray";
		obj3.CoreExes = list4;
		obj3.Arguments = "run -c {0}";
		obj3.Url = GetCoreUrl(ECoreType.Xray);
		obj3.ReleaseApiUrl = coreUrl2.Replace("https://github.com", "https://api.github.com/repos");
		obj3.DownloadUrlWin64 = coreUrl2 + "/download/{0}/Xray-windows-64.zip";
		obj3.DownloadUrlWinArm64 = coreUrl2 + "/download/{0}/Xray-windows-arm64-v8a.zip";
		obj3.DownloadUrlLinux64 = coreUrl2 + "/download/{0}/Xray-linux-64.zip";
		obj3.DownloadUrlLinuxArm64 = coreUrl2 + "/download/{0}/Xray-linux-arm64-v8a.zip";
		obj3.DownloadUrlLinuxRiscV64 = coreUrl2 + "/download/{0}/Xray-linux-riscv64.zip";
		obj3.DownloadUrlLinuxLoong64 = coreUrl2 + "/download/{0}/Xray-linux-loong64.zip";
		obj3.DownloadUrlOSX64 = coreUrl2 + "/download/{0}/Xray-macos-64.zip";
		obj3.DownloadUrlOSXArm64 = coreUrl2 + "/download/{0}/Xray-macos-arm64-v8a.zip";
		obj3.Match = "Xray";
		obj3.VersionArg = "-version";
		obj3.Environment = new Dictionary<string, string>
		{
			{
				"XRAY_LOCATION_ASSET",
				Utils.GetBinPath("")
			},
			{
				"XRAY_LOCATION_CERT",
				Utils.GetBinPath("")
			}
		};
		reference3 = obj3;
		num2++;
		span[num2] = new CoreInfo
		{
			CoreType = ECoreType.mihomo,
			CoreExes = GetMihomoCoreExes(),
			Arguments = "-f {0}" + PortableMode(),
			Url = GetCoreUrl(ECoreType.mihomo),
			ReleaseApiUrl = coreUrl3.Replace("https://github.com", "https://api.github.com/repos"),
			DownloadUrlWin64 = coreUrl3 + "/download/{0}/mihomo-windows-amd64-v1-{0}.zip",
			DownloadUrlWinArm64 = coreUrl3 + "/download/{0}/mihomo-windows-arm64-{0}.zip",
			DownloadUrlLinux64 = coreUrl3 + "/download/{0}/mihomo-linux-amd64-v1-{0}.gz",
			DownloadUrlLinuxArm64 = coreUrl3 + "/download/{0}/mihomo-linux-arm64-{0}.gz",
			DownloadUrlLinuxRiscV64 = coreUrl3 + "/download/{0}/mihomo-linux-riscv64-{0}.gz",
			DownloadUrlLinuxLoong64 = coreUrl3 + "/download/{0}/mihomo-linux-loong64-abi2-{0}.gz",
			DownloadUrlOSX64 = coreUrl3 + "/download/{0}/mihomo-darwin-amd64-v1-{0}.gz",
			DownloadUrlOSXArm64 = coreUrl3 + "/download/{0}/mihomo-darwin-arm64-{0}.gz",
			Match = "Mihomo",
			VersionArg = "-v"
		};
		num2++;
		ref CoreInfo reference4 = ref span[num2];
		CoreInfo obj4 = new CoreInfo
		{
			CoreType = ECoreType.hysteria
		};
		index = 1;
		List<string> list5 = new List<string>(index);
		CollectionsMarshal.SetCount(list5, index);
		Span<string> span5 = CollectionsMarshal.AsSpan(list5);
		num3 = 0;
		span5[num3] = "hysteria";
		obj4.CoreExes = list5;
		obj4.Arguments = "";
		obj4.Url = GetCoreUrl(ECoreType.hysteria);
		reference4 = obj4;
		num2++;
		ref CoreInfo reference5 = ref span[num2];
		CoreInfo obj5 = new CoreInfo
		{
			CoreType = ECoreType.naiveproxy
		};
		num3 = 2;
		List<string> list6 = new List<string>(num3);
		CollectionsMarshal.SetCount(list6, num3);
		Span<string> span6 = CollectionsMarshal.AsSpan(list6);
		index = 0;
		span6[index] = "naive";
		index++;
		span6[index] = "naiveproxy";
		obj5.CoreExes = list6;
		obj5.Arguments = "{0}";
		obj5.Url = GetCoreUrl(ECoreType.naiveproxy);
		reference5 = obj5;
		num2++;
		ref CoreInfo reference6 = ref span[num2];
		CoreInfo obj6 = new CoreInfo
		{
			CoreType = ECoreType.tuic
		};
		index = 2;
		List<string> list7 = new List<string>(index);
		CollectionsMarshal.SetCount(list7, index);
		Span<string> span7 = CollectionsMarshal.AsSpan(list7);
		num3 = 0;
		span7[num3] = "tuic-client";
		num3++;
		span7[num3] = "tuic";
		obj6.CoreExes = list7;
		obj6.Arguments = "-c {0}";
		obj6.Url = GetCoreUrl(ECoreType.tuic);
		reference6 = obj6;
		num2++;
		ref CoreInfo reference7 = ref span[num2];
		CoreInfo obj7 = new CoreInfo
		{
			CoreType = ECoreType.sing_box
		};
		num3 = 2;
		List<string> list8 = new List<string>(num3);
		CollectionsMarshal.SetCount(list8, num3);
		Span<string> span8 = CollectionsMarshal.AsSpan(list8);
		index = 0;
		span8[index] = "sing-box-client";
		index++;
		span8[index] = "sing-box";
		obj7.CoreExes = list8;
		obj7.Arguments = "run -c {0} --disable-color";
		obj7.Url = GetCoreUrl(ECoreType.sing_box);
		obj7.ReleaseApiUrl = coreUrl4.Replace("https://github.com", "https://api.github.com/repos");
		obj7.DownloadUrlWin64 = coreUrl4 + "/download/{0}/sing-box-{1}-windows-amd64.zip";
		obj7.DownloadUrlWinArm64 = coreUrl4 + "/download/{0}/sing-box-{1}-windows-arm64.zip";
		obj7.DownloadUrlLinux64 = coreUrl4 + "/download/{0}/sing-box-{1}-linux-amd64.tar.gz";
		obj7.DownloadUrlLinuxArm64 = coreUrl4 + "/download/{0}/sing-box-{1}-linux-arm64.tar.gz";
		obj7.DownloadUrlLinuxRiscV64 = coreUrl4 + "/download/{0}/sing-box-{1}-linux-riscv64.tar.gz";
		obj7.DownloadUrlLinuxLoong64 = coreUrl4 + "/download/{0}/sing-box-{1}-linux-loong64.tar.gz";
		obj7.DownloadUrlOSX64 = coreUrl4 + "/download/{0}/sing-box-{1}-darwin-amd64.tar.gz";
		obj7.DownloadUrlOSXArm64 = coreUrl4 + "/download/{0}/sing-box-{1}-darwin-arm64.tar.gz";
		obj7.Match = "sing-box";
		obj7.VersionArg = "version";
		reference7 = obj7;
		num2++;
		ref CoreInfo reference8 = ref span[num2];
		CoreInfo obj8 = new CoreInfo
		{
			CoreType = ECoreType.juicity
		};
		index = 2;
		List<string> list9 = new List<string>(index);
		CollectionsMarshal.SetCount(list9, index);
		Span<string> span9 = CollectionsMarshal.AsSpan(list9);
		num3 = 0;
		span9[num3] = "juicity-client";
		num3++;
		span9[num3] = "juicity";
		obj8.CoreExes = list9;
		obj8.Arguments = "run -c {0}";
		obj8.Url = GetCoreUrl(ECoreType.juicity);
		reference8 = obj8;
		num2++;
		ref CoreInfo reference9 = ref span[num2];
		CoreInfo obj9 = new CoreInfo
		{
			CoreType = ECoreType.hysteria2
		};
		num3 = 3;
		List<string> list10 = new List<string>(num3);
		CollectionsMarshal.SetCount(list10, num3);
		Span<string> span10 = CollectionsMarshal.AsSpan(list10);
		index = 0;
		span10[index] = "hysteria-windows-amd64";
		index++;
		span10[index] = "hysteria-linux-amd64";
		index++;
		span10[index] = "hysteria";
		obj9.CoreExes = list10;
		obj9.Arguments = "";
		obj9.Url = GetCoreUrl(ECoreType.hysteria2);
		reference9 = obj9;
		num2++;
		ref CoreInfo reference10 = ref span[num2];
		CoreInfo obj10 = new CoreInfo
		{
			CoreType = ECoreType.brook
		};
		index = 3;
		List<string> list11 = new List<string>(index);
		CollectionsMarshal.SetCount(list11, index);
		Span<string> span11 = CollectionsMarshal.AsSpan(list11);
		num3 = 0;
		span11[num3] = "brook_windows_amd64";
		num3++;
		span11[num3] = "brook_linux_amd64";
		num3++;
		span11[num3] = "brook";
		obj10.CoreExes = list11;
		obj10.Arguments = " {0}";
		obj10.Url = GetCoreUrl(ECoreType.brook);
		obj10.AbsolutePath = true;
		reference10 = obj10;
		num2++;
		ref CoreInfo reference11 = ref span[num2];
		CoreInfo obj11 = new CoreInfo
		{
			CoreType = ECoreType.overtls
		};
		num3 = 2;
		List<string> list12 = new List<string>(num3);
		CollectionsMarshal.SetCount(list12, num3);
		Span<string> span12 = CollectionsMarshal.AsSpan(list12);
		index = 0;
		span12[index] = "overtls-bin";
		index++;
		span12[index] = "overtls";
		obj11.CoreExes = list12;
		obj11.Arguments = "-r client -c {0}";
		obj11.Url = GetCoreUrl(ECoreType.overtls);
		obj11.AbsolutePath = false;
		reference11 = obj11;
		num2++;
		ref CoreInfo reference12 = ref span[num2];
		CoreInfo obj12 = new CoreInfo
		{
			CoreType = ECoreType.shadowquic
		};
		index = 1;
		List<string> list13 = new List<string>(index);
		CollectionsMarshal.SetCount(list13, index);
		Span<string> span13 = CollectionsMarshal.AsSpan(list13);
		num3 = 0;
		span13[num3] = "shadowquic";
		obj12.CoreExes = list13;
		obj12.Arguments = "-c {0}";
		obj12.Url = GetCoreUrl(ECoreType.shadowquic);
		obj12.AbsolutePath = false;
		reference12 = obj12;
		num2++;
		ref CoreInfo reference13 = ref span[num2];
		CoreInfo obj13 = new CoreInfo
		{
			CoreType = ECoreType.mieru
		};
		num3 = 1;
		List<string> list14 = new List<string>(num3);
		CollectionsMarshal.SetCount(list14, num3);
		Span<string> span14 = CollectionsMarshal.AsSpan(list14);
		index = 0;
		span14[index] = "mieru";
		obj13.CoreExes = list14;
		obj13.Arguments = "run";
		obj13.Url = GetCoreUrl(ECoreType.mieru);
		obj13.AbsolutePath = false;
		obj13.Environment = new Dictionary<string, string> { { "MIERU_CONFIG_JSON_FILE", "{0}" } };
		reference13 = obj13;
		_coreInfo = list;
	}

	private static string PortableMode()
	{
		return " -d " + Utils.GetBinPath("").AppendQuotes();
	}

	private static string GetCoreUrl(ECoreType eCoreType)
	{
		return "https://github.com/" + Global.CoreUrls[eCoreType] + "/releases";
	}

	private static List<string>? GetMihomoCoreExes()
	{
		List<string> list = new List<string>();
		if (Utils.IsWindows())
		{
			list.Add("mihomo-windows-amd64-v1");
			list.Add("mihomo-windows-amd64-compatible");
			list.Add("mihomo-windows-amd64");
			list.Add("mihomo-windows-arm64");
		}
		else if (Utils.IsLinux())
		{
			list.Add("mihomo-linux-amd64-v1");
			list.Add("mihomo-linux-amd64");
			list.Add("mihomo-linux-arm64");
			list.Add("mihomo-linux-riscv64");
			list.Add("mihomo-linux-loong64-abi2");
		}
		else if (Utils.IsMacOS())
		{
			list.Add("mihomo-darwin-amd64-v1");
			list.Add("mihomo-darwin-amd64");
			list.Add("mihomo-darwin-arm64");
		}
		list.Add("clash");
		list.Add("mihomo");
		return list;
	}
}
