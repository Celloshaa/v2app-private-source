using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.CoreConfigs;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class DNSSettingViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private string _003CDomainStrategy4FreedomCompatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CDomainDNSAddressCompatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CNormalDNSCompatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CTunDNSCompatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CDomainStrategy4Freedom2Compatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CDomainDNSAddress2Compatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CNormalDNS2Compatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CTunDNS2Compatible_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private bool _003CUseSystemHosts_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAddCommonHosts_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CFakeIP_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFakeIPRange_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlockBindingQuery_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlockAAAAQuery_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDirectDNS_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRemoteDNS_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CBootstrapDNS_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CStrategy4Freedom_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CStrategy4Proxy_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CStrategy4ProxyDial_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHosts_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDirectExpectedIPs_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CParallelQuery_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CServeStale_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableHappyEyeballs_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CUseSystemHostsCompatible_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CRayCustomDNSEnableCompatible_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CSBCustomDNSEnableCompatible_003Ek__BackingField;

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool UseSystemHosts
	{
		get
		{
			return _003CUseSystemHosts_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUseSystemHosts_003Ek__BackingField, value, "UseSystemHosts");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AddCommonHosts
	{
		get
		{
			return _003CAddCommonHosts_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAddCommonHosts_003Ek__BackingField, value, "AddCommonHosts");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool FakeIP
	{
		get
		{
			return _003CFakeIP_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFakeIP_003Ek__BackingField, value, "FakeIP");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FakeIPRange
	{
		get
		{
			return _003CFakeIPRange_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFakeIPRange_003Ek__BackingField, value, "FakeIPRange");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlockBindingQuery
	{
		get
		{
			return _003CBlockBindingQuery_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlockBindingQuery_003Ek__BackingField, value, "BlockBindingQuery");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlockAAAAQuery
	{
		get
		{
			return _003CBlockAAAAQuery_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlockAAAAQuery_003Ek__BackingField, value, "BlockAAAAQuery");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DirectDNS
	{
		get
		{
			return _003CDirectDNS_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDirectDNS_003Ek__BackingField, value, "DirectDNS");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RemoteDNS
	{
		get
		{
			return _003CRemoteDNS_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRemoteDNS_003Ek__BackingField, value, "RemoteDNS");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string BootstrapDNS
	{
		get
		{
			return _003CBootstrapDNS_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBootstrapDNS_003Ek__BackingField, value, "BootstrapDNS");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Strategy4Freedom
	{
		get
		{
			return _003CStrategy4Freedom_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CStrategy4Freedom_003Ek__BackingField, value, "Strategy4Freedom");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Strategy4Proxy
	{
		get
		{
			return _003CStrategy4Proxy_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CStrategy4Proxy_003Ek__BackingField, value, "Strategy4Proxy");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Strategy4ProxyDial
	{
		get
		{
			return _003CStrategy4ProxyDial_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CStrategy4ProxyDial_003Ek__BackingField, value, "Strategy4ProxyDial");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Hosts
	{
		get
		{
			return _003CHosts_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHosts_003Ek__BackingField, value, "Hosts");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DirectExpectedIPs
	{
		get
		{
			return _003CDirectExpectedIPs_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDirectExpectedIPs_003Ek__BackingField, value, "DirectExpectedIPs");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ParallelQuery
	{
		get
		{
			return _003CParallelQuery_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CParallelQuery_003Ek__BackingField, value, "ParallelQuery");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ServeStale
	{
		get
		{
			return _003CServeStale_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CServeStale_003Ek__BackingField, value, "ServeStale");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableHappyEyeballs
	{
		get
		{
			return _003CEnableHappyEyeballs_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableHappyEyeballs_003Ek__BackingField, value, "EnableHappyEyeballs");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool UseSystemHostsCompatible
	{
		get
		{
			return _003CUseSystemHostsCompatible_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUseSystemHostsCompatible_003Ek__BackingField, value, "UseSystemHostsCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainStrategy4FreedomCompatible
	{
		get
		{
			return _003CDomainStrategy4FreedomCompatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainStrategy4FreedomCompatible_003Ek__BackingField, value, "DomainStrategy4FreedomCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainDNSAddressCompatible
	{
		get
		{
			return _003CDomainDNSAddressCompatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainDNSAddressCompatible_003Ek__BackingField, value, "DomainDNSAddressCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string NormalDNSCompatible
	{
		get
		{
			return _003CNormalDNSCompatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNormalDNSCompatible_003Ek__BackingField, value, "NormalDNSCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunDNSCompatible
	{
		get
		{
			return _003CTunDNSCompatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunDNSCompatible_003Ek__BackingField, value, "TunDNSCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainStrategy4Freedom2Compatible
	{
		get
		{
			return _003CDomainStrategy4Freedom2Compatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainStrategy4Freedom2Compatible_003Ek__BackingField, value, "DomainStrategy4Freedom2Compatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DomainDNSAddress2Compatible
	{
		get
		{
			return _003CDomainDNSAddress2Compatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDomainDNSAddress2Compatible_003Ek__BackingField, value, "DomainDNSAddress2Compatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string NormalDNS2Compatible
	{
		get
		{
			return _003CNormalDNS2Compatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNormalDNS2Compatible_003Ek__BackingField, value, "NormalDNS2Compatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunDNS2Compatible
	{
		get
		{
			return _003CTunDNS2Compatible_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunDNS2Compatible_003Ek__BackingField, value, "TunDNS2Compatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool RayCustomDNSEnableCompatible
	{
		get
		{
			return _003CRayCustomDNSEnableCompatible_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRayCustomDNSEnableCompatible_003Ek__BackingField, value, "RayCustomDNSEnableCompatible");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SBCustomDNSEnableCompatible
	{
		get
		{
			return _003CSBCustomDNSEnableCompatible_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSBCustomDNSEnableCompatible_003Ek__BackingField, value, "SBCustomDNSEnableCompatible");
		}
	}

	public bool IsSimpleDNSEnabled
	{
		get
		{
			if (RayCustomDNSEnableCompatible)
			{
				return !SBCustomDNSEnableCompatible;
			}
			return true;
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ImportDefConfig4V2rayCompatibleCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ImportDefConfig4SingboxCompatibleCmd { get; }

	public event EventHandler? RequestClose;

	public DNSSettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SaveCmd = ReactiveCommand.CreateFromTask(SaveSettingAsync);
		ImportDefConfig4V2rayCompatibleCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			NormalDNSCompatible = EmbedUtils.GetEmbedText("ServiceLib.Sample.dns_v2ray_normal");
			TunDNSCompatible = EmbedUtils.GetEmbedText("ServiceLib.Sample.dns_v2ray_normal");
			await Task.CompletedTask;
		});
		ImportDefConfig4SingboxCompatibleCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			NormalDNS2Compatible = EmbedUtils.GetEmbedText("ServiceLib.Sample.dns_singbox_normal");
			TunDNS2Compatible = EmbedUtils.GetEmbedText("ServiceLib.Sample.tun_singbox_dns");
			await Task.CompletedTask;
		});
		this.WhenAnyValue((DNSSettingViewModel x) => x.RayCustomDNSEnableCompatible, (DNSSettingViewModel x) => x.SBCustomDNSEnableCompatible).Subscribe(delegate
		{
			this.RaisePropertyChanged("IsSimpleDNSEnabled");
		});
		Init();
	}

	private async Task Init()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SimpleDNSItem simpleDNSItem = MyReactiveObject._config.SimpleDNSItem;
		UseSystemHosts = simpleDNSItem.UseSystemHosts == true;
		AddCommonHosts = simpleDNSItem.AddCommonHosts == true;
		FakeIP = simpleDNSItem.FakeIP == true;
		FakeIPRange = simpleDNSItem.FakeIPRange ?? string.Empty;
		BlockBindingQuery = simpleDNSItem.BlockBindingQuery == true;
		BlockAAAAQuery = simpleDNSItem.BlockAAAAQuery == true;
		DirectDNS = simpleDNSItem.DirectDNS ?? string.Empty;
		RemoteDNS = simpleDNSItem.RemoteDNS ?? string.Empty;
		BootstrapDNS = simpleDNSItem.BootstrapDNS ?? string.Empty;
		Strategy4Freedom = simpleDNSItem.Strategy4Freedom ?? string.Empty;
		Strategy4Proxy = simpleDNSItem.Strategy4Proxy ?? string.Empty;
		Strategy4ProxyDial = simpleDNSItem.Strategy4ProxyDial ?? string.Empty;
		Hosts = simpleDNSItem.Hosts ?? string.Empty;
		DirectExpectedIPs = simpleDNSItem.DirectExpectedIPs ?? string.Empty;
		ParallelQuery = simpleDNSItem.ParallelQuery == true;
		ServeStale = simpleDNSItem.ServeStale == true;
		EnableHappyEyeballs = simpleDNSItem.EnableHappyEyeballs == true;
		DNSItem dNSItem = await AppManager.Instance.GetDNSItem(ECoreType.Xray);
		RayCustomDNSEnableCompatible = dNSItem.Enabled;
		UseSystemHostsCompatible = dNSItem.UseSystemHosts;
		DomainStrategy4FreedomCompatible = dNSItem?.DomainStrategy4Freedom ?? string.Empty;
		DomainDNSAddressCompatible = dNSItem?.DomainDNSAddress ?? string.Empty;
		NormalDNSCompatible = dNSItem?.NormalDNS ?? string.Empty;
		TunDNSCompatible = dNSItem?.TunDNS ?? string.Empty;
		DNSItem dNSItem2 = await AppManager.Instance.GetDNSItem(ECoreType.sing_box);
		SBCustomDNSEnableCompatible = dNSItem2.Enabled;
		DomainStrategy4Freedom2Compatible = dNSItem2?.DomainStrategy4Freedom ?? string.Empty;
		DomainDNSAddress2Compatible = dNSItem2?.DomainDNSAddress ?? string.Empty;
		NormalDNS2Compatible = dNSItem2?.NormalDNS ?? string.Empty;
		TunDNS2Compatible = dNSItem2?.TunDNS ?? string.Empty;
	}

	private async Task SaveSettingAsync()
	{
		MyReactiveObject._config.SimpleDNSItem.UseSystemHosts = UseSystemHosts;
		MyReactiveObject._config.SimpleDNSItem.AddCommonHosts = AddCommonHosts;
		MyReactiveObject._config.SimpleDNSItem.FakeIP = FakeIP;
		MyReactiveObject._config.SimpleDNSItem.FakeIPRange = FakeIPRange;
		MyReactiveObject._config.SimpleDNSItem.BlockBindingQuery = BlockBindingQuery;
		MyReactiveObject._config.SimpleDNSItem.BlockAAAAQuery = BlockAAAAQuery;
		MyReactiveObject._config.SimpleDNSItem.DirectDNS = DirectDNS;
		MyReactiveObject._config.SimpleDNSItem.RemoteDNS = RemoteDNS;
		MyReactiveObject._config.SimpleDNSItem.BootstrapDNS = BootstrapDNS;
		MyReactiveObject._config.SimpleDNSItem.Strategy4Freedom = Strategy4Freedom;
		MyReactiveObject._config.SimpleDNSItem.Strategy4Proxy = Strategy4Proxy;
		MyReactiveObject._config.SimpleDNSItem.Strategy4ProxyDial = Strategy4ProxyDial;
		MyReactiveObject._config.SimpleDNSItem.Hosts = Hosts;
		MyReactiveObject._config.SimpleDNSItem.DirectExpectedIPs = DirectExpectedIPs;
		MyReactiveObject._config.SimpleDNSItem.ParallelQuery = ParallelQuery;
		MyReactiveObject._config.SimpleDNSItem.ServeStale = ServeStale;
		MyReactiveObject._config.SimpleDNSItem.EnableHappyEyeballs = EnableHappyEyeballs;
		if (NormalDNSCompatible.IsNotEmpty())
		{
			JsonNode jsonNode = JsonUtils.ParseJson(NormalDNSCompatible);
			if ((jsonNode == null || jsonNode["servers"] == null) && (NormalDNSCompatible.Contains('{') || NormalDNSCompatible.Contains('}')))
			{
				NoticeManager.Instance.Enqueue(ResUI.FillCorrectDNSText);
				return;
			}
		}
		if (TunDNSCompatible.IsNotEmpty())
		{
			JsonNode jsonNode2 = JsonUtils.ParseJson(TunDNSCompatible);
			if ((jsonNode2 == null || jsonNode2["servers"] == null) && (TunDNSCompatible.Contains('{') || TunDNSCompatible.Contains('}')))
			{
				NoticeManager.Instance.Enqueue(ResUI.FillCorrectDNSText);
				return;
			}
		}
		if (NormalDNS2Compatible.IsNotEmpty())
		{
			Dns4Sbox dns4Sbox = JsonUtils.Deserialize<Dns4Sbox>(NormalDNS2Compatible);
			if (dns4Sbox == null || dns4Sbox.servers.Count == 0 || dns4Sbox.servers.Any((Server4Sbox s) => s.type.IsNullOrEmpty()))
			{
				NoticeManager.Instance.Enqueue(ResUI.FillCorrectDNSText);
				return;
			}
		}
		if (TunDNS2Compatible.IsNotEmpty())
		{
			Dns4Sbox dns4Sbox2 = JsonUtils.Deserialize<Dns4Sbox>(TunDNS2Compatible);
			if (dns4Sbox2 == null || dns4Sbox2.servers.Count == 0 || dns4Sbox2.servers.Any((Server4Sbox s) => s.type.IsNullOrEmpty()))
			{
				NoticeManager.Instance.Enqueue(ResUI.FillCorrectDNSText);
				return;
			}
		}
		DNSItem dNSItem = await AppManager.Instance.GetDNSItem(ECoreType.Xray);
		dNSItem.Enabled = RayCustomDNSEnableCompatible;
		dNSItem.DomainStrategy4Freedom = DomainStrategy4FreedomCompatible;
		dNSItem.DomainDNSAddress = DomainDNSAddressCompatible;
		dNSItem.UseSystemHosts = UseSystemHostsCompatible;
		dNSItem.NormalDNS = NormalDNSCompatible;
		dNSItem.TunDNS = TunDNSCompatible;
		await ConfigHandler.SaveDNSItems(MyReactiveObject._config, dNSItem);
		DNSItem dNSItem2 = await AppManager.Instance.GetDNSItem(ECoreType.sing_box);
		dNSItem2.Enabled = SBCustomDNSEnableCompatible;
		dNSItem2.DomainStrategy4Freedom = DomainStrategy4Freedom2Compatible;
		dNSItem2.DomainDNSAddress = DomainDNSAddress2Compatible;
		dNSItem2.NormalDNS = JsonUtils.Serialize(JsonUtils.Deserialize<Dns4Sbox>(NormalDNS2Compatible));
		dNSItem2.TunDNS = JsonUtils.Serialize(JsonUtils.Deserialize<Dns4Sbox>(TunDNS2Compatible));
		await ConfigHandler.SaveDNSItems(MyReactiveObject._config, dNSItem2);
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
		this.RequestClose?.Invoke(this, EventArgs.Empty);
	}
}
