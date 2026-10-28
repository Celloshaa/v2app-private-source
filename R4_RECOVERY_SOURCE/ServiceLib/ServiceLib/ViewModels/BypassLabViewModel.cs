using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.ViewModels;

public class BypassLabViewModel : MyReactiveObject
{
	private CancellationTokenSource? _testCts;

	private List<ProfileItem> _connectionNodeItems = new List<ProfileItem>();

	[CompilerGenerated]
	private string _003CCurrentNodeLabel_003Ek__BackingField = "No active node";

	[CompilerGenerated]
	private string _003CPreferredLabel_003Ek__BackingField = "Preferred: Direct";

	[CompilerGenerated]
	private string _003CStatusText_003Ek__BackingField = "Ready";

	[CompilerGenerated]
	private Zapret2ProfileDefinition? _003CSelectedProfile_003Ek__BackingField;

	[CompilerGenerated]
	private BypassTestResult? _003CSelectedResult_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CIsTesting_003Ek__BackingField;

	public BulkObservableCollection<ConnectionLabNodeItem> ConnectionNodes { get; } = new BulkObservableCollection<ConnectionLabNodeItem>();

	public BulkObservableCollection<Zapret2ProfileDefinition> Profiles { get; } = new BulkObservableCollection<Zapret2ProfileDefinition>();

	public BulkObservableCollection<BypassTestCandidateItem> Candidates { get; } = new BulkObservableCollection<BypassTestCandidateItem>();

	public BulkObservableCollection<BypassTestResult> Results { get; } = new BulkObservableCollection<BypassTestResult>();

