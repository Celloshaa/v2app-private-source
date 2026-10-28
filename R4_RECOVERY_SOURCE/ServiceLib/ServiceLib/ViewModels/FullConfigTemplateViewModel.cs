using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class FullConfigTemplateViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private string _003CFullConfigTemplate4Ray_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CFullTunConfigTemplate4Ray_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CFullConfigTemplate4Singbox_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CFullTunConfigTemplate4Singbox_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CProxyDetour4Ray_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CProxyDetour4Singbox_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private bool _003CEnableFullConfigTemplate4Ray_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableFullConfigTemplate4Singbox_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAddProxyOnly4Ray_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAddProxyOnly4Singbox_003Ek__BackingField;

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableFullConfigTemplate4Ray
	{
		get
		{
			return _003CEnableFullConfigTemplate4Ray_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableFullConfigTemplate4Ray_003Ek__BackingField, value, "EnableFullConfigTemplate4Ray");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableFullConfigTemplate4Singbox
	{
		get
		{
			return _003CEnableFullConfigTemplate4Singbox_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableFullConfigTemplate4Singbox_003Ek__BackingField, value, "EnableFullConfigTemplate4Singbox");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FullConfigTemplate4Ray
	{
		get
		{
			return _003CFullConfigTemplate4Ray_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFullConfigTemplate4Ray_003Ek__BackingField, value, "FullConfigTemplate4Ray");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FullTunConfigTemplate4Ray
	{
		get
		{
			return _003CFullTunConfigTemplate4Ray_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFullTunConfigTemplate4Ray_003Ek__BackingField, value, "FullTunConfigTemplate4Ray");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FullConfigTemplate4Singbox
	{
		get
		{
			return _003CFullConfigTemplate4Singbox_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFullConfigTemplate4Singbox_003Ek__BackingField, value, "FullConfigTemplate4Singbox");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FullTunConfigTemplate4Singbox
	{
		get
		{
			return _003CFullTunConfigTemplate4Singbox_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFullTunConfigTemplate4Singbox_003Ek__BackingField, value, "FullTunConfigTemplate4Singbox");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AddProxyOnly4Ray
	{
		get
		{
			return _003CAddProxyOnly4Ray_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAddProxyOnly4Ray_003Ek__BackingField, value, "AddProxyOnly4Ray");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AddProxyOnly4Singbox
	{
		get
		{
			return _003CAddProxyOnly4Singbox_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAddProxyOnly4Singbox_003Ek__BackingField, value, "AddProxyOnly4Singbox");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ProxyDetour4Ray
	{
		get
		{
			return _003CProxyDetour4Ray_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CProxyDetour4Ray_003Ek__BackingField, value, "ProxyDetour4Ray");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ProxyDetour4Singbox
	{
		get
		{
			return _003CProxyDetour4Singbox_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CProxyDetour4Singbox_003Ek__BackingField, value, "ProxyDetour4Singbox");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public FullConfigTemplateViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveSettingAsync();
		});
		Init();
	}

	private async Task Init()
	{
		FullConfigTemplateItem fullConfigTemplateItem = await AppManager.Instance.GetFullConfigTemplateItem(ECoreType.Xray);
		if (fullConfigTemplateItem != null)
		{
			EnableFullConfigTemplate4Ray = fullConfigTemplateItem.Enabled;
			FullConfigTemplate4Ray = fullConfigTemplateItem.Config ?? string.Empty;
			FullTunConfigTemplate4Ray = fullConfigTemplateItem.TunConfig ?? string.Empty;
			AddProxyOnly4Ray = fullConfigTemplateItem.AddProxyOnly == true;
			ProxyDetour4Ray = fullConfigTemplateItem.ProxyDetour ?? string.Empty;
			FullConfigTemplateItem fullConfigTemplateItem2 = await AppManager.Instance.GetFullConfigTemplateItem(ECoreType.sing_box);
			EnableFullConfigTemplate4Singbox = fullConfigTemplateItem2?.Enabled ?? false;
			FullConfigTemplate4Singbox = fullConfigTemplateItem2?.Config ?? string.Empty;
			FullTunConfigTemplate4Singbox = fullConfigTemplateItem2?.TunConfig ?? string.Empty;
			AddProxyOnly4Singbox = fullConfigTemplateItem2?.AddProxyOnly == true;
			ProxyDetour4Singbox = fullConfigTemplateItem2?.ProxyDetour ?? string.Empty;
		}
	}

	private async Task SaveSettingAsync()
	{
		if (await SaveXrayConfigAsync() && await SaveSingboxConfigAsync())
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
	}

	private async Task<bool> SaveXrayConfigAsync()
	{
		FullConfigTemplateItem fullConfigTemplateItem = await AppManager.Instance.GetFullConfigTemplateItem(ECoreType.Xray);
		if (fullConfigTemplateItem == null)
		{
			return false;
		}
		fullConfigTemplateItem.Enabled = EnableFullConfigTemplate4Ray;
		fullConfigTemplateItem.Config = FullConfigTemplate4Ray;
		fullConfigTemplateItem.TunConfig = FullTunConfigTemplate4Ray;
		fullConfigTemplateItem.AddProxyOnly = AddProxyOnly4Ray;
		fullConfigTemplateItem.ProxyDetour = ProxyDetour4Ray;
		await ConfigHandler.SaveFullConfigTemplate(MyReactiveObject._config, fullConfigTemplateItem);
		return true;
	}

	private async Task<bool> SaveSingboxConfigAsync()
	{
		FullConfigTemplateItem fullConfigTemplateItem = await AppManager.Instance.GetFullConfigTemplateItem(ECoreType.sing_box);
		if (fullConfigTemplateItem == null)
		{
			return false;
		}
		fullConfigTemplateItem.Enabled = EnableFullConfigTemplate4Singbox;
		fullConfigTemplateItem.Config = FullConfigTemplate4Singbox;
		fullConfigTemplateItem.TunConfig = FullTunConfigTemplate4Singbox;
		fullConfigTemplateItem.AddProxyOnly = AddProxyOnly4Singbox;
		fullConfigTemplateItem.ProxyDetour = ProxyDetour4Singbox;
		await ConfigHandler.SaveFullConfigTemplate(MyReactiveObject._config, fullConfigTemplateItem);
		return true;
	}
}
