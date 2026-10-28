using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class RoutingRuleDetailsViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private RulesItem _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDomain_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CIP_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CProcess_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CRuleType_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoSort_003Ek__BackingField;

	[CompilerGenerated]
	private string _003COutboundTag_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRemarks_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CPort_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CNetwork_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnabled_003Ek__BackingField;

	public IList<string> ProtocolItems { get; set; }

	public IList<string> InboundTagItems { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public RulesItem SelectedSource
	{
		get
		{
			return _003CSelectedSource_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSource_003Ek__BackingField, value, "SelectedSource");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Domain
	{
		get
		{
			return _003CDomain_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomain_003Ek__BackingField, value, "Domain");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string IP
	{
		get
		{
			return _003CIP_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIP_003Ek__BackingField, value, "IP");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Process
	{
		get
		{
			return _003CProcess_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CProcess_003Ek__BackingField, value, "Process");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? RuleType
	{
		get
		{
			return _003CRuleType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRuleType_003Ek__BackingField, value, "RuleType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoSort
	{
		get
		{
			return _003CAutoSort_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoSort_003Ek__BackingField, value, "AutoSort");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string OutboundTag
	{
		get
		{
			return _003COutboundTag_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003COutboundTag_003Ek__BackingField, value, "OutboundTag");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Remarks
	{
		get
		{
			return _003CRemarks_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRemarks_003Ek__BackingField, value, "Remarks");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Port
	{
		get
		{
			return _003CPort_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPort_003Ek__BackingField, value, "Port");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Network
	{
		get
		{
			return _003CNetwork_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNetwork_003Ek__BackingField, value, "Network");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Enabled
	{
		get
		{
			return _003CEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnabled_003Ek__BackingField, value, "Enabled");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SelectProfileCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public RoutingRuleDetailsViewModel(RulesItem rulesItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SelectProfileCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SelectProfileAsync();
		});
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveRulesAsync();
		});
		if (rulesItem.Id.IsNullOrEmpty())
		{
			rulesItem.Id = Utils.GetGuid(full: false);
			rulesItem.OutboundTag = "proxy";
			rulesItem.Enabled = true;
			SelectedSource = rulesItem;
		}
		else
		{
			SelectedSource = rulesItem;
		}
		Domain = Utils.List2String(SelectedSource.Domain, wrap: true);
		IP = Utils.List2String(SelectedSource.Ip, wrap: true);
		Process = Utils.List2String(SelectedSource.Process, wrap: true);
		RuleType = SelectedSource.RuleType?.ToString();
		OutboundTag = SelectedSource.OutboundTag;
		Remarks = SelectedSource.Remarks;
		Port = SelectedSource.Port;
		Network = SelectedSource.Network;
		Enabled = SelectedSource.Enabled;
	}

	private async Task SaveRulesAsync()
	{
		Domain = Utils.Convert2Comma(Domain);
		IP = Utils.Convert2Comma(IP);
		Process = Utils.ParseProcess(Process);
		if (AutoSort)
		{
			SelectedSource.Domain = Utils.String2ListSorted(Domain);
			SelectedSource.Ip = Utils.String2ListSorted(IP);
			SelectedSource.Process = Utils.String2ListSorted(Process);
		}
		else
		{
			SelectedSource.Domain = Utils.String2List(Domain);
			SelectedSource.Ip = Utils.String2List(IP);
			SelectedSource.Process = Utils.String2List(Process);
		}
		SelectedSource.Protocol = ProtocolItems?.ToList();
		SelectedSource.InboundTag = InboundTagItems?.ToList();
		SelectedSource.RuleType = (RuleType.IsNullOrEmpty() ? ((ERuleType?)null) : new ERuleType?(Enum.Parse<ERuleType>(RuleType)));
		SelectedSource.OutboundTag = OutboundTag;
		SelectedSource.Remarks = Remarks;
		SelectedSource.Port = Port;
		SelectedSource.Network = Network;
		SelectedSource.Enabled = Enabled;
		List<string>? domain = SelectedSource.Domain;
		int num;
		if (domain == null || domain.Count <= 0)
		{
			List<string>? ip = SelectedSource.Ip;
			if (ip == null || ip.Count <= 0)
			{
				List<string>? protocol = SelectedSource.Protocol;
				if (protocol == null || protocol.Count <= 0)
				{
					List<string>? process = SelectedSource.Process;
					if ((process == null || process.Count <= 0) && !SelectedSource.Port.IsNotEmpty())
					{
						num = (SelectedSource.Network.IsNotEmpty() ? 1 : 0);
						goto IL_022c;
					}
				}
			}
		}
		num = 1;
		goto IL_022c;
		IL_022c:
		if (num == 0)
		{
			NoticeManager.Instance.Enqueue(string.Format(ResUI.RoutingRuleDetailRequiredTips, "Network/Port/Protocol/Domain/IP/Process"));
			return;
		}
		this.RequestClose?.Invoke(this, EventArgs.Empty);
		await Task.CompletedTask;
	}

	private async Task SelectProfileAsync()
	{
		ProfilesSelectViewModel profileSelectViewModel = new ProfilesSelectViewModel();
		profileSelectViewModel.SetConfigTypeFilter(new global::_003C_003Ez__ReadOnlySingleElementList<EConfigType>(EConfigType.Custom), exclude: true);
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(profileSelectViewModel))
		{
			ProfileItem profileItem = await profileSelectViewModel.GetProfileItem();
			if (profileItem != null)
			{
				OutboundTag = profileItem.Remarks;
			}
		}
	}
}
