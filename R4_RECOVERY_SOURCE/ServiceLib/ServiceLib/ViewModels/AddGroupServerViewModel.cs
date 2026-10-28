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
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class AddGroupServerViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private ProfileItem _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private ProfileItem _003CSelectedChild_003Ek__BackingField;

	[CompilerGenerated]
	private IList<ProfileItem> _003CSelectedChildren_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CCoreType_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CPolicyGroupType_003Ek__BackingField;

	[CompilerGenerated]
	private SubItem? _003CSelectedSubItem_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CFilter_003Ek__BackingField;

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ProfileItem SelectedSource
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
	public ProfileItem SelectedChild
	{
		get
		{
			return _003CSelectedChild_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedChild_003Ek__BackingField, value, "SelectedChild");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public IList<ProfileItem> SelectedChildren
	{
		get
		{
			return _003CSelectedChildren_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedChildren_003Ek__BackingField, value, "SelectedChildren");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? CoreType
	{
		get
		{
			return _003CCoreType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType_003Ek__BackingField, value, "CoreType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? PolicyGroupType
	{
		get
		{
			return _003CPolicyGroupType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPolicyGroupType_003Ek__BackingField, value, "PolicyGroupType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public SubItem? SelectedSubItem
	{
		get
		{
			return _003CSelectedSubItem_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSubItem_003Ek__BackingField, value, "SelectedSubItem");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Filter
	{
		get
		{
			return _003CFilter_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFilter_003Ek__BackingField, value, "Filter");
		}
	}

	public BulkObservableCollection<SubItem> SubItems { get; } = new BulkObservableCollection<SubItem>();

	public BulkObservableCollection<ProfileItem> ChildItemsObs { get; } = new BulkObservableCollection<ProfileItem>();

	public BulkObservableCollection<ProfileItem> AllProfilePreviewItemsObs { get; } = new BulkObservableCollection<ProfileItem>();

	public ReactiveCommand<RxVoid, RxVoid> AddCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RemoveCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public AddGroupServerViewModel(ProfileItem profileItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		IObservable<bool> canExecute = this.WhenAnyValue((AddGroupServerViewModel x) => x.SelectedChild, (ProfileItem selectedChild) => selectedChild != null && !selectedChild.Remarks.IsNullOrEmpty());
		AddCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await AddChildAsync();
		});
		RemoveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ChildRemoveAsync();
		}, canExecute);
		MoveTopCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Top);
		}, canExecute);
		MoveUpCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Up);
		}, canExecute);
		MoveDownCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Down);
		}, canExecute);
		MoveBottomCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await MoveServer(EMove.Bottom);
		}, canExecute);
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveServerAsync();
		});
		SelectedSource = (profileItem.IndexId.IsNullOrEmpty() ? profileItem : JsonUtils.DeepCopy(profileItem));
		CoreType = (SelectedSource?.CoreType ?? ECoreType.Xray).ToString();
		Init();
	}

	public async Task Init()
	{
		ProtocolExtraItem protocolExtra = SelectedSource.GetProtocolExtra();
		PolicyGroupType = (protocolExtra?.MultipleLoad).GetValueOrDefault() switch
		{
			EMultipleLoad.LeastPing => ResUI.TbLeastPing, 
			EMultipleLoad.Fallback => ResUI.TbFallback, 
			EMultipleLoad.Random => ResUI.TbRandom, 
			EMultipleLoad.RoundRobin => ResUI.TbRoundRobin, 
			EMultipleLoad.LeastLoad => ResUI.TbLeastLoad, 
			_ => ResUI.TbLeastPing, 
		};
		List<SubItem> list = await AppManager.Instance.SubItems();
		list.Add(new SubItem());
		SubItems.AddRange(list);
		SelectedSubItem = SubItems.FirstOrDefault((SubItem s) => s.Id == protocolExtra?.SubChildItems);
		Filter = protocolExtra?.Filter;
		List<string> indexIds = Utils.String2List(protocolExtra?.ChildItems) ?? new List<string>();
		List<ProfileItem> collection = await AppManager.Instance.GetProfileItemsOrderedByIndexIds(indexIds);
		ChildItemsObs.AddRange(collection);
	}

	public async Task AddChildAsync()
	{
		ProfilesSelectViewModel profileSelectViewModel = new ProfilesSelectViewModel();
		profileSelectViewModel.SetConfigTypeFilter(new global::_003C_003Ez__ReadOnlySingleElementList<EConfigType>(EConfigType.Custom), exclude: true);
		profileSelectViewModel.MultiSelect = true;
		if (await AppManager.Instance.WindowDialog.ShowDialogAsync(profileSelectViewModel))
		{
			List<ProfileItem> collection = (await profileSelectViewModel.GetProfileItems()) ?? new List<ProfileItem>();
			ChildItemsObs.AddRange(collection);
		}
	}

	public async Task ChildRemoveAsync()
	{
		if (SelectedChild == null || SelectedChild.IndexId.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return;
		}
		foreach (ProfileItem item in SelectedChildren ?? new List<ProfileItem>(1) { SelectedChild })
		{
			if (item != null)
			{
				ChildItemsObs.Remove(item);
			}
		}
		await Task.CompletedTask;
	}

	public async Task MoveServer(EMove eMove)
	{
		if (SelectedChild == null || SelectedChild.IndexId.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return;
		}
		int num = ChildItemsObs.IndexOf(SelectedChild);
		if (num < 0)
		{
			return;
		}
		ProfileItem item = JsonUtils.DeepCopy(SelectedChild);
		checked
		{
			switch (eMove)
			{
			case EMove.Top:
				if (num == 0)
				{
					return;
				}
				ChildItemsObs.RemoveAt(num);
				ChildItemsObs.Insert(0, item);
				break;
			case EMove.Up:
				if (num == 0)
				{
					return;
				}
				ChildItemsObs.RemoveAt(num);
				ChildItemsObs.Insert(num - 1, item);
				break;
			case EMove.Down:
				if (num == ChildItemsObs.Count - 1)
				{
					return;
				}
				ChildItemsObs.RemoveAt(num);
				ChildItemsObs.Insert(num + 1, item);
				break;
			case EMove.Bottom:
				if (num == ChildItemsObs.Count - 1)
				{
					return;
				}
				ChildItemsObs.RemoveAt(num);
				ChildItemsObs.Add(item);
				break;
			}
			await Task.CompletedTask;
		}
	}

	private ProtocolExtraItem GetUpdatedProtocolExtra()
	{
		ProtocolExtraItem obj = SelectedSource.GetProtocolExtra()with
		{
			ChildItems = Utils.List2String((from s in ChildItemsObs
				where !s.IndexId.IsNullOrEmpty()
				select s.IndexId).ToList())
		};
		string policyGroupType = PolicyGroupType;
		EMultipleLoad value = ((!(policyGroupType == ResUI.TbLeastPing)) ? ((policyGroupType == ResUI.TbFallback) ? EMultipleLoad.Fallback : ((policyGroupType == ResUI.TbRandom) ? EMultipleLoad.Random : ((policyGroupType == ResUI.TbRoundRobin) ? EMultipleLoad.RoundRobin : ((policyGroupType == ResUI.TbLeastLoad) ? EMultipleLoad.LeastLoad : EMultipleLoad.LeastPing)))) : EMultipleLoad.LeastPing);
		obj.MultipleLoad = value;
		obj.SubChildItems = SelectedSubItem?.Id;
		obj.Filter = Filter;
		return obj;
	}

	public async Task UpdatePreviewList()
	{
		BulkObservableCollection<ProfileItem> allProfilePreviewItemsObs = AllProfilePreviewItemsObs;
		allProfilePreviewItemsObs.ReplaceRange(await GroupProfileManager.GetChildProfileItemsByProtocolExtra(GetUpdatedProtocolExtra()));
	}

	private async Task SaveServerAsync()
	{
		if (SelectedSource.Remarks.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseFillRemarks);
			return;
		}
		if (ChildItemsObs.Count == 0 && (SelectedSubItem?.Id.IsNullOrEmpty() ?? false))
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseAddAtLeastOneServer);
			return;
		}
		SelectedSource.CoreType = (CoreType.IsNullOrEmpty() ? ECoreType.Xray : Enum.Parse<ECoreType>(CoreType));
		bool flag;
		switch (SelectedSource.CoreType)
		{
		case ECoreType.Xray:
		case ECoreType.sing_box:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = !flag;
		if (!flag2)
		{
			EConfigType configType = SelectedSource.ConfigType;
			bool flag3 = (uint)(configType - 101) <= 1u;
			flag2 = !flag3;
		}
		if (!flag2)
		{
			ProtocolExtraItem updatedProtocolExtra = GetUpdatedProtocolExtra();
			SelectedSource.SetProtocolExtra(updatedProtocolExtra);
			if (await ConfigHandler.AddServerCommon(MyReactiveObject._config, SelectedSource) == 0)
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
				this.RequestClose?.Invoke(this, EventArgs.Empty);
			}
			else
			{
				NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
			}
		}
	}
}
