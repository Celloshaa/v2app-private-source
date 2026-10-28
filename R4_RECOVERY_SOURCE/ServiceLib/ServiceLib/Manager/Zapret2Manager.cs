using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.Manager;

public sealed class Zapret2Manager
{
	private sealed class HelperRequest
	{
		public string RuntimePath { get; set; } = string.Empty;

		public string StatePath { get; set; } = string.Empty;

		public int OwnerPid { get; set; }

		public long OwnerStartTimeUtcTicks { get; set; }

		public string StrategyId { get; set; } = string.Empty;

		public List<string> TargetIPv4 { get; set; } = new List<string>();

		public List<string> TargetIPv6 { get; set; } = new List<string>();

		public int Port { get; set; }

		public string Payload { get; set; } = string.Empty;

		public string L7 { get; set; } = string.Empty;

		public string Positions { get; set; } = string.Empty;

		public int Repeats { get; set; }

		public string IpId { get; set; } = string.Empty;

		public string DestinationScope { get; set; } = "node";

		public int? InterfaceIndex { get; set; }
	}

	private sealed class HelperState
	{
		public int? Pid { get; set; }
	}

	private const string RequestFileName = "zapret2-helper-request.json";

	private const string StateFileName = "zapret2-helper-state.json";

	private static readonly Lazy<Zapret2Manager> _instance = new Lazy<Zapret2Manager>(() => new Zapret2Manager());

	public static Zapret2Manager Instance => _instance.Value;

	private Zapret2Manager()
	{
	}

	public Task<(bool Success, string Message)> StartForNodeAsync(ProfileItem node)
	{
		return StartForNodeAsync(node, null);
	}

	public async Task<(bool Success, string Message)> StartForNodeAsync(ProfileItem node, string? profileIdOverride)
	{
		string profileId = (profileIdOverride.IsNullOrEmpty() ? BypassProfileManager.Instance.GetEffectiveProfileId(node) : profileIdOverride);
		return await StartForNodesAsync(new global::_003C_003Ez__ReadOnlySingleElementList<ProfileItem>(node), profileId);
	}

