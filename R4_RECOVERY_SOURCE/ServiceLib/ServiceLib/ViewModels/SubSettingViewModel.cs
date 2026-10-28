using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class SubSettingViewModel : MyReactiveObject
{
	[CompilerGenerated]
	private SubItem _003CSelectedSource_003Ek__BackingField;

	public Interaction<string, bool> ShowYesNoInteraction { get; } = new Interaction<string, bool>();

	public Interaction<string, RxVoid> ShareSubInteraction { get; } = new Interaction<string, RxVoid>();

	public BulkObservableCollection<SubItem> SubItems { get; } = new BulkObservableCollection<SubItem>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public SubItem SelectedSource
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

	public IList<SubItem> SelectedSources { get; set; }

	public ReactiveCommand<RxVoid, RxVoid> SubAddCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubDeleteCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubEditCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SubShareCmd { get; }

	public bool IsModified { get; set; }

	public SubSettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		IObservable<bool> canExecute = this.WhenAnyValue((SubSettingViewModel x) => x.SelectedSource, (SubItem selectedSource) => selectedSource != null && !selectedSource.Id.IsNullOrEmpty());
		SubAddCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditSubAsync(blNew: true);
		});
		SubDeleteCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await DeleteSubAsync();
		}, canExecute);
		SubEditCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditSubAsync(blNew: false);
		}, canExecute);
		SubShareCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ShareSubInteraction.HandleSafe(SelectedSource?.Url, default(RxVoid), ".ctor", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/SubSettingViewModel.cs", 43);
		}, canExecute);
		Init();
	}

	private async Task Init()
	{
		SelectedSource = new SubItem();
		await RefreshSubItems();
	}

	public async Task RefreshSubItems()
	{
		BulkObservableCollection<SubItem> subItems = SubItems;
		subItems.ReplaceRange(await AppManager.Instance.SubItems());
	}

	public async Task EditSubAsync(bool blNew)
	{
		SubItem subItem;
		if (blNew)
		{
			subItem = new SubItem();
		}
		else
		{
			subItem = await AppManager.Instance.GetSubItem(SelectedSource?.Id);
			if (subItem == null)
			{
				return;
			}
		}
		SubEditViewModel vm = new SubEditViewModel(subItem);
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(vm))
		{
			await RefreshSubItems();
			IsModified = true;
		}
	}

	private async Task DeleteSubAsync()
	{
		if (!(await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer, defaultValue: false, "DeleteSubAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/SubSettingViewModel.cs", 86)))
		{
			return;
		}
		foreach (SubItem item in SelectedSources ?? new List<SubItem>(1) { SelectedSource })
		{
			await ConfigHandler.DeleteSubItem(MyReactiveObject._config, item.Id);
		}
		await RefreshSubItems();
		NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		IsModified = true;
	}
}
