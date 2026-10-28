using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Handler.Fmt;
using ServiceLib.Manager;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class SlipNetViewModel : MyReactiveObject, ICloseable
{
	private CancellationTokenSource? _scanCts;

	[CompilerGenerated]
	private string _003CRemarks_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CRawUri_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CDnsOverride_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CListenHost_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CUtls_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CResolverMode_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CVayRecordType_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private bool _003CScannerUseConfig_003Ek__BackingField = true;

	[CompilerGenerated]
	private string _003CScannerDomain_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerResolverFile_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerSingleIp_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerIps_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerPubKey_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerMode_003Ek__BackingField = "DNSTT";

	[CompilerGenerated]
	private string _003CScannerE2EUrl_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerOutputPath_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScannerOutput_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CStatusText_003Ek__BackingField = "Ready";

	[CompilerGenerated]
	private string _003CConnectCommandPreview_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CScanCommandPreview_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private bool _003CDirect_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CListenPort_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CMaxQuerySize_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CMaxQnameLen_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CSpreadCount_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayRps_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CVayDnsttCompat_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayIdleTimeout_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayKeepalive_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayUdpTimeout_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayMaxLabels_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CVayClientIdSize_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerTimeoutMs_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerConcurrency_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerDnsPort_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CScannerE2E_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CScannerE2EOnly_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerE2EConcurrency_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerE2ETimeoutMs_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerE2EThreshold_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CScannerVerify_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerPrismTimeoutMs_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerProbes_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerThreshold_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerResponseSize_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CScannerPrefilter_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CScannerMaxQuerySize_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CIsScanning_003Ek__BackingField;

	public ProfileItem SelectedSource { get; }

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
	public string RawUri
	{
		get
		{
			return _003CRawUri_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRawUri_003Ek__BackingField, value, "RawUri");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DnsOverride
	{
		get
		{
			return _003CDnsOverride_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDnsOverride_003Ek__BackingField, value, "DnsOverride");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Direct
	{
		get
		{
			return _003CDirect_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDirect_003Ek__BackingField, value, "Direct");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ListenHost
	{
		get
		{
			return _003CListenHost_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CListenHost_003Ek__BackingField, value, "ListenHost");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ListenPort
	{
		get
		{
			return _003CListenPort_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CListenPort_003Ek__BackingField, value, "ListenPort");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Utls
	{
		get
		{
			return _003CUtls_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUtls_003Ek__BackingField, value, "Utls");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? MaxQuerySize
	{
		get
		{
			return _003CMaxQuerySize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMaxQuerySize_003Ek__BackingField, value, "MaxQuerySize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? MaxQnameLen
	{
		get
		{
			return _003CMaxQnameLen_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMaxQnameLen_003Ek__BackingField, value, "MaxQnameLen");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ResolverMode
	{
		get
		{
			return _003CResolverMode_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CResolverMode_003Ek__BackingField, value, "ResolverMode");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? SpreadCount
	{
		get
		{
			return _003CSpreadCount_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpreadCount_003Ek__BackingField, value, "SpreadCount");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string VayRecordType
	{
		get
		{
			return _003CVayRecordType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayRecordType_003Ek__BackingField, value, "VayRecordType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayRps
	{
		get
		{
			return _003CVayRps_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayRps_003Ek__BackingField, value, "VayRps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool VayDnsttCompat
	{
		get
		{
			return _003CVayDnsttCompat_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayDnsttCompat_003Ek__BackingField, value, "VayDnsttCompat");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayIdleTimeout
	{
		get
		{
			return _003CVayIdleTimeout_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayIdleTimeout_003Ek__BackingField, value, "VayIdleTimeout");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayKeepalive
	{
		get
		{
			return _003CVayKeepalive_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayKeepalive_003Ek__BackingField, value, "VayKeepalive");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayUdpTimeout
	{
		get
		{
			return _003CVayUdpTimeout_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayUdpTimeout_003Ek__BackingField, value, "VayUdpTimeout");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayMaxLabels
	{
		get
		{
			return _003CVayMaxLabels_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayMaxLabels_003Ek__BackingField, value, "VayMaxLabels");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? VayClientIdSize
	{
		get
		{
			return _003CVayClientIdSize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVayClientIdSize_003Ek__BackingField, value, "VayClientIdSize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ScannerUseConfig
	{
		get
		{
			return _003CScannerUseConfig_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerUseConfig_003Ek__BackingField, value, "ScannerUseConfig");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerDomain
	{
		get
		{
			return _003CScannerDomain_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerDomain_003Ek__BackingField, value, "ScannerDomain");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerResolverFile
	{
		get
		{
			return _003CScannerResolverFile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerResolverFile_003Ek__BackingField, value, "ScannerResolverFile");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerSingleIp
	{
		get
		{
			return _003CScannerSingleIp_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerSingleIp_003Ek__BackingField, value, "ScannerSingleIp");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerIps
	{
		get
		{
			return _003CScannerIps_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerIps_003Ek__BackingField, value, "ScannerIps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerTimeoutMs
	{
		get
		{
			return _003CScannerTimeoutMs_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerTimeoutMs_003Ek__BackingField, value, "ScannerTimeoutMs");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerConcurrency
	{
		get
		{
			return _003CScannerConcurrency_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerConcurrency_003Ek__BackingField, value, "ScannerConcurrency");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerDnsPort
	{
		get
		{
			return _003CScannerDnsPort_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerDnsPort_003Ek__BackingField, value, "ScannerDnsPort");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ScannerE2E
	{
		get
		{
			return _003CScannerE2E_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2E_003Ek__BackingField, value, "ScannerE2E");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ScannerE2EOnly
	{
		get
		{
			return _003CScannerE2EOnly_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2EOnly_003Ek__BackingField, value, "ScannerE2EOnly");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerPubKey
	{
		get
		{
			return _003CScannerPubKey_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerPubKey_003Ek__BackingField, value, "ScannerPubKey");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerMode
	{
		get
		{
			return _003CScannerMode_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerMode_003Ek__BackingField, value, "ScannerMode");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerE2EConcurrency
	{
		get
		{
			return _003CScannerE2EConcurrency_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2EConcurrency_003Ek__BackingField, value, "ScannerE2EConcurrency");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerE2ETimeoutMs
	{
		get
		{
			return _003CScannerE2ETimeoutMs_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2ETimeoutMs_003Ek__BackingField, value, "ScannerE2ETimeoutMs");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerE2EUrl
	{
		get
		{
			return _003CScannerE2EUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2EUrl_003Ek__BackingField, value, "ScannerE2EUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerE2EThreshold
	{
		get
		{
			return _003CScannerE2EThreshold_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerE2EThreshold_003Ek__BackingField, value, "ScannerE2EThreshold");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ScannerVerify
	{
		get
		{
			return _003CScannerVerify_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerVerify_003Ek__BackingField, value, "ScannerVerify");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerPrismTimeoutMs
	{
		get
		{
			return _003CScannerPrismTimeoutMs_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerPrismTimeoutMs_003Ek__BackingField, value, "ScannerPrismTimeoutMs");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerProbes
	{
		get
		{
			return _003CScannerProbes_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerProbes_003Ek__BackingField, value, "ScannerProbes");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerThreshold
	{
		get
		{
			return _003CScannerThreshold_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerThreshold_003Ek__BackingField, value, "ScannerThreshold");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerResponseSize
	{
		get
		{
			return _003CScannerResponseSize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerResponseSize_003Ek__BackingField, value, "ScannerResponseSize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ScannerPrefilter
	{
		get
		{
			return _003CScannerPrefilter_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerPrefilter_003Ek__BackingField, value, "ScannerPrefilter");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? ScannerMaxQuerySize
	{
		get
		{
			return _003CScannerMaxQuerySize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerMaxQuerySize_003Ek__BackingField, value, "ScannerMaxQuerySize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerOutputPath
	{
		get
		{
			return _003CScannerOutputPath_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerOutputPath_003Ek__BackingField, value, "ScannerOutputPath");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScannerOutput
	{
		get
		{
			return _003CScannerOutput_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScannerOutput_003Ek__BackingField, value, "ScannerOutput");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string StatusText
	{
		get
		{
			return _003CStatusText_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CStatusText_003Ek__BackingField, value, "StatusText");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsScanning
	{
		get
		{
			return _003CIsScanning_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIsScanning_003Ek__BackingField, value, "IsScanning");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConnectCommandPreview
	{
		get
		{
			return _003CConnectCommandPreview_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CConnectCommandPreview_003Ek__BackingField, value, "ConnectCommandPreview");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ScanCommandPreview
	{
		get
		{
			return _003CScanCommandPreview_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CScanCommandPreview_003Ek__BackingField, value, "ScanCommandPreview");
		}
	}

	public string MaskedUri => SlipNetFmt.MaskUri(RawUri);

	public string CliVersionLabel => "SlipNet CLI v2.5.5 · pinned original core";

	public IReadOnlyList<string> ResolverModes { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "", "fast", "reliable" });

	public IReadOnlyList<string> VayRecordTypes { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[10] { "", "txt", "cname", "a", "aaaa", "mx", "ns", "srv", "null", "caa" });

	public IReadOnlyList<string> ScannerModes { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "DNSTT", "NoizDNS", "VayDNS" });

	public string CliHelpText => "Connect: --dns, --direct, --port, --host, --utls, --max-query-size/-mqs, --max-qname-len/-mqn,\n--resolver-mode, --spread-count, --vaydns-record-type, --vaydns-rps, --vaydns-dnstt-compat,\n--vaydns-idle-timeout, --vaydns-keepalive, --vaydns-udp-timeout, --vaydns-max-labels,\n--vaydns-client-id-size, --version, --help.\n\nScan: --domain or --config, --ips or --ip, --timeout, --concurrency, --port, --e2e, --e2e-only,\n--pubkey, --noizdns, --vaydns, --e2e-concurrency, --e2e-timeout, --e2e-url, --e2e-threshold,\n--verify, --prism-timeout, --probes, --threshold, --response-size, --prefilter,\n--max-query-size/-mqs, --output.\n\nBlank advanced values are omitted so SlipNet's own v2.5.5 defaults remain authoritative.\nThe normal Scan action uses the current opaque profile and the pinned bundled resolver repository.";

	public event EventHandler? RequestClose;

	public SlipNetViewModel(ProfileItem profileItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		SelectedSource = (profileItem.IndexId.IsNullOrEmpty() ? profileItem : JsonUtils.DeepCopy(profileItem));
		SelectedSource.ConfigType = EConfigType.SlipNet;
		SelectedSource.CoreType = ECoreType.Xray;
		Remarks = (SelectedSource.Remarks.IsNullOrEmpty() ? "SlipNet" : SelectedSource.Remarks);
		RawUri = SelectedSource.Address;
		ProtocolExtraItem protocolExtra = SelectedSource.GetProtocolExtra();
		DnsOverride = protocolExtra.SlipNetDns ?? string.Empty;
		Direct = protocolExtra.SlipNetDirect == true;
		ListenHost = protocolExtra.SlipNetHost ?? string.Empty;
		ListenPort = protocolExtra.SlipNetPort;
		Utls = protocolExtra.SlipNetUtls ?? string.Empty;
		MaxQuerySize = protocolExtra.SlipNetMaxQuerySize;
		MaxQnameLen = protocolExtra.SlipNetMaxQnameLen;
		ResolverMode = protocolExtra.SlipNetResolverMode ?? string.Empty;
		SpreadCount = protocolExtra.SlipNetSpreadCount;
		VayRecordType = protocolExtra.SlipNetVayRecordType ?? string.Empty;
		VayRps = protocolExtra.SlipNetVayRps;
		VayDnsttCompat = protocolExtra.SlipNetVayDnsttCompat == true;
		VayIdleTimeout = protocolExtra.SlipNetVayIdleTimeout;
		VayKeepalive = protocolExtra.SlipNetVayKeepalive;
		VayUdpTimeout = protocolExtra.SlipNetVayUdpTimeout;
		VayMaxLabels = protocolExtra.SlipNetVayMaxLabels;
		VayClientIdSize = protocolExtra.SlipNetVayClientIdSize;
		this.WhenAnyValue((SlipNetViewModel x) => x.RawUri).Subscribe(delegate
		{
			this.RaisePropertyChanged("MaskedUri");
		});
		base.Changed.Where(delegate(IReactivePropertyChangedEventArgs<IReactiveObject> change)
		{
			string propertyName = change.PropertyName;
			switch (propertyName)
			{
			default:
				return !(propertyName == "IsScanning");
			case "ConnectCommandPreview":
			case "ScanCommandPreview":
			case "StatusText":
			case "ScannerOutput":
				return false;
			}
		}).Subscribe(delegate
		{
			RefreshCommandPreviews();
		});
		RefreshCommandPreviews();
	}

	public async Task<bool> SaveAsync()
	{
		if (!TryBuildProfile(out ProfileItem profile, out string error))
		{
			StatusText = error;
			return false;
		}
		SelectedSource.Remarks = profile.Remarks;
		SelectedSource.Address = profile.Address;
		SelectedSource.SetProtocolExtra(profile.GetProtocolExtra());
		if (await ConfigHandler.AddSlipNetServer(MyReactiveObject._config, SelectedSource) != 0)
		{
			StatusText = "SlipNet profile could not be saved.";
			return false;
		}
		StatusText = "SlipNet profile saved.";
		NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
		this.RequestClose?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public async Task<SlipNetScanResult> RunScannerAsync()
	{
		if (!TryBuildProfile(out ProfileItem profile, out string error))
		{
			throw new InvalidOperationException(error);
		}
		SlipNetScanOptions options = BuildScanOptions();
		if (!TryValidateScan(options, out string error2))
		{
			throw new InvalidOperationException(error2);
		}
		_scanCts?.Dispose();
		_scanCts = new CancellationTokenSource();
		IsScanning = true;
		ScannerOutput = string.Empty;
		StatusText = "SlipNet scanner running with the original v2.5.5 CLI…";
		try
		{
			SlipNetScanResult slipNetScanResult = await SlipNetManager.Instance.ScanAsync(profile, options, delegate(string line)
			{
				RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
				{
					ScannerOutput = (ScannerOutput.IsNullOrEmpty() ? line : (ScannerOutput + Environment.NewLine + line));
				});
				return Task.CompletedTask;
			}, _scanCts.Token);
			ScannerOutput = slipNetScanResult.Output;
			StatusText = slipNetScanResult.Message;
			return slipNetScanResult;
		}
		finally
		{
			IsScanning = false;
		}
	}

	public async Task CancelScannerAsync()
	{
		_scanCts?.Cancel();
		await SlipNetManager.Instance.CancelScanAsync();
		StatusText = "SlipNet scanner cancelled.";
	}

	internal SlipNetScanOptions BuildScanOptions()
	{
		return new SlipNetScanOptions
		{
			UseConfig = ScannerUseConfig,
			Domain = ScannerDomain.TrimEx().NullIfEmpty(),
			ResolverFile = ScannerResolverFile.TrimEx().NullIfEmpty(),
			ResolverIp = ScannerSingleIp.TrimEx().NullIfEmpty(),
			ResolverIps = ScannerIps.TrimEx().NullIfEmpty(),
			TimeoutMs = ScannerTimeoutMs,
			Concurrency = ScannerConcurrency,
			DnsPort = ScannerDnsPort,
			E2E = ScannerE2E,
			E2EOnly = ScannerE2EOnly,
			PublicKey = ScannerPubKey.TrimEx().NullIfEmpty(),
			NoizDns = (ScannerMode == "NoizDNS"),
			VayDns = (ScannerMode == "VayDNS"),
			E2EConcurrency = ScannerE2EConcurrency,
			E2ETimeoutMs = ScannerE2ETimeoutMs,
			E2EUrl = ScannerE2EUrl.TrimEx().NullIfEmpty(),
			E2EThreshold = ScannerE2EThreshold,
			Verify = ScannerVerify,
			PrismTimeoutMs = ScannerPrismTimeoutMs,
			Probes = ScannerProbes,
			Threshold = ScannerThreshold,
			ResponseSize = ScannerResponseSize,
			Prefilter = ScannerPrefilter,
			MaxQuerySize = ScannerMaxQuerySize,
			OutputPath = ScannerOutputPath.TrimEx().NullIfEmpty()
		};
	}

	internal bool TryBuildProfile(out ProfileItem profile, out string error)
	{
		profile = JsonUtils.DeepCopy(SelectedSource);
		error = string.Empty;
		string text = RawUri.TrimEx();
		if (!SlipNetFmt.IsSupportedUri(text))
		{
			error = "Enter a valid slipnet:// or slipnet-enc:// configuration.";
			return false;
		}
		string text2 = Remarks.TrimEx();
		if (text2.IsNullOrEmpty())
		{
			error = "Remarks are required.";
			return false;
		}
		int? listenPort;
		if (ListenPort.HasValue)
		{
			listenPort = ListenPort;
			if (listenPort.HasValue)
			{
				int valueOrDefault = listenPort.GetValueOrDefault();
				if (valueOrDefault > 0 && valueOrDefault < 65536)
				{
					goto IL_008b;
				}
			}
			error = "Local SOCKS port must be between 1 and 65535.";
			return false;
		}
		goto IL_008b;
		IL_008b:
		if (MaxQuerySize.HasValue && MaxQuerySize < 50)
		{
			error = "Max query size must be at least 50 bytes.";
			return false;
		}
		if (MaxQnameLen.HasValue && MaxQnameLen < 10)
		{
			error = "Max qname length must be at least 10.";
			return false;
		}
		bool flag = ResolverMode.IsNotEmpty();
		if (flag)
		{
			string resolverMode = ResolverMode;
			bool flag2 = ((resolverMode == "fast" || resolverMode == "reliable") ? true : false);
			flag = !flag2;
		}
		if (flag)
		{
			error = "Resolver mode must be fast or reliable.";
			return false;
		}
		if (SpreadCount.HasValue)
		{
			switch (SpreadCount)
			{
			default:
				error = "Spread count must be between 1 and 5.";
				return false;
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
				break;
			}
		}
		if (VayRecordType.IsNotEmpty() && !VayRecordTypes.Contains(VayRecordType))
		{
			error = "VayDNS record type is not supported by SlipNet v2.5.5.";
			return false;
		}
		listenPort = VayRps;
		if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
		{
			listenPort = VayIdleTimeout;
			if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
			{
				listenPort = VayKeepalive;
				if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
				{
					listenPort = VayUdpTimeout;
					if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
					{
						listenPort = VayMaxLabels;
						if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
						{
							listenPort = VayClientIdSize;
							if (!listenPort.HasValue || listenPort.GetValueOrDefault() >= 0)
							{
								profile.Remarks = text2;
								profile.Address = text;
								profile.ConfigType = EConfigType.SlipNet;
								profile.CoreType = ECoreType.Xray;
								profile.SetProtocolExtra(profile.GetProtocolExtra()with
								{
									SlipNetDns = DnsOverride.TrimEx().NullIfEmpty(),
									SlipNetDirect = (Direct ? new bool?(true) : ((bool?)null)),
									SlipNetHost = ListenHost.TrimEx().NullIfEmpty(),
									SlipNetPort = ListenPort,
									SlipNetUtls = Utls.TrimEx().NullIfEmpty(),
									SlipNetMaxQuerySize = MaxQuerySize,
									SlipNetMaxQnameLen = MaxQnameLen,
									SlipNetResolverMode = ResolverMode.TrimEx().NullIfEmpty(),
									SlipNetSpreadCount = SpreadCount,
									SlipNetVayRecordType = VayRecordType.TrimEx().NullIfEmpty(),
									SlipNetVayRps = VayRps,
									SlipNetVayDnsttCompat = (VayDnsttCompat ? new bool?(true) : ((bool?)null)),
									SlipNetVayIdleTimeout = VayIdleTimeout,
									SlipNetVayKeepalive = VayKeepalive,
									SlipNetVayUdpTimeout = VayUdpTimeout,
									SlipNetVayMaxLabels = VayMaxLabels,
									SlipNetVayClientIdSize = VayClientIdSize
								});
								return true;
							}
						}
					}
				}
			}
		}
		error = "VayDNS numeric overrides cannot be negative.";
		return false;
	}

	internal bool TryValidateScan(SlipNetScanOptions options, out string error)
	{
		error = string.Empty;
		if (!options.UseConfig && options.Domain.IsNullOrEmpty())
		{
			error = "Enter a tunnel domain or use the current SlipNet profile.";
			return false;
		}
		if (checked(0 + (options.ResolverFile.IsNotEmpty() ? 1 : 0) + (options.ResolverIp.IsNotEmpty() ? 1 : 0) + (options.ResolverIps.IsNotEmpty() ? 1 : 0)) > 1)
		{
			error = "Use only one resolver override: file, single IP, or pasted IP list.";
			return false;
		}
		if (options.ResolverFile.IsNotEmpty() && !File.Exists(options.ResolverFile))
		{
			error = "The custom resolver file does not exist.";
			return false;
		}
		if (options.ResolverIp.IsNotEmpty() && !IPAddress.TryParse(options.ResolverIp, out IPAddress _))
		{
			error = "The single resolver override is not a valid IP address.";
			return false;
		}
		if (options.ResolverIps.IsNotEmpty() && SlipNetManager.ParseResolverIps(options.ResolverIps).Count == 0)
		{
			error = "The pasted resolver list contains no valid IP addresses.";
			return false;
		}
		if (!PositiveOrNull(options.TimeoutMs) || !PositiveOrNull(options.Concurrency) || !PortOrNull(options.DnsPort) || !PositiveOrNull(options.E2EConcurrency) || !PositiveOrNull(options.E2ETimeoutMs) || !PositiveOrNull(options.PrismTimeoutMs) || !PositiveOrNull(options.Probes) || !PositiveOrNull(options.Threshold))
		{
			error = "Timeout, concurrency, port, probe, and threshold overrides must be positive values.";
			return false;
		}
		if (options.E2EThreshold.HasValue)
		{
			switch (options.E2EThreshold)
			{
			default:
				error = "E2E threshold must be between 0 and 6.";
				return false;
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 5:
			case 6:
				break;
			}
		}
		int? responseSize;
		if (options.ResponseSize.HasValue && options.ResponseSize != 0)
		{
			responseSize = options.ResponseSize;
			if (responseSize.HasValue)
			{
				int valueOrDefault = responseSize.GetValueOrDefault();
				if (valueOrDefault >= 200 && valueOrDefault <= 4096)
				{
					goto IL_01d7;
				}
			}
			error = "Response size must be 0 or between 200 and 4096.";
			return false;
		}
		goto IL_01d7;
		IL_01d7:
		if (options.MaxQuerySize.HasValue && options.MaxQuerySize < 50)
		{
			error = "Scanner max query size must be at least 50 bytes.";
			return false;
		}
		if (options.E2E && options.E2EOnly)
		{
			error = "Choose either E2E or E2E-only, not both.";
			return false;
		}
		if (!options.UseConfig && (options.E2E || options.E2EOnly || options.Verify) && options.PublicKey.IsNullOrEmpty())
		{
			error = "A public key is required for E2E/Prism when scanning by domain instead of --config.";
			return false;
		}
		responseSize = options.Probes;
		if (responseSize.HasValue && responseSize.GetValueOrDefault() > 0)
		{
			responseSize = options.Threshold;
			if (responseSize.HasValue && responseSize.GetValueOrDefault() > 0 && options.Threshold > options.Probes)
			{
				error = "Prism threshold cannot exceed the number of probes.";
				return false;
			}
		}
		return true;
	}

	private void RefreshCommandPreviews()
	{
		try
		{
			if (!TryBuildProfile(out ProfileItem profile, out string _))
			{
				profile = JsonUtils.DeepCopy(SelectedSource);
				profile.Address = RawUri.TrimEx();
				profile.Remarks = Remarks.TrimEx();
				profile.SetProtocolExtra(profile.GetProtocolExtra()with
				{
					SlipNetDns = DnsOverride.TrimEx().NullIfEmpty(),
					SlipNetDirect = (Direct ? new bool?(true) : ((bool?)null)),
					SlipNetHost = ListenHost.TrimEx().NullIfEmpty(),
					SlipNetPort = ListenPort,
					SlipNetUtls = Utls.TrimEx().NullIfEmpty(),
					SlipNetMaxQuerySize = MaxQuerySize,
					SlipNetMaxQnameLen = MaxQnameLen,
					SlipNetResolverMode = ResolverMode.TrimEx().NullIfEmpty(),
					SlipNetSpreadCount = SpreadCount,
					SlipNetVayRecordType = VayRecordType.TrimEx().NullIfEmpty(),
					SlipNetVayRps = VayRps,
					SlipNetVayDnsttCompat = (VayDnsttCompat ? new bool?(true) : ((bool?)null)),
					SlipNetVayIdleTimeout = VayIdleTimeout,
					SlipNetVayKeepalive = VayKeepalive,
					SlipNetVayUdpTimeout = VayUdpTimeout,
					SlipNetVayMaxLabels = VayMaxLabels,
					SlipNetVayClientIdSize = VayClientIdSize
				});
			}
			ConnectCommandPreview = SlipNetManager.BuildConnectCommandPreview(profile);
			ScanCommandPreview = SlipNetManager.BuildScanCommandPreview(profile, BuildScanOptions());
		}
		catch
		{
			ConnectCommandPreview = "slipnet <invalid connect options>";
			ScanCommandPreview = "slipnet scan <invalid scan options>";
		}
	}

	private static bool PositiveOrNull(int? value)
	{
		if (!value.HasValue || value.GetValueOrDefault() > 0)
		{
			return true;
		}
		return false;
	}

	private static bool PortOrNull(int? value)
	{
		if (value.HasValue)
		{
			int valueOrDefault = value.GetValueOrDefault();
			if (valueOrDefault <= 0 || valueOrDefault >= 65536)
			{
				return false;
			}
		}
		return true;
	}
}
