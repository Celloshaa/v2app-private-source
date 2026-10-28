using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;

namespace ServiceLib.ViewModels;

public class DomainResolverViewModel : MyReactiveObject
{
	private CancellationTokenSource? _runCts;

	private readonly ProfileItem? _initialNode;

	[CompilerGenerated]
	private string _003CManualCandidate_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CCurrentNodeLabel_003Ek__BackingField = "No active node";

	[CompilerGenerated]
	private string _003CStatusText_003Ek__BackingField = "Ready";

	[CompilerGenerated]
	private DomainResolverTarget? _003CSelectedTarget_003Ek__BackingField;

	[CompilerGenerated]
	private DomainCandidateResult? _003CSelectedResult_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CIsTesting_003Ek__BackingField;

	public BulkObservableCollection<DomainResolverTarget> Targets { get; } = new BulkObservableCollection<DomainResolverTarget>();

	public BulkObservableCollection<ConnectionCapabilityItem> Capabilities { get; } = new BulkObservableCollection<ConnectionCapabilityItem>();

	public BulkObservableCollection<DomainCandidateResult> Results { get; } = new BulkObservableCollection<DomainCandidateResult>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public DomainResolverTarget? SelectedTarget
	{
		get
		{
			return _003CSelectedTarget_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedTarget_003Ek__BackingField, value, "SelectedTarget");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public DomainCandidateResult? SelectedResult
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
	public string ManualCandidate
	{
		get
		{
			return _003CManualCandidate_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CManualCandidate_003Ek__BackingField, value, "ManualCandidate");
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

	public DomainResolverViewModel(ProfileItem? initialNode = null)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		_initialNode = initialNode;
	}

	public async Task InitializeAsync()
	{
		ProfileItem profileItem = _initialNode;
		if (profileItem == null)
		{
			profileItem = await ConfigHandler.GetDefaultServer(MyReactiveObject._config);
		}
		CurrentNode = profileItem;
		CurrentNodeLabel = ((CurrentNode == null) ? "No active node" : $"{CurrentNode.Remarks} · {CurrentNode.ConfigType} · {CurrentNode.GetNetwork()} · {CurrentNode.Port}");
		RefreshTargets();
		RefreshCapabilities();
		StatusText = ((CurrentNode == null) ? "Select a node before finding a working domain." : ((Targets.Count == 0) ? "The selected node has no supported hostname field for Domain Resolver." : "Ready · up to 8 candidates considered · up to 3 full tunnel checks."));
	}

	public async Task<DomainResolverRunResult> RunAsync()
	{
		if (CurrentNode == null)
		{
			throw new InvalidOperationException("Select a node before finding a working domain.");
		}
		if (SelectedTarget == null)
		{
			throw new InvalidOperationException("This node has no supported hostname field.");
		}
		_runCts?.Dispose();
		_runCts = new CancellationTokenSource();
		IsTesting = true;
		Results.Clear();
		StatusText = "Testing " + SelectedTarget.DisplayName + " with bounded candidates. The node is not changed until Use is selected.";
		try
		{
			DomainResolverRunResult domainResolverRunResult = await DomainCandidateResolverManager.Instance.RunAsync(CurrentNode, SelectedTarget, ManualCandidate, _runCts.Token);
			Results.ReplaceRange(domainResolverRunResult.Results);
			StatusText = domainResolverRunResult.Summary;
			return domainResolverRunResult;
		}
		finally
		{
			IsTesting = false;
		}
	}

	public void Cancel()
	{
		_runCts?.Cancel();
	}

	public async Task ApplySelectedAsync()
	{
		if (CurrentNode == null || SelectedTarget == null || SelectedResult == null)
		{
			throw new InvalidOperationException("Select a verified PASS result first.");
		}
		if (SelectedResult.Status != DomainCandidateStatus.Pass || !SelectedResult.FullVerified)
		{
			throw new InvalidOperationException("Only a fully verified PASS result can be applied.");
		}
		DomainCandidateField field = SelectedTarget.Field;
		CurrentNode = await DomainCandidateResolverManager.Instance.ApplyCandidateAsync(CurrentNode, SelectedTarget, SelectedResult);
		RefreshTargets(field);
		RefreshCapabilities();
		StatusText = $"Applied {SelectedResult.Candidate} to {SelectedTarget?.DisplayName}.";
	}

	private void RefreshTargets(DomainCandidateField? selectField = null)
	{
		List<DomainResolverTarget> list = ((CurrentNode == null) ? new List<DomainResolverTarget>() : DomainCandidateResolverManager.Instance.GetTargets(CurrentNode).ToList());
		Targets.ReplaceRange(list);
		SelectedTarget = (selectField.HasValue ? (list.FirstOrDefault((DomainResolverTarget x) => x.Field == selectField.Value) ?? list.FirstOrDefault()) : list.FirstOrDefault());
	}

	private void RefreshCapabilities()
	{
		Capabilities.ReplaceRange(DomainCandidateResolverManager.Instance.GetCapabilitySummary(CurrentNode));
	}
}
