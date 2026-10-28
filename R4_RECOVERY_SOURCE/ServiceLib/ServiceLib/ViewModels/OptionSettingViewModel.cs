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
using ServiceLib.Models.Configs;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class OptionSettingViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private int _003CLocalPort_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CSecondLocalPortEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CUdpEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CSniffingEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CRouteOnly_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAllowLANConn_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CNewPort4LAN_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CUser_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CPass_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CLogEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CLoglevel_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDefFingerprint_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDefUserAgent_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSendThrough_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CBindInterface_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CMux4RayConcurrency_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CMux4RayXudpConcurrency_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CMux4RayXudpProxyUDP443_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CMux4SboxProtocol_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableCacheFile4Sbox_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CHyUpMbps_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CHyDownMbps_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableFragment_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableFinalFragment_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFragmentPackets_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFragmentLengths_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFragmentDelays_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFragmentMaxSplit_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoRun_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableStatistics_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CKeepOlderDedupl_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CDisplayRealTimeSpeed_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableAutoAdjustMainLvColWidth_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoHideStartup_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CHide2TrayWhenClose_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CMacOSShowInDock_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableDragDropSort_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CDoubleClick2Activate_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CAutoUpdateInterval_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CTrayMenuServersLimit_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCurrentFontFamily_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CSpeedTestTimeout_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSpeedTestUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSpeedPingTestUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CUdpTestTarget_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CMixedConcurrencyCount_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CEnableHWA_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSubConvertUrl_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CMainGirdOrientation_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CGeoFileSourceUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSrsFileSourceUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRoutingRulesSourceUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CIPAPIUrl_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRootCertProvider_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsWindows_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsLinux_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsIsMacOS_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CBlIsNonWindows_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CNotProxyLocalAddress_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSystemProxyAdvancedProtocol_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSystemProxyExceptions_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCustomSystemProxyPacPath_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCustomSystemProxyScriptPath_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CTunAutoRoute_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CTunStrictRoute_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTunStack_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CTunMtu_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CTunEnableIPv6Address_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTunIcmpRouting_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CTunEnableLegacyProtect_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTunRouteExcludeAddress_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTunIPv4Address_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTunIPv6Address_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType1_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType2_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType3_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType4_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType5_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType6_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType7_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType9_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCoreType14_003Ek__BackingField;

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int LocalPort
	{
		get
		{
			return _003CLocalPort_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CLocalPort_003Ek__BackingField, value, "LocalPort");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SecondLocalPortEnabled
	{
		get
		{
			return _003CSecondLocalPortEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSecondLocalPortEnabled_003Ek__BackingField, value, "SecondLocalPortEnabled");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool UdpEnabled
	{
		get
		{
			return _003CUdpEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUdpEnabled_003Ek__BackingField, value, "UdpEnabled");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SniffingEnabled
	{
		get
		{
			return _003CSniffingEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSniffingEnabled_003Ek__BackingField, value, "SniffingEnabled");
		}
	}

	public IList<string> DestOverride { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool RouteOnly
	{
		get
		{
			return _003CRouteOnly_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRouteOnly_003Ek__BackingField, value, "RouteOnly");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AllowLANConn
	{
		get
		{
			return _003CAllowLANConn_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAllowLANConn_003Ek__BackingField, value, "AllowLANConn");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool NewPort4LAN
	{
		get
		{
			return _003CNewPort4LAN_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNewPort4LAN_003Ek__BackingField, value, "NewPort4LAN");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string User
	{
		get
		{
			return _003CUser_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUser_003Ek__BackingField, value, "User");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Pass
	{
		get
		{
			return _003CPass_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPass_003Ek__BackingField, value, "Pass");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool LogEnabled
	{
		get
		{
			return _003CLogEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CLogEnabled_003Ek__BackingField, value, "LogEnabled");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Loglevel
	{
		get
		{
			return _003CLoglevel_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CLoglevel_003Ek__BackingField, value, "Loglevel");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DefFingerprint
	{
		get
		{
			return _003CDefFingerprint_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDefFingerprint_003Ek__BackingField, value, "DefFingerprint");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DefUserAgent
	{
		get
		{
			return _003CDefUserAgent_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDefUserAgent_003Ek__BackingField, value, "DefUserAgent");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SendThrough
	{
		get
		{
			return _003CSendThrough_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSendThrough_003Ek__BackingField, value, "SendThrough");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string BindInterface
	{
		get
		{
			return _003CBindInterface_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBindInterface_003Ek__BackingField, value, "BindInterface");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? Mux4RayConcurrency
	{
		get
		{
			return _003CMux4RayConcurrency_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMux4RayConcurrency_003Ek__BackingField, value, "Mux4RayConcurrency");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? Mux4RayXudpConcurrency
	{
		get
		{
			return _003CMux4RayXudpConcurrency_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMux4RayXudpConcurrency_003Ek__BackingField, value, "Mux4RayXudpConcurrency");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Mux4RayXudpProxyUDP443
	{
		get
		{
			return _003CMux4RayXudpProxyUDP443_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMux4RayXudpProxyUDP443_003Ek__BackingField, value, "Mux4RayXudpProxyUDP443");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Mux4SboxProtocol
	{
		get
		{
			return _003CMux4SboxProtocol_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMux4SboxProtocol_003Ek__BackingField, value, "Mux4SboxProtocol");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableCacheFile4Sbox
	{
		get
		{
			return _003CEnableCacheFile4Sbox_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableCacheFile4Sbox_003Ek__BackingField, value, "EnableCacheFile4Sbox");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? HyUpMbps
	{
		get
		{
			return _003CHyUpMbps_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHyUpMbps_003Ek__BackingField, value, "HyUpMbps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? HyDownMbps
	{
		get
		{
			return _003CHyDownMbps_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHyDownMbps_003Ek__BackingField, value, "HyDownMbps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableFragment
	{
		get
		{
			return _003CEnableFragment_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableFragment_003Ek__BackingField, value, "EnableFragment");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableFinalFragment
	{
		get
		{
			return _003CEnableFinalFragment_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableFinalFragment_003Ek__BackingField, value, "EnableFinalFragment");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FragmentPackets
	{
		get
		{
			return _003CFragmentPackets_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFragmentPackets_003Ek__BackingField, value, "FragmentPackets");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FragmentLengths
	{
		get
		{
			return _003CFragmentLengths_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFragmentLengths_003Ek__BackingField, value, "FragmentLengths");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FragmentDelays
	{
		get
		{
			return _003CFragmentDelays_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFragmentDelays_003Ek__BackingField, value, "FragmentDelays");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string FragmentMaxSplit
	{
		get
		{
			return _003CFragmentMaxSplit_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFragmentMaxSplit_003Ek__BackingField, value, "FragmentMaxSplit");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoRun
	{
		get
		{
			return _003CAutoRun_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoRun_003Ek__BackingField, value, "AutoRun");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableStatistics
	{
		get
		{
			return _003CEnableStatistics_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableStatistics_003Ek__BackingField, value, "EnableStatistics");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool KeepOlderDedupl
	{
		get
		{
			return _003CKeepOlderDedupl_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CKeepOlderDedupl_003Ek__BackingField, value, "KeepOlderDedupl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool DisplayRealTimeSpeed
	{
		get
		{
			return _003CDisplayRealTimeSpeed_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDisplayRealTimeSpeed_003Ek__BackingField, value, "DisplayRealTimeSpeed");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableAutoAdjustMainLvColWidth
	{
		get
		{
			return _003CEnableAutoAdjustMainLvColWidth_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableAutoAdjustMainLvColWidth_003Ek__BackingField, value, "EnableAutoAdjustMainLvColWidth");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoHideStartup
	{
		get
		{
			return _003CAutoHideStartup_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoHideStartup_003Ek__BackingField, value, "AutoHideStartup");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Hide2TrayWhenClose
	{
		get
		{
			return _003CHide2TrayWhenClose_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHide2TrayWhenClose_003Ek__BackingField, value, "Hide2TrayWhenClose");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool MacOSShowInDock
	{
		get
		{
			return _003CMacOSShowInDock_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMacOSShowInDock_003Ek__BackingField, value, "MacOSShowInDock");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableDragDropSort
	{
		get
		{
			return _003CEnableDragDropSort_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableDragDropSort_003Ek__BackingField, value, "EnableDragDropSort");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool DoubleClick2Activate
	{
		get
		{
			return _003CDoubleClick2Activate_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDoubleClick2Activate_003Ek__BackingField, value, "DoubleClick2Activate");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int AutoUpdateInterval
	{
		get
		{
			return _003CAutoUpdateInterval_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoUpdateInterval_003Ek__BackingField, value, "AutoUpdateInterval");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int TrayMenuServersLimit
	{
		get
		{
			return _003CTrayMenuServersLimit_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTrayMenuServersLimit_003Ek__BackingField, value, "TrayMenuServersLimit");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CurrentFontFamily
	{
		get
		{
			return _003CCurrentFontFamily_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCurrentFontFamily_003Ek__BackingField, value, "CurrentFontFamily");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int SpeedTestTimeout
	{
		get
		{
			return _003CSpeedTestTimeout_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedTestTimeout_003Ek__BackingField, value, "SpeedTestTimeout");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SpeedTestUrl
	{
		get
		{
			return _003CSpeedTestUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedTestUrl_003Ek__BackingField, value, "SpeedTestUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SpeedPingTestUrl
	{
		get
		{
			return _003CSpeedPingTestUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedPingTestUrl_003Ek__BackingField, value, "SpeedPingTestUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string UdpTestTarget
	{
		get
		{
			return _003CUdpTestTarget_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUdpTestTarget_003Ek__BackingField, value, "UdpTestTarget");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int MixedConcurrencyCount
	{
		get
		{
			return _003CMixedConcurrencyCount_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMixedConcurrencyCount_003Ek__BackingField, value, "MixedConcurrencyCount");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableHWA
	{
		get
		{
			return _003CEnableHWA_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableHWA_003Ek__BackingField, value, "EnableHWA");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SubConvertUrl
	{
		get
		{
			return _003CSubConvertUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSubConvertUrl_003Ek__BackingField, value, "SubConvertUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int MainGirdOrientation
	{
		get
		{
			return _003CMainGirdOrientation_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMainGirdOrientation_003Ek__BackingField, value, "MainGirdOrientation");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string GeoFileSourceUrl
	{
		get
		{
			return _003CGeoFileSourceUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGeoFileSourceUrl_003Ek__BackingField, value, "GeoFileSourceUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SrsFileSourceUrl
	{
		get
		{
			return _003CSrsFileSourceUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSrsFileSourceUrl_003Ek__BackingField, value, "SrsFileSourceUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RoutingRulesSourceUrl
	{
		get
		{
			return _003CRoutingRulesSourceUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRoutingRulesSourceUrl_003Ek__BackingField, value, "RoutingRulesSourceUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string IPAPIUrl
	{
		get
		{
			return _003CIPAPIUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIPAPIUrl_003Ek__BackingField, value, "IPAPIUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RootCertProvider
	{
		get
		{
			return _003CRootCertProvider_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRootCertProvider_003Ek__BackingField, value, "RootCertProvider");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsWindows
	{
		get
		{
			return _003CBlIsWindows_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsWindows_003Ek__BackingField, value, "BlIsWindows");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsLinux
	{
		get
		{
			return _003CBlIsLinux_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsLinux_003Ek__BackingField, value, "BlIsLinux");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsIsMacOS
	{
		get
		{
			return _003CBlIsIsMacOS_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsIsMacOS_003Ek__BackingField, value, "BlIsIsMacOS");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool BlIsNonWindows
	{
		get
		{
			return _003CBlIsNonWindows_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CBlIsNonWindows_003Ek__BackingField, value, "BlIsNonWindows");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool NotProxyLocalAddress
	{
		get
		{
			return _003CNotProxyLocalAddress_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNotProxyLocalAddress_003Ek__BackingField, value, "NotProxyLocalAddress");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SystemProxyAdvancedProtocol
	{
		get
		{
			return _003CSystemProxyAdvancedProtocol_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSystemProxyAdvancedProtocol_003Ek__BackingField, value, "SystemProxyAdvancedProtocol");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SystemProxyExceptions
	{
		get
		{
			return _003CSystemProxyExceptions_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSystemProxyExceptions_003Ek__BackingField, value, "SystemProxyExceptions");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomSystemProxyPacPath
	{
		get
		{
			return _003CCustomSystemProxyPacPath_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCustomSystemProxyPacPath_003Ek__BackingField, value, "CustomSystemProxyPacPath");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomSystemProxyScriptPath
	{
		get
		{
			return _003CCustomSystemProxyScriptPath_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCustomSystemProxyScriptPath_003Ek__BackingField, value, "CustomSystemProxyScriptPath");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool TunAutoRoute
	{
		get
		{
			return _003CTunAutoRoute_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunAutoRoute_003Ek__BackingField, value, "TunAutoRoute");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool TunStrictRoute
	{
		get
		{
			return _003CTunStrictRoute_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunStrictRoute_003Ek__BackingField, value, "TunStrictRoute");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunStack
	{
		get
		{
			return _003CTunStack_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunStack_003Ek__BackingField, value, "TunStack");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int TunMtu
	{
		get
		{
			return _003CTunMtu_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunMtu_003Ek__BackingField, value, "TunMtu");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool TunEnableIPv6Address
	{
		get
		{
			return _003CTunEnableIPv6Address_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunEnableIPv6Address_003Ek__BackingField, value, "TunEnableIPv6Address");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunIcmpRouting
	{
		get
		{
			return _003CTunIcmpRouting_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunIcmpRouting_003Ek__BackingField, value, "TunIcmpRouting");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool TunEnableLegacyProtect
	{
		get
		{
			return _003CTunEnableLegacyProtect_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunEnableLegacyProtect_003Ek__BackingField, value, "TunEnableLegacyProtect");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunRouteExcludeAddress
	{
		get
		{
			return _003CTunRouteExcludeAddress_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunRouteExcludeAddress_003Ek__BackingField, value, "TunRouteExcludeAddress");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunIPv4Address
	{
		get
		{
			return _003CTunIPv4Address_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunIPv4Address_003Ek__BackingField, value, "TunIPv4Address");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TunIPv6Address
	{
		get
		{
			return _003CTunIPv6Address_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTunIPv6Address_003Ek__BackingField, value, "TunIPv6Address");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType1
	{
		get
		{
			return _003CCoreType1_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType1_003Ek__BackingField, value, "CoreType1");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType2
	{
		get
		{
			return _003CCoreType2_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType2_003Ek__BackingField, value, "CoreType2");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType3
	{
		get
		{
			return _003CCoreType3_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType3_003Ek__BackingField, value, "CoreType3");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType4
	{
		get
		{
			return _003CCoreType4_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType4_003Ek__BackingField, value, "CoreType4");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType5
	{
		get
		{
			return _003CCoreType5_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType5_003Ek__BackingField, value, "CoreType5");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType6
	{
		get
		{
			return _003CCoreType6_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType6_003Ek__BackingField, value, "CoreType6");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType7
	{
		get
		{
			return _003CCoreType7_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType7_003Ek__BackingField, value, "CoreType7");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType9
	{
		get
		{
			return _003CCoreType9_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType9_003Ek__BackingField, value, "CoreType9");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CoreType14
	{
		get
		{
			return _003CCoreType14_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCoreType14_003Ek__BackingField, value, "CoreType14");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public OptionSettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		BlIsWindows = Utils.IsWindows();
		BlIsLinux = Utils.IsLinux();
		BlIsIsMacOS = Utils.IsMacOS();
		BlIsNonWindows = Utils.IsNonWindows();
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveSettingAsync();
		});
		Init();
	}

	private async Task Init()
	{
		InItem inItem = MyReactiveObject._config.Inbound.First();
		LocalPort = inItem.LocalPort;
		SecondLocalPortEnabled = inItem.SecondLocalPortEnabled;
		UdpEnabled = inItem.UdpEnabled;
		SniffingEnabled = inItem.SniffingEnabled;
		DestOverride = inItem.DestOverride ?? new List<string>();
		RouteOnly = inItem.RouteOnly;
		AllowLANConn = inItem.AllowLANConn;
		NewPort4LAN = inItem.NewPort4LAN;
		User = inItem.User;
		Pass = inItem.Pass;
		LogEnabled = MyReactiveObject._config.CoreBasicItem.LogEnabled;
		Loglevel = MyReactiveObject._config.CoreBasicItem.Loglevel;
		DefFingerprint = MyReactiveObject._config.CoreBasicItem.DefFingerprint;
		DefUserAgent = MyReactiveObject._config.CoreBasicItem.DefUserAgent;
		SendThrough = MyReactiveObject._config.CoreBasicItem.SendThrough ?? string.Empty;
		BindInterface = MyReactiveObject._config.CoreBasicItem.BindInterface ?? string.Empty;
		Mux4RayConcurrency = MyReactiveObject._config.Mux4RayItem.Concurrency;
		Mux4RayXudpConcurrency = MyReactiveObject._config.Mux4RayItem.XudpConcurrency;
		Mux4RayXudpProxyUDP443 = MyReactiveObject._config.Mux4RayItem.XudpProxyUDP443 ?? string.Empty;
		Mux4SboxProtocol = MyReactiveObject._config.Mux4SboxItem.Protocol;
		EnableCacheFile4Sbox = MyReactiveObject._config.CoreBasicItem.EnableCacheFile4Sbox;
		HyUpMbps = MyReactiveObject._config.HysteriaItem.UpMbps;
		HyDownMbps = MyReactiveObject._config.HysteriaItem.DownMbps;
		EnableFragment = MyReactiveObject._config.CoreBasicItem.EnableFragment;
		EnableFinalFragment = MyReactiveObject._config.CoreBasicItem.EnableFinalFragment;
		FragmentPackets = MyReactiveObject._config.Fragment4RayItem?.Packets;
		FragmentLengths = Utils.List2String(MyReactiveObject._config.Fragment4RayItem?.Lengths);
		FragmentDelays = Utils.List2String(MyReactiveObject._config.Fragment4RayItem?.Delays);
		FragmentMaxSplit = MyReactiveObject._config.Fragment4RayItem?.MaxSplit;
		AutoRun = MyReactiveObject._config.GuiItem.AutoRun;
		EnableStatistics = MyReactiveObject._config.GuiItem.EnableStatistics;
		DisplayRealTimeSpeed = MyReactiveObject._config.GuiItem.DisplayRealTimeSpeed;
		KeepOlderDedupl = MyReactiveObject._config.GuiItem.KeepOlderDedupl;
		EnableAutoAdjustMainLvColWidth = MyReactiveObject._config.UiItem.EnableAutoAdjustMainLvColWidth;
		AutoHideStartup = MyReactiveObject._config.UiItem.AutoHideStartup;
		Hide2TrayWhenClose = MyReactiveObject._config.UiItem.Hide2TrayWhenClose;
		MacOSShowInDock = MyReactiveObject._config.UiItem.MacOSShowInDock;
		EnableDragDropSort = MyReactiveObject._config.UiItem.EnableDragDropSort;
		DoubleClick2Activate = MyReactiveObject._config.UiItem.DoubleClick2Activate;
		AutoUpdateInterval = MyReactiveObject._config.GuiItem.AutoUpdateInterval;
		TrayMenuServersLimit = MyReactiveObject._config.GuiItem.TrayMenuServersLimit;
		CurrentFontFamily = MyReactiveObject._config.UiItem.CurrentFontFamily;
		SpeedTestTimeout = MyReactiveObject._config.SpeedTestItem.SpeedTestTimeout;
		SpeedTestUrl = MyReactiveObject._config.SpeedTestItem.SpeedTestUrl;
		MixedConcurrencyCount = MyReactiveObject._config.SpeedTestItem.MixedConcurrencyCount;
		SpeedPingTestUrl = MyReactiveObject._config.SpeedTestItem.SpeedPingTestUrl;
		UdpTestTarget = MyReactiveObject._config.SpeedTestItem.UdpTestTarget;
		EnableHWA = MyReactiveObject._config.GuiItem.EnableHWA;
		SubConvertUrl = MyReactiveObject._config.ConstItem.SubConvertUrl;
		MainGirdOrientation = (int)MyReactiveObject._config.UiItem.MainGirdOrientation;
		GeoFileSourceUrl = MyReactiveObject._config.ConstItem.GeoSourceUrl;
		SrsFileSourceUrl = MyReactiveObject._config.ConstItem.SrsSourceUrl;
		RoutingRulesSourceUrl = MyReactiveObject._config.ConstItem.RouteRulesTemplateSourceUrl;
		IPAPIUrl = MyReactiveObject._config.SpeedTestItem.IPAPIUrl;
		RootCertProvider = MyReactiveObject._config.GuiItem.RootCertProvider;
		NotProxyLocalAddress = MyReactiveObject._config.SystemProxyItem.NotProxyLocalAddress;
		SystemProxyAdvancedProtocol = MyReactiveObject._config.SystemProxyItem.SystemProxyAdvancedProtocol;
		SystemProxyExceptions = MyReactiveObject._config.SystemProxyItem.SystemProxyExceptions;
		CustomSystemProxyPacPath = MyReactiveObject._config.SystemProxyItem.CustomSystemProxyPacPath;
		CustomSystemProxyScriptPath = MyReactiveObject._config.SystemProxyItem.CustomSystemProxyScriptPath;
		TunAutoRoute = MyReactiveObject._config.TunModeItem.AutoRoute;
		TunStrictRoute = MyReactiveObject._config.TunModeItem.StrictRoute;
		TunStack = MyReactiveObject._config.TunModeItem.Stack;
		TunMtu = MyReactiveObject._config.TunModeItem.Mtu;
		TunEnableIPv6Address = MyReactiveObject._config.TunModeItem.EnableIPv6Address;
		TunIcmpRouting = MyReactiveObject._config.TunModeItem.IcmpRouting;
		TunEnableLegacyProtect = MyReactiveObject._config.TunModeItem.EnableLegacyProtect;
		TunRouteExcludeAddress = Utils.List2String(MyReactiveObject._config.TunModeItem.RouteExcludeAddress, wrap: true);
		TunIPv4Address = MyReactiveObject._config.TunModeItem.IPv4Address;
		TunIPv6Address = MyReactiveObject._config.TunModeItem.IPv6Address;
		await InitCoreType();
	}

	private async Task InitCoreType()
	{
		Config config = MyReactiveObject._config;
		if (config.CoreTypeItem == null)
		{
			config.CoreTypeItem = new List<CoreTypeItem>();
		}
		EConfigType[] values = Enum.GetValues<EConfigType>();
		foreach (EConfigType it in values)
		{
			if (MyReactiveObject._config.CoreTypeItem.FindIndex((CoreTypeItem t) => t.ConfigType == it) < 0)
			{
				MyReactiveObject._config.CoreTypeItem.Add(new CoreTypeItem
				{
					ConfigType = it,
					CoreType = ECoreType.Xray
				});
			}
		}
		MyReactiveObject._config.CoreTypeItem.ForEach(delegate(CoreTypeItem coreTypeItem)
		{
			string text = coreTypeItem.CoreType.ToString();
			switch ((int)coreTypeItem.ConfigType)
			{
			case 1:
				CoreType1 = text;
				break;
			case 2:
				CoreType2 = text;
				break;
			case 3:
				CoreType3 = text;
				break;
			case 4:
				CoreType4 = text;
				break;
			case 5:
				CoreType5 = text;
				break;
			case 6:
				CoreType6 = text;
				break;
			case 7:
				CoreType7 = text;
				break;
			case 9:
				CoreType9 = text;
				break;
			case 14:
				CoreType14 = text;
				break;
			case 8:
			case 10:
			case 11:
			case 12:
			case 13:
				break;
			}
		});
		await Task.CompletedTask;
	}

	private async Task SaveSettingAsync()
	{
		if (!LocalPort.ToString().IsNullOrEmpty())
		{
			int from = LocalPort;
			if (Utils.IsNumeric(from.ToString()) && LocalPort > 0 && LocalPort < 65536)
			{
				List<string> list = Utils.String2List(FragmentLengths) ?? new List<string>();
				List<string> list2 = Utils.String2List(FragmentDelays) ?? new List<string>();
				if (list.Any((string item) => !Utils.TryParseRange(item, 0, int.MaxValue, out var _, out var _)) || list2.Any((string item) => !Utils.TryParseRange(item, 0, int.MaxValue, out from2, out to2)) || (FragmentMaxSplit.IsNotEmpty() && !Utils.TryParseMaxSplit(FragmentMaxSplit, 0, 10000, out from, out var _)))
				{
					NoticeManager.Instance.Enqueue(ResUI.FillFragmentParameterError);
					return;
				}
				bool needReboot = EnableStatistics != MyReactiveObject._config.GuiItem.EnableStatistics || DisplayRealTimeSpeed != MyReactiveObject._config.GuiItem.DisplayRealTimeSpeed || EnableDragDropSort != MyReactiveObject._config.UiItem.EnableDragDropSort || EnableHWA != MyReactiveObject._config.GuiItem.EnableHWA || CurrentFontFamily != MyReactiveObject._config.UiItem.CurrentFontFamily;
				InItem inItem = MyReactiveObject._config.Inbound.First();
				inItem.LocalPort = LocalPort;
				inItem.SecondLocalPortEnabled = SecondLocalPortEnabled;
				inItem.UdpEnabled = UdpEnabled;
				inItem.SniffingEnabled = SniffingEnabled;
				inItem.DestOverride = DestOverride?.ToList();
				inItem.RouteOnly = RouteOnly;
				inItem.AllowLANConn = AllowLANConn;
				inItem.NewPort4LAN = NewPort4LAN;
				inItem.User = User;
				inItem.Pass = Pass;
				if (MyReactiveObject._config.Inbound.Count > 1)
				{
					MyReactiveObject._config.Inbound.RemoveAt(1);
				}
				MyReactiveObject._config.CoreBasicItem.LogEnabled = LogEnabled;
				MyReactiveObject._config.CoreBasicItem.Loglevel = Loglevel;
				MyReactiveObject._config.CoreBasicItem.DefFingerprint = DefFingerprint;
				MyReactiveObject._config.CoreBasicItem.DefUserAgent = DefUserAgent;
				MyReactiveObject._config.CoreBasicItem.SendThrough = SendThrough.TrimEx();
				MyReactiveObject._config.CoreBasicItem.BindInterface = BindInterface.TrimEx();
				MyReactiveObject._config.Mux4RayItem.Concurrency = ((Mux4RayConcurrency > 0) ? Mux4RayConcurrency : ((int?)null));
				MyReactiveObject._config.Mux4RayItem.XudpConcurrency = ((Mux4RayXudpConcurrency > 0) ? Mux4RayXudpConcurrency : ((int?)null));
				MyReactiveObject._config.Mux4RayItem.XudpProxyUDP443 = Mux4RayXudpProxyUDP443.NullIfEmpty();
				MyReactiveObject._config.Mux4SboxItem.Protocol = Mux4SboxProtocol;
				MyReactiveObject._config.CoreBasicItem.EnableCacheFile4Sbox = EnableCacheFile4Sbox;
				MyReactiveObject._config.HysteriaItem.UpMbps = HyUpMbps.GetValueOrDefault();
				MyReactiveObject._config.HysteriaItem.DownMbps = HyDownMbps.GetValueOrDefault();
				MyReactiveObject._config.CoreBasicItem.EnableFragment = EnableFragment;
				MyReactiveObject._config.CoreBasicItem.EnableFinalFragment = EnableFinalFragment;
				Config config = MyReactiveObject._config;
				if (config.Fragment4RayItem == null)
				{
					config.Fragment4RayItem = new Fragment4RayItem();
				}
				MyReactiveObject._config.Fragment4RayItem.Packets = FragmentPackets;
				MyReactiveObject._config.Fragment4RayItem.Lengths = list;
				MyReactiveObject._config.Fragment4RayItem.Delays = list2;
				MyReactiveObject._config.Fragment4RayItem.MaxSplit = FragmentMaxSplit;
				MyReactiveObject._config.GuiItem.AutoRun = AutoRun;
				MyReactiveObject._config.GuiItem.EnableStatistics = EnableStatistics;
				MyReactiveObject._config.GuiItem.DisplayRealTimeSpeed = DisplayRealTimeSpeed;
				MyReactiveObject._config.GuiItem.KeepOlderDedupl = KeepOlderDedupl;
				MyReactiveObject._config.UiItem.EnableAutoAdjustMainLvColWidth = EnableAutoAdjustMainLvColWidth;
				MyReactiveObject._config.UiItem.AutoHideStartup = AutoHideStartup;
				MyReactiveObject._config.UiItem.Hide2TrayWhenClose = Hide2TrayWhenClose;
				MyReactiveObject._config.UiItem.MacOSShowInDock = MacOSShowInDock;
				MyReactiveObject._config.GuiItem.AutoUpdateInterval = AutoUpdateInterval;
				MyReactiveObject._config.UiItem.EnableDragDropSort = EnableDragDropSort;
				MyReactiveObject._config.UiItem.DoubleClick2Activate = DoubleClick2Activate;
				MyReactiveObject._config.GuiItem.TrayMenuServersLimit = TrayMenuServersLimit;
				MyReactiveObject._config.UiItem.CurrentFontFamily = CurrentFontFamily;
				MyReactiveObject._config.SpeedTestItem.SpeedTestTimeout = SpeedTestTimeout;
				MyReactiveObject._config.SpeedTestItem.MixedConcurrencyCount = MixedConcurrencyCount;
				MyReactiveObject._config.SpeedTestItem.SpeedTestUrl = SpeedTestUrl;
				MyReactiveObject._config.SpeedTestItem.SpeedPingTestUrl = SpeedPingTestUrl;
				MyReactiveObject._config.SpeedTestItem.UdpTestTarget = UdpTestTarget;
				MyReactiveObject._config.GuiItem.EnableHWA = EnableHWA;
				MyReactiveObject._config.ConstItem.SubConvertUrl = SubConvertUrl;
				MyReactiveObject._config.UiItem.MainGirdOrientation = (EGirdOrientation)MainGirdOrientation;
				MyReactiveObject._config.ConstItem.GeoSourceUrl = GeoFileSourceUrl;
				MyReactiveObject._config.ConstItem.SrsSourceUrl = SrsFileSourceUrl;
				MyReactiveObject._config.ConstItem.RouteRulesTemplateSourceUrl = RoutingRulesSourceUrl;
				MyReactiveObject._config.SpeedTestItem.IPAPIUrl = IPAPIUrl;
				MyReactiveObject._config.GuiItem.RootCertProvider = RootCertProvider;
				MyReactiveObject._config.SystemProxyItem.SystemProxyExceptions = SystemProxyExceptions;
				MyReactiveObject._config.SystemProxyItem.NotProxyLocalAddress = NotProxyLocalAddress;
				MyReactiveObject._config.SystemProxyItem.SystemProxyAdvancedProtocol = SystemProxyAdvancedProtocol;
				MyReactiveObject._config.SystemProxyItem.CustomSystemProxyPacPath = CustomSystemProxyPacPath;
				MyReactiveObject._config.SystemProxyItem.CustomSystemProxyScriptPath = CustomSystemProxyScriptPath;
				MyReactiveObject._config.TunModeItem.AutoRoute = TunAutoRoute;
				MyReactiveObject._config.TunModeItem.StrictRoute = TunStrictRoute;
				MyReactiveObject._config.TunModeItem.Stack = TunStack;
				MyReactiveObject._config.TunModeItem.Mtu = TunMtu;
				MyReactiveObject._config.TunModeItem.EnableIPv6Address = TunEnableIPv6Address;
				MyReactiveObject._config.TunModeItem.IcmpRouting = TunIcmpRouting;
				MyReactiveObject._config.TunModeItem.EnableLegacyProtect = TunEnableLegacyProtect;
				MyReactiveObject._config.TunModeItem.RouteExcludeAddress = Utils.String2List(TunRouteExcludeAddress);
				MyReactiveObject._config.TunModeItem.IPv4Address = TunIPv4Address;
				MyReactiveObject._config.TunModeItem.IPv6Address = TunIPv6Address;
				await SaveCoreType();
				if (await ConfigHandler.SaveConfig(MyReactiveObject._config) == 0)
				{
					await AutoStartupHandler.UpdateTask(MyReactiveObject._config);
					AppManager.Instance.Reset();
					NoticeManager.Instance.Enqueue(needReboot ? ResUI.NeedRebootTips : ResUI.OperationSuccess);
					this.RequestClose?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
				}
				return;
			}
		}
		NoticeManager.Instance.Enqueue(ResUI.FillLocalListeningPort);
	}

	private async Task SaveCoreType()
	{
		for (int i = 1; i <= MyReactiveObject._config.CoreTypeItem.Count; i = checked(i + 1))
		{
			CoreTypeItem coreTypeItem = MyReactiveObject._config.CoreTypeItem[checked(i - 1)];
			_ = string.Empty;
			string value;
			switch ((int)coreTypeItem.ConfigType)
			{
			case 1:
				value = CoreType1;
				break;
			case 2:
				value = CoreType2;
				break;
			case 3:
				value = CoreType3;
				break;
			case 4:
				value = CoreType4;
				break;
			case 5:
				value = CoreType5;
				break;
			case 6:
				value = CoreType6;
				break;
			case 7:
				value = CoreType7;
				break;
			case 9:
				value = CoreType9;
				break;
			case 14:
				value = CoreType14;
				break;
			default:
				continue;
			}
			coreTypeItem.CoreType = Enum.Parse<ECoreType>(value);
		}
		await Task.CompletedTask;
	}
}