	public async Task<(bool Success, string Message)> StartForNodesAsync(IReadOnlyList<ProfileItem> nodes, string profileId)
	{
		if (nodes.Count == 0)
		{
			return (Success: false, Message: "Zapret2 batch requires at least one configuration.");
		}
		if (profileId == "builtin:direct:v1")
		{
			(bool, string) tuple = await CleanupStaleIfPresentAsync();
			return tuple.Item1 ? (Success: true, Message: "Bypass: Direct") : tuple;
		}
		ProfileItem profileItem = nodes.FirstOrDefault((ProfileItem node2) => !BypassProfileManager.IsCompatible(node2, profileId));
		if (profileItem != null)
		{
			return (Success: false, Message: "Selected bypass profile is not compatible with '" + profileItem.Remarks + "'.");
		}
		if (!Utils.IsWindows())
		{
			return (Success: false, Message: "Zapret2 packet bypass is only available on Windows in this build.");
		}
		if (!Zapret2ProfileManager.Instance.TryGetProfile(profileId, out Zapret2ProfileDefinition profile))
		{
			return (Success: false, Message: "Selected Zapret2 profile no longer exists.");
		}
		Zapret2ProfileValidationResult zapret2ProfileValidationResult = Zapret2ProfileManager.Instance.Validate(profile);
		if (!zapret2ProfileValidationResult.Success)
		{
			return (Success: false, Message: "Selected Zapret2 profile is invalid: " + zapret2ProfileValidationResult.Message);
		}
		string runtimePath = GetRuntimePath();
		string helperPath = GetHelperPath();
		string text = new string[7]
		{
			helperPath,
			Path.Combine(runtimePath, "winws2.exe"),
			Path.Combine(runtimePath, "cygwin1.dll"),
			Path.Combine(runtimePath, "WinDivert.dll"),
			Path.Combine(runtimePath, "WinDivert64.sys"),
			Path.Combine(runtimePath, "lua", "zapret-lib.lua"),
			Path.Combine(runtimePath, "lua", "zapret-antidpi.lua")
		}.FirstOrDefault((string path) => !File.Exists(path));
		if (text != null)
		{
			return (Success: false, Message: "Bundled Zapret2 runtime is incomplete: " + Path.GetFileName(text) + " is missing.");
		}
		List<int> list = nodes.Select((ProfileItem profileItem2) => (!(profile.PortMode == "fixed")) ? profileItem2.Port : profile.FixedPort).Distinct().ToList();
		if (list.Count != 1)
		{
			return (Success: false, Message: "Zapret2 batch requires configurations with the same effective destination port.");
		}
		int port = list[0];
		HashSet<string> targetIPv4 = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string> targetIPv6 = new HashSet<string>(StringComparer.Ordinal);
		if (profile.DestinationScope == "node")
		{
			foreach (ProfileItem node in nodes)
			{
				(List<string>, List<string>) tuple2 = await ResolveTargetAddressesAsync(node.Address, profile.AddressFamily);
				if (tuple2.Item1.Count == 0 && tuple2.Item2.Count == 0)
				{
					return (Success: false, Message: $"Zapret2 could not resolve a {profile.AddressFamily} destination for '{node.Remarks}'.");
				}
				targetIPv4.UnionWith(tuple2.Item1);
				targetIPv6.UnionWith(tuple2.Item2);
			}
		}
		int? interfaceIndex = ResolveInterfaceIndex(profile);
		if (!profile.InterfaceName.IsNullOrEmpty() && !interfaceIndex.HasValue)
		{
			return (Success: false, Message: "Network interface '" + profile.InterfaceName + "' is not available.");
		}
		using Process ownerProcess = Process.GetCurrentProcess();
		HelperRequest value = new HelperRequest
		{
			RuntimePath = runtimePath,
			StatePath = GetStatePath(),
			OwnerPid = Environment.ProcessId,
			OwnerStartTimeUtcTicks = ownerProcess.StartTime.ToUniversalTime().Ticks,
			StrategyId = profileId,
			TargetIPv4 = targetIPv4.ToList(),
			TargetIPv6 = targetIPv6.ToList(),
			Port = port,
			Payload = profile.Payload,
			L7 = profile.L7,
			Positions = profile.Positions,
			Repeats = profile.Repeats,
			IpId = profile.IpId,
			DestinationScope = profile.DestinationScope,
			InterfaceIndex = interfaceIndex
		};
		string requestPath = GetRequestPath();
		File.WriteAllText(requestPath, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
		Logging.SaveLog($"Zapret2 start profile={profileId} scope={profile.DestinationScope} family={profile.AddressFamily} port={port} nodes={nodes.Count} targets4={targetIPv4.Count} targets6={targetIPv6.Count}");
		(bool, string) result = await RunHelperAsync("start", requestPath);
		if (!result.Item1)
		{
			return result;
		}
		if (!TryReadOwnedState(out HelperState state) || !(state?.Pid).HasValue)
		{
			await RunHelperAsync("cleanup", requestPath);
			return (Success: false, Message: "Zapret2 helper started but readiness state was not produced.");
		}
		try
		{
			using Process process = Process.GetProcessById(state.Pid.Value);
			if (process.HasExited)
			{
				await RunHelperAsync("cleanup", requestPath);
				return (Success: false, Message: "Zapret2 helper exited during readiness verification.");
			}
		}
		catch (Exception ex)
		{
			await RunHelperAsync("cleanup", requestPath);
			Logging.SaveLog("Zapret2 readiness verification", ex);
			return (Success: false, Message: "Zapret2 readiness verification failed.");
		}
		return (Success: true, Message: (nodes.Count == 1) ? ("Bypass: " + profile.Name) : $"Bypass batch: {profile.Name} · {nodes.Count} configurations");
	}

	public async Task<(bool Success, string Message)> StopAsync()
	{
		if (!File.Exists(GetStatePath()))
		{
			return (Success: true, Message: "Zapret2 inactive");
		}
		HelperRequest value = BuildCleanupRequest();
		string requestPath = GetRequestPath();
		File.WriteAllText(requestPath, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
		(bool, string) result = await RunHelperAsync("stop", requestPath);
		if (!result.Item1)
		{
			return result;
		}
		return File.Exists(GetStatePath()) ? (Success: false, Message: "Zapret2 cleanup did not remove its state file.") : (Success: true, Message: "Zapret2 stopped");
	}

	public async Task<(bool Success, string Message)> CleanupStaleIfPresentAsync()
	{
		if (!File.Exists(GetStatePath()))
		{
			return (Success: true, Message: "No stale Zapret2 state");
		}
		HelperRequest value = BuildCleanupRequest();
		string requestPath = GetRequestPath();
		File.WriteAllText(requestPath, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
		return await RunHelperAsync("cleanup", requestPath);
	}

	public static IReadOnlyList<string> GetExactStrategyArguments(string profileId)
	{
		Zapret2ProfileDefinition zapret2ProfileDefinition = Zapret2ProfileManager.GetBuiltInProfiles().FirstOrDefault((Zapret2ProfileDefinition x) => x.Id == profileId);
		if (zapret2ProfileDefinition == null)
		{
			return Array.Empty<string>();
		}
		return BuildStrategyArguments(zapret2ProfileDefinition);
	}

	public static IReadOnlyList<string> BuildStrategyArguments(Zapret2ProfileDefinition profile)
	{
		return new global::_003C_003Ez__ReadOnlyArray<string>(new string[2]
		{
			"--payload=" + profile.Payload,
			$"--lua-desync=tcpseg:pos={profile.Positions}:ip_id={profile.IpId}:repeats={profile.Repeats}"
		});
	}

	public static string BuildRawFilter(IEnumerable<string> ipv4, int port)
	{
		return BuildRawFilter(ipv4, Array.Empty<string>(), port, "node", null);
	}

	public static string BuildRawFilter(IEnumerable<string> ipv4, IEnumerable<string> ipv6, int port, string destinationScope, int? interfaceIndex)
	{
		List<string> list = ipv4.Distinct<string>(StringComparer.Ordinal).ToList();
		List<string> list2 = ipv6.Distinct<string>(StringComparer.Ordinal).ToList();
		string value = ((!interfaceIndex.HasValue) ? string.Empty : $"&&ifIdx=={interfaceIndex.Value}");
		if (!(destinationScope == "all"))
		{
			List<string> list3 = new List<string>();
			List<string> list4 = new List<string>();
			if (list.Count > 0)
			{
				list3.AddRange(list.Select((string ip) => "ip.DstAddr==" + ip));
				list4.AddRange(list.Select((string ip) => "ip.SrcAddr==" + ip));
			}
			if (list2.Count > 0)
			{
				list3.AddRange(list2.Select((string ip) => "ipv6.DstAddr==" + ip));
				list4.AddRange(list2.Select((string ip) => "ipv6.SrcAddr==" + ip));
			}
			string value2 = string.Join("||", list3);
			string value3 = string.Join("||", list4);
			return $"--wf-raw=(outbound&&tcp.DstPort=={port}&&({value2}){value})||(inbound&&tcp.SrcPort=={port}&&({value3}){value})";
		}
		return $"--wf-raw=(outbound&&tcp.DstPort=={port}{value})||(inbound&&tcp.SrcPort=={port}{value})";
	}

	private static async Task<(List<string> IPv4, List<string> IPv6)> ResolveTargetAddressesAsync(string address, string addressFamily)
	{
		List<IPAddress> addresses = new List<IPAddress>();
		if (IPAddress.TryParse(address, out IPAddress address2))
		{
			addresses.Add(address2);
		}
		else
		{
			try
			{
				List<IPAddress> list = addresses;
				list.AddRange(await Dns.GetHostAddressesAsync(address));
			}
			catch (Exception ex)
			{
				Logging.SaveLog("Zapret2 DNS resolve", ex);
				return (IPv4: new List<string>(), IPv6: new List<string>());
			}
		}
		string text = addressFamily;
		bool flag = ((text == "ipv4" || text == "dual") ? true : false);
		List<string> item = (flag ? (from ip in addresses
			where ip.AddressFamily == AddressFamily.InterNetwork
			select ip.ToString()).Distinct<string>(StringComparer.Ordinal).ToList() : new List<string>());
		text = addressFamily;
		flag = ((text == "ipv6" || text == "dual") ? true : false);
		List<string> item2 = (flag ? (from ip in addresses
			where ip.AddressFamily == AddressFamily.InterNetworkV6
			select ip.ToString()).Distinct<string>(StringComparer.Ordinal).ToList() : new List<string>());
		return (IPv4: item, IPv6: item2);
	}

	private static int? ResolveInterfaceIndex(Zapret2ProfileDefinition profile)
	{
		if (profile.InterfaceName.IsNullOrEmpty())
		{
			return null;
		}
		NetworkInterface networkInterface = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault((NetworkInterface x) => string.Equals(x.Name, profile.InterfaceName, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Id, profile.InterfaceName, StringComparison.OrdinalIgnoreCase));
		if (networkInterface == null)
		{
			return null;
		}
		IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
		if (!(profile.AddressFamily == "ipv6"))
		{
			IPv4InterfaceProperties iPv4Properties = iPProperties.GetIPv4Properties();
			if (iPv4Properties == null)
			{
				return iPProperties.GetIPv6Properties()?.Index;
			}
			return iPv4Properties.Index;
		}
		return iPProperties.GetIPv6Properties()?.Index;
	}

	private static HelperRequest BuildCleanupRequest()
	{
		HelperRequest obj = new HelperRequest
		{
			RuntimePath = GetRuntimePath(),
			StatePath = GetStatePath(),
			StrategyId = "builtin:zapret2:tls-generic:v1"
		};
		int num = 1;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		int index = 0;
		span[index] = "127.0.0.1";
		obj.TargetIPv4 = list;
		obj.Port = 443;
		obj.Payload = "tls_client_hello";
		obj.L7 = "tls";
		obj.Positions = "0,midsld";
		obj.Repeats = 260;
		obj.IpId = "rnd";
		obj.DestinationScope = "node";
		return obj;
	}

	private static async Task<(bool Success, string Message)> RunHelperAsync(string command, string requestPath)
	{
		string helperPath = GetHelperPath();
		if (!File.Exists(helperPath))
		{
			return (Success: false, Message: "Bundled Zapret2 helper is missing.");
		}
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo
			{
				FileName = helperPath,
				Arguments = command + " \"" + requestPath + "\"",
				WorkingDirectory = Path.GetDirectoryName(helperPath),
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			};
			using Process process = Process.Start(startInfo);
			if (process == null)
			{
				return (Success: false, Message: "Failed to start elevated Zapret2 helper.");
			}
			await process.WaitForExitAsync();
			return (process.ExitCode == 0) ? (Success: true, Message: "Zapret2 helper completed") : (Success: false, Message: $"Zapret2 helper failed with exit code {process.ExitCode}.");
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
		{
			return (Success: false, Message: "Administrator permission was cancelled. Zapret2 was not started.");
		}
		catch (Exception ex2)
		{
			Logging.SaveLog("Zapret2 helper", ex2);
			return (Success: false, Message: "Zapret2 helper failed.");
		}
	}

	private static bool TryReadOwnedState(out HelperState? state)
	{
		state = null;
		try
		{
			string statePath = GetStatePath();
			if (!File.Exists(statePath))
			{
				return false;
			}
			state = JsonSerializer.Deserialize<HelperState>(File.ReadAllText(statePath));
			return state != null;
		}
		catch
		{
			return false;
		}
	}

	private static string GetRuntimePath()
	{
		return Path.Combine(Utils.GetBinPath(string.Empty), "zapret2", "runtime");
	}

	private static string GetHelperPath()
	{
		return Path.Combine(Utils.GetBinPath(string.Empty), "zapret2", "v2rayN.Zapret2Helper.exe");
	}

	private static string GetRequestPath()
	{
		return Utils.GetConfigPath("zapret2-helper-request.json");
	}

	private static string GetStatePath()
	{
		return Utils.GetConfigPath("zapret2-helper-state.json");
	}
}
