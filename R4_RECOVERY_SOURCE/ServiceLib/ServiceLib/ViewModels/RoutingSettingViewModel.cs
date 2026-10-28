using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class RoutingSettingViewModel : MyReactiveObject
{
	[CompilerGenerated]
	private RoutingItemModel _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDomainStrategy_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDomainStrategy4Singbox_003Ek__BackingField;

	public Interaction<string, bool> ShowYesNoInteraction { get; } = new Interaction<string, bool>();

	public BulkObservableCollection<RoutingItemModel> RoutingItems { get; } = new BulkObservableCollection<RoutingItemModel>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public RoutingItemModel SelectedSource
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

	public IList<RoutingItemModel> SelectedSources { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainStrategy
	{
		get
		{
			return _003CDomainStrategy_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainStrategy_003Ek__BackingField, value, "DomainStrategy");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainStrategy4Singbox
	{
		get
		{
			return _003CDomainStrategy4Singbox_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainStrategy4Singbox_003Ek__BackingField, value, "DomainStrategy4Singbox");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> RoutingAdvancedAddCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RoutingAdvancedRemoveCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RoutingAdvancedSetDefaultCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RoutingAdvancedImportRulesCmd { get; }

	public bool IsModified { get; set; }

	public RoutingSettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		IObservable<bool> canExecute = this.WhenAnyValue((RoutingSettingViewModel x) => x.SelectedSource, (RoutingItemModel selectedSource) => selectedSource != null && !selectedSource.Remarks.IsNullOrEmpty());
		RoutingAdvancedAddCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RoutingAdvancedEditAsync(blNew: true);
		});
		RoutingAdvancedRemoveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RoutingAdvancedRemoveAsync();
		}, canExecute);
		RoutingAdvancedSetDefaultCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RoutingAdvancedSetDefault();
		}, canExecute);
		RoutingAdvancedImportRulesCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RoutingAdvancedImportRules();
		});
		Init();
		this.WhenAnyValue((RoutingSettingViewModel x) => x.DomainStrategy, (RoutingSettingViewModel x) => x.DomainStrategy4Singbox).Skip(1).DistinctUntilChanged()
			.SubscribeAsync(async delegate
			{
				IsModified = true;
				await SaveSettingsAsync();
			});
	}

	private async Task Init()
	{
		SelectedSource = new RoutingItemModel();
		DomainStrategy = MyReactiveObject._config.RoutingBasicItem.DomainStrategy;
		DomainStrategy4Singbox = MyReactiveObject._config.RoutingBasicItem.DomainStrategy4Singbox;
		await ConfigHandler.InitBuiltinRouting(MyReactiveObject._config);
		await RefreshRoutingItems();
	}

	public async Task RefreshRoutingItems()
	{
		List<RoutingItemModel> models = new List<RoutingItemModel>();
		foreach (RoutingItem item2 in await AppManager.Instance.RoutingItems())
		{
			RoutingItemModel item = new RoutingItemModel
			{
				IsActive = item2.IsActive,
				RuleNum = item2.RuleNum,
				Id = item2.Id,
				Remarks = item2.Remarks,
				Url = item2.Url,
				CustomIcon = item2.CustomIcon,
				CustomRulesetPath4Singbox = item2.CustomRulesetPath4Singbox,
				Sort = item2.Sort
			};
			models.Add(item);
		}
		RoutingItems.ReplaceRange(models);
	}

	public async Task SaveSettingsAsync()
	{
		MyReactiveObject._config.RoutingBasicItem.DomainStrategy = DomainStrategy;
		MyReactiveObject._config.RoutingBasicItem.DomainStrategy4Singbox = DomainStrategy4Singbox;
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
	}

	public async Task RoutingAdvancedEditAsync(bool blNew)
	{
		RoutingItem routingItem;
		if (blNew)
		{
			routingItem = new RoutingItem();
		}
		else
		{
			routingItem = await AppManager.Instance.GetRoutingItem(SelectedSource?.Id);
			if (routingItem == null)
			{
				return;
			}
		}
		RoutingRuleSettingViewModel vm = new RoutingRuleSettingViewModel(routingItem);
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await RefreshRoutingItems();
			IsModified = true;
		}
	}

	public async Task RoutingAdvancedRemoveAsync()
	{
		if (SelectedSource == null || SelectedSource.Remarks.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectRules);
		}
		else
		{
			if (!(await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "RoutingAdvancedRemoveAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/RoutingSettingViewModel.cs", 149)))
			{
				return;
			}
			foreach (RoutingItemModel item in SelectedSources ?? new List<RoutingItemModel>(1) { SelectedSource })
			{
				RoutingItem routingItem = await AppManager.Instance.GetRoutingItem(item?.Id);
				if (routingItem != null)
				{
					await ConfigHandler.RemoveRoutingItem(routingItem);
				}
			}
			await RefreshRoutingItems();
			IsModified = true;
		}
	}

	public async Task RoutingAdvancedSetDefault()
	{
		RoutingItem routingItem = await AppManager.Instance.GetRoutingItem(SelectedSource?.Id);
		if (routingItem == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectRules);
		}
		else if (await ConfigHandler.SetDefaultRouting(MyReactiveObject._config, routingItem) == 0)
		{
			await RefreshRoutingItems();
			IsModified = true;
		}
	}

	private async Task RoutingAdvancedImportRules()
	{
		if (await ConfigHandler.InitRouting(MyReactiveObject._config, blImportAdvancedRules: true) == 0)
		{
			await RefreshRoutingItems();
			IsModified = true;
		}
	}
}
