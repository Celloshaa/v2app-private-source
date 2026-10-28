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
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Helper;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class SubEditViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private SubItem _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCustomCoreType_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CPrevProfile_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CNextProfile_003Ek__BackingField;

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

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomCoreType
	{
		get
		{
			return _003CCustomCoreType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCustomCoreType_003Ek__BackingField, value, "CustomCoreType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string PrevProfile
	{
		get
		{
			return _003CPrevProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPrevProfile_003Ek__BackingField, value, "PrevProfile");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string NextProfile
	{
		get
		{
			return _003CNextProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNextProfile_003Ek__BackingField, value, "NextProfile");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SelectPrevProfileCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SelectNextProfileCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public SubEditViewModel(SubItem subItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SelectPrevProfileCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			ProfileItem profileItem = await SelectProfileAsync();
			if (profileItem != null)
			{
				PrevProfile = profileItem.Remarks;
			}
		});
		SelectNextProfileCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			ProfileItem profileItem = await SelectProfileAsync();
			if (profileItem != null)
			{
				NextProfile = profileItem.Remarks;
			}
		});
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveSubAsync();
		});
		SelectedSource = (subItem.Id.IsNullOrEmpty() ? subItem : JsonUtils.DeepCopy(subItem));
		CustomCoreType = SelectedSource.CustomCoreType?.ToString() ?? string.Empty;
		PrevProfile = SelectedSource.PrevProfile;
		NextProfile = SelectedSource.NextProfile;
	}

	private async Task SaveSubAsync()
	{
		if (SelectedSource.Remarks.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseFillRemarks);
			return;
		}
		string url = SelectedSource.Url;
		if (url.IsNotEmpty())
		{
			Uri uri = Utils.TryUri(url);
			if (uri == null)
			{
				NoticeManager.Instance.Enqueue(ResUI.InvalidUrlTip);
				return;
			}
			if (url.StartsWith("http://") && !Utils.IsPrivateNetwork(uri.IdnHost))
			{
				NoticeManager.Instance.Enqueue(ResUI.InsecureUrlProtocol);
			}
		}
		if (!HttpRequestHeadersHelper.TryParse(SelectedSource.RequestHeaders, out Dictionary<string, string> _))
		{
			NoticeManager.Instance.Enqueue(ResUI.SubRequestHeadersInvalid);
			return;
		}
		SelectedSource.CustomCoreType = (Enum.TryParse<ECoreType>(CustomCoreType, out var result) ? new ECoreType?(result) : ((ECoreType?)null));
		SelectedSource.PrevProfile = PrevProfile;
		SelectedSource.NextProfile = NextProfile;
		if (await ConfigHandler.AddSubItem(MyReactiveObject._config, SelectedSource) == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	private async Task<ProfileItem?> SelectProfileAsync()
	{
		ProfilesSelectViewModel profileSelectViewModel = new ProfilesSelectViewModel();
		profileSelectViewModel.SetConfigTypeFilter(new global::_003C_003Ez__ReadOnlySingleElementList<EConfigType>(EConfigType.Custom), exclude: true);
		if (!(await AppManager.Instance.WindowDialog.ShowDialogAsync(profileSelectViewModel)))
		{
			return null;
		}
		return await profileSelectViewModel.GetProfileItem();
	}
}
