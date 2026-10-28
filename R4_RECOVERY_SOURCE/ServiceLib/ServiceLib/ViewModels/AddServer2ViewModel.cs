using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.IO;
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

public class AddServer2ViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private ProfileItem _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CCoreType_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CIsSingboxEndpoint_003Ek__BackingField;

	public Interaction<RxVoid, string?> BrowseConfigFileInteraction { get; } = new Interaction<RxVoid, string>();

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
	public bool IsSingboxEndpoint
	{
		get
		{
			return _003CIsSingboxEndpoint_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIsSingboxEndpoint_003Ek__BackingField, value, "IsSingboxEndpoint");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> BrowseServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> EditServerCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveServerCmd { get; }

	public bool IsModified { get; set; }

	public event EventHandler? RequestClose;

	public AddServer2ViewModel(ProfileItem profileItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		BrowseServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			string text2 = await BrowseConfigFileInteraction.HandleSafe(RxVoid.Default, null, ".ctor", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/AddServer2ViewModel.cs", 29);
			if (!text2.IsNullOrEmpty())
			{
				await BrowseServer(text2);
			}
		});
		EditServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await EditServer();
		});
		SaveServerCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveServerAsync();
		});
		SelectedSource = (profileItem.IndexId.IsNullOrEmpty() ? profileItem : JsonUtils.DeepCopy(profileItem));
		string text = SelectedSource?.CoreType?.ToString();
		CoreType = (text.IsNullOrEmpty() ? Global.CoreTypes.FirstOrDefault() : text);
		IsSingboxEndpoint = SelectedSource?.GetProtocolExtra()?.IsSingboxEndpoint == true;
	}

	private async Task SaveServerAsync()
	{
		if (SelectedSource.Remarks.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseFillRemarks);
			return;
		}
		if (SelectedSource.Address.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.FillServerAddressCustom);
			return;
		}
		SelectedSource.CoreType = (CoreType.IsNullOrEmpty() ? ((ECoreType?)null) : new ECoreType?(Enum.Parse<ECoreType>(CoreType)));
		ProfileItem selectedSource = SelectedSource;
		ProtocolExtraItem obj = SelectedSource?.GetProtocolExtra();
		selectedSource.SetProtocolExtra(obj with
		{
			IsSingboxEndpoint = (IsSingboxEndpoint ? new bool?(true) : ((bool?)null))
		});
		if (await ConfigHandler.EditCustomServer(MyReactiveObject._config, SelectedSource) == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	public async Task BrowseServer(string fileName)
	{
		if (fileName.IsNullOrEmpty())
		{
			return;
		}
		ProfileItem item = await AppManager.Instance.GetProfileItem(SelectedSource.IndexId);
		if (item == null)
		{
			item = SelectedSource;
		}
		item.Address = fileName;
		if (((item.ConfigType != EConfigType.Outbound) ? (await ConfigHandler.AddCustomServer(MyReactiveObject._config, item, blDelete: false)) : (await ConfigHandler.AddCustomOutboundServer(MyReactiveObject._config, item, blDelete: false))) == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.SuccessfullyImportedCustomServer);
			if (item.IndexId.IsNotEmpty())
			{
				SelectedSource = JsonUtils.DeepCopy(item);
			}
			IsModified = true;
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.FailedImportedCustomServer);
		}
	}

	private async Task EditServer()
	{
		string address = SelectedSource.Address;
		if (address.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.FillServerAddressCustom);
			return;
		}
		address = Utils.GetConfigPath(address);
		if (File.Exists(address))
		{
			ProcUtils.ProcessStart(address);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.FailedReadConfiguration);
		}
		await Task.CompletedTask;
	}
}