	public BulkObservableCollection<string> InterfaceNames { get; } = new BulkObservableCollection<string>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public Zapret2ProfileDefinition? SelectedProfile
	{
		get
		{
			return _003CSelectedProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedProfile_003Ek__BackingField, value, "SelectedProfile");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public BypassTestResult? SelectedResult
	{
		get
		{
			return _003CSelectedResult_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedResult_003Ek__BackingField, value, "SelectedResult");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CurrentNodeLabel
	{
		get
		{
			return _003CCurrentNodeLabel_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCurrentNodeLabel_003Ek__BackingField, value, "CurrentNodeLabel");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string PreferredLabel
	{
		get
		{
			return _003CPreferredLabel_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPreferredLabel_003Ek__BackingField, value, "PreferredLabel");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string StatusText
	{
		get
		{
			return _003CStatusText_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CStatusText_003Ek__BackingField, value, "StatusText");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsTesting
	{
		get
		{
			return _003CIsTesting_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIsTesting_003Ek__BackingField, value, "IsTesting");
		}
	}

	public ProfileItem? CurrentNode { get; private set; }

	public BypassLabViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		InterfaceNames.Add(string.Empty);
		foreach (string item in (from x in NetworkInterface.GetAllNetworkInterfaces()
			where x.OperationalStatus != OperationalStatus.NotPresent
			select x.Name into x
			where !x.IsNullOrEmpty()
			select x).Distinct<string>(StringComparer.OrdinalIgnoreCase).OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase))
		{
			InterfaceNames.Add(item);
		}
	}

	public async Task InitializeAsync()
	{
		await RefreshActiveRouteAsync();
		RefreshProfiles();
		RefreshCandidates();
		RefreshPreferred();
		await RefreshConnectionMatrixAsync();
	}

	public async Task RefreshConnectionMatrixAsync()
	{
		_connectionNodeItems = (await AppManager.Instance.ProfileItems(string.Empty)) ?? new List<ProfileItem>();
		ConnectionNodes.ReplaceRange(ConnectionLabManager.Instance.BuildMatrix(_connectionNodeItems));
		await RefreshActiveRouteAsync();
	}

	private async Task RefreshActiveRouteAsync()
	{
		CurrentNode = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		if (CurrentNode == null)
		{
			CurrentNodeLabel = "Active route: none";
			PreferredLabel = "No configuration selected";
			return;
		}
		string text;
		if (CurrentNode.ConfigType == EConfigType.SlipNet)
		{
			text = "SlipNet · Native";
		}
		else
		{
			string preferredProfileId = BypassProfileManager.Instance.GetPreferredProfileId(CurrentNode.IndexId);
			if (preferredProfileId == "builtin:direct:v1")
			{
				bool flag = MyReactiveObject._config.Inbound.FirstOrDefault()?.RouteOnly ?? false;
				bool enableIPv6Address = MyReactiveObject._config.TunModeItem.EnableIPv6Address;
				text = "Direct · IPv6 " + (enableIPv6Address ? "on" : "off") + " · " + (flag ? "Route-only" : "Normal");
			}
			else
			{
				text = BypassProfileManager.GetDisplayName(preferredProfileId);
			}
		}
		string value = (CoreManager.Instance.IsRunning ? "Connected" : "Selected · stopped");
		CurrentNodeLabel = $"{value}: {CurrentNode.Remarks} → {text}";
		PreferredLabel = "Current condition: " + text;
	}

	public async Task<ConnectionLabRunResult> RunAllConnectionsAsync()
	{
		_testCts?.Dispose();
		_testCts = new CancellationTokenSource();
		IsTesting = true;
		StatusText = "Testing every config × every connection condition · fast real-ping probe (up to 5 seconds) · full cleanup between pairs";
		ConnectionLabRunResult result;
		try
		{
			ConnectionLabRunResult connectionLabRunResult = await ConnectionLabManager.Instance.RunAllAsync(_connectionNodeItems, _testCts.Token);
			StatusText = connectionLabRunResult.Summary;
			result = connectionLabRunResult;
		}
		catch (OperationCanceledException)
		{
			StatusText = "Test cancelled. Cleanup completed and the previous connection was restored when possible.";
			result = new ConnectionLabRunResult(Array.Empty<ConnectionLabPairResult>(), RestoredPreviousConnection: false, StatusText);
		}
		finally
		{
			IsTesting = false;
			await RefreshConnectionMatrixAsync();
		}
		return result;
	}

	public async Task<ConnectionLabRunResult> RunConfigConnectionsAsync(string nodeId)
	{
		ProfileItem profileItem = _connectionNodeItems.FirstOrDefault((ProfileItem x) => x.IndexId == nodeId) ?? throw new InvalidOperationException("Configuration no longer exists.");
		_testCts?.Dispose();
		_testCts = new CancellationTokenSource();
		IsTesting = true;
		StatusText = "Testing all Phase 1 conditions for " + profileItem.Remarks + ".";
		ConnectionLabRunResult result;
		try
		{
			ConnectionLabRunResult connectionLabRunResult = await ConnectionLabManager.Instance.RunNodeAsync(profileItem, _testCts.Token);
			StatusText = connectionLabRunResult.Summary;
			result = connectionLabRunResult;
		}
		catch (OperationCanceledException)
		{
			StatusText = "Test cancelled. Cleanup completed and the previous connection was restored when possible.";
			result = new ConnectionLabRunResult(Array.Empty<ConnectionLabPairResult>(), RestoredPreviousConnection: false, StatusText);
		}
		finally
		{
			IsTesting = false;
			await RefreshConnectionMatrixAsync();
		}
		return result;
	}

	public async Task UseConnectionAsync(string nodeId, string strategyId)
	{
		StatusText = (await ConnectionLabManager.Instance.ConnectPairAsync(nodeId, strategyId)).Item2;
		await RefreshConnectionMatrixAsync();
	}

	public async Task ConnectBestAsync()
	{
		StatusText = (await ConnectionLabManager.Instance.ConnectBestAsync()).Item2;
		await RefreshConnectionMatrixAsync();
	}

	public async Task StopConnectionAsync()
	{
		await ConnectionLabManager.Instance.StopAsync();
		StatusText = "Connection stopped. V2App-owned helpers were cleaned up.";
		await RefreshConnectionMatrixAsync();
	}

	public void RefreshProfiles(string? selectId = null)
	{
		if (selectId == null)
		{
			selectId = SelectedProfile?.Id;
		}
		List<Zapret2ProfileDefinition> list = new List<Zapret2ProfileDefinition>
		{
			new Zapret2ProfileDefinition
			{
				Id = "builtin:direct:v1",
				Name = "Direct",
				IsBuiltIn = true,
				Payload = "-",
				L7 = "-",
				Positions = "-",
				Repeats = 0,
				IpId = "-",
				PortMode = "node",
				AddressFamily = "dual",
				DestinationScope = "node"
			}
		};
		list.AddRange(Zapret2ProfileManager.Instance.GetAllProfiles());
		Profiles.ReplaceRange(list);
		SelectedProfile = list.FirstOrDefault((Zapret2ProfileDefinition x) => x.Id == selectId) ?? list.FirstOrDefault();
	}

	public Zapret2ProfileDefinition NewCustomProfile()
	{
		Zapret2ProfileDefinition zapret2ProfileDefinition = new Zapret2ProfileDefinition
		{
			Name = "Custom TLS profile",
			Payload = "tls_client_hello",
			L7 = "tls",
			Positions = "0,midsld",
			Repeats = 260,
			IpId = "rnd",
			PortMode = "node",
			FixedPort = 443,
			AddressFamily = "ipv4",
			DestinationScope = "node",
			InterfaceName = string.Empty
		};
		Profiles.Add(zapret2ProfileDefinition);
		SelectedProfile = zapret2ProfileDefinition;
		StatusText = "New profile. Edit the fields, then Save.";
		return zapret2ProfileDefinition;
	}

	public Zapret2ProfileDefinition SaveSelectedProfile()
	{
		if (SelectedProfile == null || SelectedProfile.IsBuiltIn || SelectedProfile.Id == "builtin:direct:v1")
		{
			throw new InvalidOperationException("Built-in profiles cannot be edited.");
		}
		Zapret2ProfileDefinition zapret2ProfileDefinition = Zapret2ProfileManager.Instance.SaveCustomProfile(SelectedProfile);
		RefreshProfiles(zapret2ProfileDefinition.Id);
		RefreshCandidates();
		StatusText = "Saved: " + zapret2ProfileDefinition.Name;
		return zapret2ProfileDefinition;
	}

	public bool DeleteSelectedProfile()
	{
		if (SelectedProfile == null || SelectedProfile.IsBuiltIn)
		{
			return false;
		}
		string id = SelectedProfile.Id;
		bool num = Zapret2ProfileManager.Instance.DeleteCustomProfile(id);
		if (num)
		{
			RefreshProfiles();
			RefreshCandidates();
			StatusText = "Custom profile deleted. Existing node preference is preserved until you choose another profile or Direct.";
		}
		return num;
	}

	public string ExportSelectedProfile()
	{
		if (SelectedProfile == null)
		{
			throw new InvalidOperationException("Select a custom profile first.");
		}
		return Zapret2ProfileManager.Instance.ExportProfile(SelectedProfile.Id);
	}

	public Zapret2ProfileDefinition ImportProfile(string json)
	{
		Zapret2ProfileDefinition zapret2ProfileDefinition = Zapret2ProfileManager.Instance.ImportProfile(json);
		RefreshProfiles(zapret2ProfileDefinition.Id);
		RefreshCandidates();
		StatusText = "Imported: " + zapret2ProfileDefinition.Name;
		return zapret2ProfileDefinition;
	}

	public void RefreshCandidates()
	{
		if (CurrentNode == null)
		{
			Candidates.Clear();
			return;
		}
		Dictionary<string, bool> dictionary = Candidates.ToDictionary<BypassTestCandidateItem, string, bool>((BypassTestCandidateItem x) => x.ProfileId, (BypassTestCandidateItem x) => x.IsSelected, StringComparer.Ordinal);
		List<BypassTestCandidateItem> list = new List<BypassTestCandidateItem>
		{
			new BypassTestCandidateItem
			{
				ProfileId = "builtin:direct:v1",
				Name = "Direct · always included",
				IsSelected = true,
				CanToggle = false
			}
		};
		foreach (Zapret2ProfileDefinition item in from profile in Zapret2ProfileManager.Instance.GetAllProfiles()
			where BypassProfileManager.IsCompatible(CurrentNode, profile)
			select profile)
		{
			bool flag = item.Id == "builtin:zapret2:tls-generic:v1" || (item.Id == "builtin:zapret2:tls-ws:v1" && string.Equals(CurrentNode.GetNetwork(), "ws", StringComparison.OrdinalIgnoreCase));
			list.Add(new BypassTestCandidateItem
			{
				ProfileId = item.Id,
				Name = item.Name,
				IsSelected = (dictionary.TryGetValue(item.Id, out var value) ? value : flag)
			});
		}
		Candidates.ReplaceRange(list);
	}

	public async Task<BypassAutoTestRunResult> RunTestsAsync()
	{
		if (CurrentNode == null)
		{
			throw new InvalidOperationException("Select a node before testing bypass profiles.");
		}
		List<string> list = (from x in Candidates
			where x.IsSelected && x.ProfileId != "builtin:direct:v1"
			select x.ProfileId).ToList();
		if (list.Count > 2)
		{
			throw new InvalidOperationException("Select at most 2 bypass profiles. Direct is always included.");
		}
		_testCts?.Dispose();
		_testCts = new CancellationTokenSource();
		IsTesting = true;
		StatusText = "Testing up to 3 candidates · 15 seconds each · cleanup between candidates";
		Results.Clear();
		try
		{
			BypassAutoTestRunResult bypassAutoTestRunResult = await BypassAutoTestManager.Instance.RunAsync(CurrentNode, list, _testCts.Token);
			Results.ReplaceRange(bypassAutoTestRunResult.Results);
			StatusText = bypassAutoTestRunResult.Summary;
			return bypassAutoTestRunResult;
		}
		catch (OperationCanceledException)
		{
			StatusText = "Test cancelled. Cleanup completed.";
			return new BypassAutoTestRunResult(Array.Empty<BypassTestResult>(), RestoredPreviousConnection: false, StatusText);
		}
		finally
		{
			IsTesting = false;
		}
	}

	public void CancelTests()
	{
		_testCts?.Cancel();
	}

	public void UseSelectedResult()
	{
		if (CurrentNode == null || (object)SelectedResult == null)
		{
			throw new InvalidOperationException("Select a test result first.");
		}
		if (SelectedResult.Status != BypassTestStatus.Pass)
		{
			throw new InvalidOperationException("Only a PASS result can be saved as the preferred bypass.");
		}
		BypassProfileManager.Instance.SetPreferredProfileId(CurrentNode.IndexId, SelectedResult.ProfileId);
		RefreshPreferred();
		StatusText = "Preferred bypass saved: " + SelectedResult.ProfileName + ". It applies on the next connection.";
	}

	public void UseDirect()
	{
		if (CurrentNode != null)
		{
			BypassProfileManager.Instance.ClearPreferredProfileId(CurrentNode.IndexId);
			RefreshPreferred();
			StatusText = "Preferred bypass cleared. Direct will be used on the next connection.";
		}
	}

	public void UseSelectedProfile()
	{
		if (CurrentNode == null || SelectedProfile == null)
		{
			throw new InvalidOperationException("Select a bypass profile first.");
		}
		if (!BypassProfileManager.IsCompatible(CurrentNode, SelectedProfile.Id))
		{
			throw new InvalidOperationException("This bypass profile is not compatible with the selected node.");
		}
		BypassProfileManager.Instance.SetPreferredProfileId(CurrentNode.IndexId, SelectedProfile.Id);
		RefreshPreferred();
		StatusText = "Preferred bypass saved: " + BypassProfileManager.GetDisplayName(SelectedProfile.Id) + ". It applies on the next connection.";
	}

	private void RefreshPreferred()
	{
		if (CurrentNode == null)
		{
			PreferredLabel = "Preferred: Direct";
			return;
		}
		string preferredProfileId = BypassProfileManager.Instance.GetPreferredProfileId(CurrentNode.IndexId);
		PreferredLabel = "Preferred: " + BypassProfileManager.GetDisplayName(preferredProfileId);
	}
}
