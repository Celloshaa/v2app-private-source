using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;
using ServiceLib.Services;

namespace ServiceLib.ViewModels;

public class RoutingRuleSettingViewModel : MyReactiveObject, ICloseable
{
	private List<RulesItem> _rules;

	[CompilerGenerated]
	private RoutingItem _003CSelectedRouting_003Ek__BackingField;

	[CompilerGenerated]
	private RulesItemModel _003CSelectedSource_003Ek__BackingField;

	public Interaction<string, bool> ShowYesNoInteraction { get; } = new Interaction<string, bool>();

	public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new Interaction<string, RxVoid>();

	public Interaction<RxVoid, string?> ReadTextFromClipboardInteraction { get; } = new Interaction<RxVoid, string>();

	public Interaction<RxVoid, string?> BrowseRulesFileInteraction { get; } = new Interaction<RxVoid, string>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public RoutingItem SelectedRouting
	{
		get
		{
			return _003CSelectedRouting_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedRouting_003Ek__BackingField, value, "SelectedRouting");
		}
	}

	public BulkObservableCollection<RulesItemModel> RulesItems { get; } = new BulkObservableCollection<RulesItemModel>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public RulesItemModel SelectedSource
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

	public IList<RulesItemModel> SelectedSources { get; set; }

	public ReactiveCommand<RxVoid, RxVoid> RuleAddCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ImportRulesFromFileCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ImportRulesFromClipboardCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ImportRulesFromUrlCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RuleRemoveCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RuleExportSelectedCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public RoutingRuleSettingViewModel(RoutingItem routingItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		IObservable<bool> canExecute = this.WhenAnyValue((RoutingRuleSettingViewModel x) => x.SelectedSource, (RulesItemModel selectedSource) => selectedSource != null && !selectedSource.OutboundTag.IsNullOrEmpty());
		RuleAddCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RuleEditAsync(blNew: true);
		});
		ImportRulesFromFileCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ImportRulesFromFileAsync(await BrowseRulesFileInteraction.HandleSafe(RxVoid.Default, null, ".ctor", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingRuleSettingViewModel.cs", 51));
		});
		ImportRulesFromClipboardCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ImportRulesFromClipboardAsync(null);
		});
		ImportRulesFromUrlCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ImportRulesFromUrl();
		});
		RuleRemoveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RuleRemoveAsync();
		}, canExecute);
		RuleExportSelectedCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RuleExportSelectedAsync();
		}, canExecute);
		MoveTopCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveRule(EMove.Top);
		}, canExecute);
		MoveUpCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveRule(EMove.Up);
		}, canExecute);
		MoveDownCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveRule(EMove.Down);
		}, canExecute);
		MoveBottomCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveRule(EMove.Bottom);
		}, canExecute);
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveRoutingAsync();
		});
		SelectedSource = new RulesItemModel();
		SelectedRouting = routingItem;
		_rules = (routingItem.Id.IsNullOrEmpty() ? new List<RulesItem>() : JsonUtils.Deserialize<List<RulesItem>>(SelectedRouting.RuleSet));
		RefreshRulesItems();
	}

	public void RefreshRulesItems()
	{
		List<RulesItemModel> list = new List<RulesItemModel>();
		foreach (RulesItem rule in _rules)
		{
			RulesItemModel item = new RulesItemModel
			{
				Id = rule.Id,
				RuleTypeName = rule.RuleType?.ToString(),
				OutboundTag = rule.OutboundTag,
				Port = rule.Port,
				Network = rule.Network,
				Protocols = Utils.List2String(rule.Protocol),
				InboundTags = Utils.List2String(rule.InboundTag),
				Domains = Utils.List2String((rule.Domain ?? new List<string>()).Concat(rule.Ip ?? new List<string>()).ToList().Concat(rule.Process ?? new List<string>())
					.ToList()),
				Enabled = rule.Enabled,
				Remarks = rule.Remarks
			};
			list.Add(item);
		}
		RulesItems.ReplaceRange(list);
	}

	public async Task RuleEditAsync(bool blNew)
	{
		RulesItem item;
		if (blNew)
		{
			item = new RulesItem();
		}
		else
		{
			item = _rules.FirstOrDefault((RulesItem t) => t.Id == SelectedSource?.Id);
			if (item == null)
			{
				return;
			}
		}
		RoutingRuleDetailsViewModel vm = new RoutingRuleDetailsViewModel(item);
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			if (blNew)
			{
				_rules.Insert(0, item);
			}
			RefreshRulesItems();
		}
	}

	public async Task RuleRemoveAsync()
	{
		if (SelectedSource == null || SelectedSource.OutboundTag.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectRules);
		}
		else
		{
			if (!(await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "RuleRemoveAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingRuleSettingViewModel.cs", 157)))
			{
				return;
			}
			foreach (RulesItemModel it in SelectedSources ?? new List<RulesItemModel>(1) { SelectedSource })
			{
				RulesItem rulesItem = _rules.FirstOrDefault((RulesItem t) => t.Id == it?.Id);
				if (rulesItem != null)
				{
					_rules.Remove(rulesItem);
				}
			}
			RefreshRulesItems();
		}
	}

	public async Task RuleExportSelectedAsync()
	{
		if (SelectedSource == null || SelectedSource.OutboundTag.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectRules);
			return;
		}
		List<RulesItem> list = new List<RulesItem>();
		IList<RulesItemModel> source = SelectedSources ?? new List<RulesItemModel>(1) { SelectedSource };
		foreach (RulesItem it in _rules)
		{
			if (source.Any((RulesItemModel t) => t.Id == it?.Id))
			{
				RulesItem rulesItem = JsonUtils.DeepCopy(it);
				rulesItem.Id = null;
				list.Add(rulesItem ?? new RulesItem());
			}
		}
		if (list.Count > 0)
		{
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true,
				DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
				PropertyNamingPolicy = JsonNamingPolicy.CamelCase
			};
			await SetClipboardDataInteraction.HandleSafe(JsonUtils.Serialize(list, options), default(RxVoid), "RuleExportSelectedAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingRuleSettingViewModel.cs", 200);
		}
	}

	public async Task MoveRule(EMove eMove)
	{
		if (SelectedSource == null || SelectedSource.OutboundTag.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectRules);
			return;
		}
		RulesItem rulesItem = _rules.FirstOrDefault((RulesItem t) => t.Id == SelectedSource?.Id);
		if (rulesItem != null)
		{
			int index = _rules.IndexOf(rulesItem);
			if (await ConfigHandler.MoveRoutingRule(_rules, index, eMove) == 0)
			{
				RefreshRulesItems();
			}
		}
	}

	private async Task SaveRoutingAsync()
	{
		if (SelectedRouting.Remarks.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseFillRemarks);
			return;
		}
		RoutingItem selectedRouting = SelectedRouting;
		foreach (RulesItem rule in _rules)
		{
			rule.Id = Utils.GetGuid(full: false);
		}
		selectedRouting.RuleNum = _rules.Count;
		selectedRouting.RuleSet = JsonUtils.Serialize(_rules, indented: false);
		if (await ConfigHandler.SaveRoutingItem(MyReactiveObject._config, selectedRouting) == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	public async Task ImportRulesFromFileAsync(string fileName)
	{
		if (!fileName.IsNullOrEmpty())
		{
			string text = EmbedUtils.LoadResource(fileName);
			if (!text.IsNullOrEmpty() && await AddBatchRoutingRulesAsync(SelectedRouting, text) == 0)
			{
				RefreshRulesItems();
				NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			}
		}
	}

	public async Task ImportRulesFromClipboardAsync(string? clipboardData)
	{
		string clipboardData2 = clipboardData;
		if (clipboardData == null)
		{
			string text = await ReadTextFromClipboardInteraction.HandleSafe(RxVoid.Default, null, "ImportRulesFromClipboardAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingRuleSettingViewModel.cs", 278);
			if (text.IsNullOrEmpty())
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
				return;
			}
			clipboardData2 = text;
		}
		if (await AddBatchRoutingRulesAsync(SelectedRouting, clipboardData2) == 0)
		{
			RefreshRulesItems();
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		}
	}

	private async Task ImportRulesFromUrl()
	{
		string url = SelectedRouting.Url;
		if (url.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.MsgNeedUrl);
			return;
		}
		string clipboardData = await new DownloadService().TryDownloadString(url, blProxy: true, "");
		if (await AddBatchRoutingRulesAsync(SelectedRouting, clipboardData) == 0)
		{
			RefreshRulesItems();
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		}
	}

	private async Task<int> AddBatchRoutingRulesAsync(RoutingItem routingItem, string? clipboardData)
	{
		bool blReplace = false;
		if (!(await ShowYesNoInteraction.HandleSafe(ResUI.AddBatchRoutingRulesYesNo, defaultValue: false, "AddBatchRoutingRulesAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingRuleSettingViewModel.cs", 316)))
		{
			blReplace = true;
		}
		if (clipboardData.IsNullOrEmpty())
		{
			return -1;
		}
		List<RulesItem> list = JsonUtils.Deserialize<List<RulesItem>>(clipboardData);
		if (list == null)
		{
			return -1;
		}
		foreach (RulesItem item in list)
		{
			item.Id = Utils.GetGuid(full: false);
		}
		if (blReplace)
		{
			_rules = list;
		}
		else
		{
			_rules.AddRange(list);
		}
		return 0;
	}
}
