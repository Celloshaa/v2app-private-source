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
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class AddServerViewModel : MyReactiveObject, ICloseable
{
	[CompilerGenerated]
	private ProfileItem _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CCoreType_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAllowInsecure_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CMuxEnabled_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCert_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCertTip_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCertSha_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSalamanderPass_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CAlterId_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CPorts_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CUpMbps_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CDownMbps_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHopInterval_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CFlow_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CVmessSecurity_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CVlessEncryption_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSsMethod_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CWgPublicKey_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CWgPresharedKey_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CWgInterfaceAddress_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CWgReserved_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CWgMtu_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CWgDns_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CUot_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCongestionControl_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CInsecureConcurrency_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CNaiveQuic_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHttpHeadersJson_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHy2RealmUrl_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CGeckoMinPacketSize_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CGeckoMaxPacketSize_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CMasquePath_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CMasqueHeaders_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CRawHeaderType_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHost_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CPath_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CXhttpMode_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CXhttpExtra_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CGrpcAuthority_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CGrpcServiceName_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CGrpcMode_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CKcpHeaderType_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CKcpSeed_003Ek__BackingField;

	[CompilerGenerated]
	private int? _003CKcpMtu_003Ek__BackingField;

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
	public bool AllowInsecure
	{
		get
		{
			return _003CAllowInsecure_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAllowInsecure_003Ek__BackingField, value, "AllowInsecure");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool MuxEnabled
	{
		get
		{
			return _003CMuxEnabled_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMuxEnabled_003Ek__BackingField, value, "MuxEnabled");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Cert
	{
		get
		{
			return _003CCert_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCert_003Ek__BackingField, value, "Cert");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CertTip
	{
		get
		{
			return _003CCertTip_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCertTip_003Ek__BackingField, value, "CertTip");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CertSha
	{
		get
		{
			return _003CCertSha_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCertSha_003Ek__BackingField, value, "CertSha");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SalamanderPass
	{
		get
		{
			return _003CSalamanderPass_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSalamanderPass_003Ek__BackingField, value, "SalamanderPass");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int AlterId
	{
		get
		{
			return _003CAlterId_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAlterId_003Ek__BackingField, value, "AlterId");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Ports
	{
		get
		{
			return _003CPorts_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPorts_003Ek__BackingField, value, "Ports");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? UpMbps
	{
		get
		{
			return _003CUpMbps_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUpMbps_003Ek__BackingField, value, "UpMbps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? DownMbps
	{
		get
		{
			return _003CDownMbps_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDownMbps_003Ek__BackingField, value, "DownMbps");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string HopInterval
	{
		get
		{
			return _003CHopInterval_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHopInterval_003Ek__BackingField, value, "HopInterval");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Flow
	{
		get
		{
			return _003CFlow_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFlow_003Ek__BackingField, value, "Flow");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string VmessSecurity
	{
		get
		{
			return _003CVmessSecurity_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVmessSecurity_003Ek__BackingField, value, "VmessSecurity");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string VlessEncryption
	{
		get
		{
			return _003CVlessEncryption_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CVlessEncryption_003Ek__BackingField, value, "VlessEncryption");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SsMethod
	{
		get
		{
			return _003CSsMethod_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSsMethod_003Ek__BackingField, value, "SsMethod");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string WgPublicKey
	{
		get
		{
			return _003CWgPublicKey_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgPublicKey_003Ek__BackingField, value, "WgPublicKey");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string WgPresharedKey
	{
		get
		{
			return _003CWgPresharedKey_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgPresharedKey_003Ek__BackingField, value, "WgPresharedKey");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string WgInterfaceAddress
	{
		get
		{
			return _003CWgInterfaceAddress_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgInterfaceAddress_003Ek__BackingField, value, "WgInterfaceAddress");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string WgReserved
	{
		get
		{
			return _003CWgReserved_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgReserved_003Ek__BackingField, value, "WgReserved");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int WgMtu
	{
		get
		{
			return _003CWgMtu_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgMtu_003Ek__BackingField, value, "WgMtu");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string WgDns
	{
		get
		{
			return _003CWgDns_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CWgDns_003Ek__BackingField, value, "WgDns");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Uot
	{
		get
		{
			return _003CUot_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CUot_003Ek__BackingField, value, "Uot");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CongestionControl
	{
		get
		{
			return _003CCongestionControl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCongestionControl_003Ek__BackingField, value, "CongestionControl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? InsecureConcurrency
	{
		get
		{
			return _003CInsecureConcurrency_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CInsecureConcurrency_003Ek__BackingField, value, "InsecureConcurrency");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool NaiveQuic
	{
		get
		{
			return _003CNaiveQuic_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CNaiveQuic_003Ek__BackingField, value, "NaiveQuic");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string HttpHeadersJson
	{
		get
		{
			return _003CHttpHeadersJson_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHttpHeadersJson_003Ek__BackingField, value, "HttpHeadersJson");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Hy2RealmUrl
	{
		get
		{
			return _003CHy2RealmUrl_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHy2RealmUrl_003Ek__BackingField, value, "Hy2RealmUrl");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int GeckoMinPacketSize
	{
		get
		{
			return _003CGeckoMinPacketSize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGeckoMinPacketSize_003Ek__BackingField, value, "GeckoMinPacketSize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int GeckoMaxPacketSize
	{
		get
		{
			return _003CGeckoMaxPacketSize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGeckoMaxPacketSize_003Ek__BackingField, value, "GeckoMaxPacketSize");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string MasquePath
	{
		get
		{
			return _003CMasquePath_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMasquePath_003Ek__BackingField, value, "MasquePath");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string MasqueHeaders
	{
		get
		{
			return _003CMasqueHeaders_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMasqueHeaders_003Ek__BackingField, value, "MasqueHeaders");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string RawHeaderType
	{
		get
		{
			return _003CRawHeaderType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CRawHeaderType_003Ek__BackingField, value, "RawHeaderType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Host
	{
		get
		{
			return _003CHost_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHost_003Ek__BackingField, value, "Host");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string Path
	{
		get
		{
			return _003CPath_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CPath_003Ek__BackingField, value, "Path");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string XhttpMode
	{
		get
		{
			return _003CXhttpMode_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CXhttpMode_003Ek__BackingField, value, "XhttpMode");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string XhttpExtra
	{
		get
		{
			return _003CXhttpExtra_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CXhttpExtra_003Ek__BackingField, value, "XhttpExtra");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string GrpcAuthority
	{
		get
		{
			return _003CGrpcAuthority_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGrpcAuthority_003Ek__BackingField, value, "GrpcAuthority");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string GrpcServiceName
	{
		get
		{
			return _003CGrpcServiceName_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGrpcServiceName_003Ek__BackingField, value, "GrpcServiceName");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string GrpcMode
	{
		get
		{
			return _003CGrpcMode_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CGrpcMode_003Ek__BackingField, value, "GrpcMode");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string KcpHeaderType
	{
		get
		{
			return _003CKcpHeaderType_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CKcpHeaderType_003Ek__BackingField, value, "KcpHeaderType");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string KcpSeed
	{
		get
		{
			return _003CKcpSeed_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CKcpSeed_003Ek__BackingField, value, "KcpSeed");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int? KcpMtu
	{
		get
		{
			return _003CKcpMtu_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CKcpMtu_003Ek__BackingField, value, "KcpMtu");
		}
	}

	public string TransportHeaderType
	{
		get
		{
			return SelectedSource.GetNetwork() switch
			{
				"raw" => RawHeaderType, 
				"kcp" => KcpHeaderType, 
				"xhttp" => XhttpMode, 
				"grpc" => GrpcMode, 
				_ => string.Empty, 
			};
		}
		set
		{
			switch (SelectedSource.GetNetwork())
			{
			case "raw":
				RawHeaderType = value;
				break;
			case "kcp":
				KcpHeaderType = value;
				break;
			case "xhttp":
				XhttpMode = value;
				break;
			case "grpc":
				GrpcMode = value;
				break;
			}
			this.RaisePropertyChanged("TransportHeaderType");
		}
	}

	public string TransportHost
	{
		get
		{
			return SelectedSource.GetNetwork() switch
			{
				"raw" => Host, 
				"ws" => Host, 
				"httpupgrade" => Host, 
				"xhttp" => Host, 
				"grpc" => GrpcAuthority, 
				_ => string.Empty, 
			};
		}
		set
		{
			switch (SelectedSource.GetNetwork())
			{
			case "raw":
			case "ws":
			case "httpupgrade":
			case "xhttp":
				Host = value;
				break;
			case "grpc":
				GrpcAuthority = value;
				break;
			}
			this.RaisePropertyChanged("TransportHost");
		}
	}

	public string TransportPath
	{
		get
		{
			return SelectedSource.GetNetwork() switch
			{
				"kcp" => KcpSeed, 
				"ws" => Path, 
				"httpupgrade" => Path, 
				"xhttp" => Path, 
				"grpc" => GrpcServiceName, 
				_ => string.Empty, 
			};
		}
		set
		{
			switch (SelectedSource.GetNetwork())
			{
			case "kcp":
				KcpSeed = value;
				break;
			case "ws":
			case "httpupgrade":
			case "xhttp":
				Path = value;
				break;
			case "grpc":
				GrpcServiceName = value;
				break;
			}
			this.RaisePropertyChanged("TransportPath");
		}
	}

	public string TransportExtraText
	{
		get
		{
			if (!(SelectedSource.GetNetwork() == "xhttp"))
			{
				return string.Empty;
			}
			return XhttpExtra;
		}
		set
		{
			if (SelectedSource.GetNetwork() == "xhttp")
			{
				XhttpExtra = value;
			}
			this.RaisePropertyChanged("TransportExtraText");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> FetchCertCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> FetchCertChainCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public AddServerViewModel(ProfileItem profileItem)
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		FetchCertCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await FetchCert();
		});
		FetchCertChainCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await FetchCertChain();
		});
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveServerAsync();
		});
		this.WhenAnyValue((AddServerViewModel x) => x.Cert).Subscribe(delegate
		{
			UpdateCertTip();
		});
		this.WhenAnyValue((AddServerViewModel x) => x.CertSha).Subscribe(delegate
		{
			UpdateCertTip();
		});
		this.WhenAnyValue((AddServerViewModel x) => x.SelectedSource.Network).Subscribe(delegate
		{
			this.RaisePropertyChanged("TransportHeaderType");
			this.RaisePropertyChanged("TransportHost");
			this.RaisePropertyChanged("TransportPath");
			this.RaisePropertyChanged("TransportExtraText");
		});
		this.WhenAnyValue((AddServerViewModel x) => x.Cert).Subscribe(delegate
		{
			UpdateCertSha();
		});
		if (profileItem.IndexId.IsNullOrEmpty())
		{
			profileItem.Network = "raw";
			profileItem.StreamSecurity = "";
			SelectedSource = profileItem;
		}
		else
		{
			SelectedSource = JsonUtils.DeepCopy(profileItem);
		}
		CoreType = SelectedSource?.CoreType?.ToString();
		AllowInsecure = SelectedSource?.GetAllowInsecure() ?? false;
		MuxEnabled = (SelectedSource?.MuxEnabled == true) ?? false;
		Cert = SelectedSource?.Cert ?? string.Empty;
		CertSha = SelectedSource?.CertSha ?? string.Empty;
		ProtocolExtraItem protocolExtraItem = SelectedSource?.GetProtocolExtra() ?? new ProtocolExtraItem();
		TransportExtraItem transportExtraItem = SelectedSource?.GetTransportExtra() ?? new TransportExtraItem();
		Ports = protocolExtraItem.Ports ?? string.Empty;
		AlterId = (int.TryParse(protocolExtraItem.AlterId, out var result) ? result : 0);
		Flow = protocolExtraItem.Flow ?? string.Empty;
		SalamanderPass = protocolExtraItem.SalamanderPass ?? string.Empty;
		UpMbps = protocolExtraItem.UpMbps;
		DownMbps = protocolExtraItem.DownMbps;
		HopInterval = protocolExtraItem.HopInterval ?? string.Empty;
		string? vmessSecurity = protocolExtraItem.VmessSecurity;
		VmessSecurity = ((vmessSecurity != null && !vmessSecurity.IsNullOrEmpty()) ? protocolExtraItem.VmessSecurity : "auto");
		string? vlessEncryption = protocolExtraItem.VlessEncryption;
		VlessEncryption = ((vlessEncryption != null && !vlessEncryption.IsNullOrEmpty()) ? protocolExtraItem.VlessEncryption : "none");
		SsMethod = protocolExtraItem.SsMethod ?? string.Empty;
		WgPublicKey = protocolExtraItem.WgPublicKey ?? string.Empty;
		WgPresharedKey = protocolExtraItem.WgPresharedKey ?? string.Empty;
		WgInterfaceAddress = protocolExtraItem.WgInterfaceAddress ?? string.Empty;
		WgReserved = protocolExtraItem.WgReserved ?? string.Empty;
		WgMtu = protocolExtraItem.WgMtu ?? 1280;
		WgDns = protocolExtraItem.WgDns ?? string.Empty;
		Uot = protocolExtraItem.Uot == true;
		CongestionControl = protocolExtraItem.CongestionControl ?? string.Empty;
		InsecureConcurrency = ((protocolExtraItem.InsecureConcurrency > 0) ? protocolExtraItem.InsecureConcurrency : ((int?)null));
		NaiveQuic = protocolExtraItem.NaiveQuic == true;
		HttpHeadersJson = protocolExtraItem.HttpHeaders ?? string.Empty;
		Hy2RealmUrl = protocolExtraItem.Hy2RealmUrl ?? string.Empty;
		GeckoMinPacketSize = protocolExtraItem.GeckoMinPacketSize.ToInt();
		GeckoMaxPacketSize = protocolExtraItem.GeckoMaxPacketSize.ToInt();
		MasquePath = protocolExtraItem.MasquePath ?? string.Empty;
		MasqueHeaders = protocolExtraItem.MasqueHeaders ?? string.Empty;
		RawHeaderType = transportExtraItem.RawHeaderType ?? "none";
		Host = transportExtraItem.Host ?? string.Empty;
		Path = transportExtraItem.Path ?? string.Empty;
		XhttpMode = transportExtraItem.XhttpMode ?? "auto";
		XhttpExtra = transportExtraItem.XhttpExtra ?? string.Empty;
		GrpcAuthority = transportExtraItem.GrpcAuthority ?? string.Empty;
		GrpcServiceName = transportExtraItem.GrpcServiceName ?? string.Empty;
		GrpcMode = (transportExtraItem.GrpcMode.IsNullOrEmpty() ? "gun" : transportExtraItem.GrpcMode);
		KcpHeaderType = (transportExtraItem.KcpHeaderType.IsNullOrEmpty() ? "none" : transportExtraItem.KcpHeaderType);
		KcpSeed = transportExtraItem.KcpSeed ?? string.Empty;
		KcpMtu = transportExtraItem.KcpMtu;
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
			NoticeManager.Instance.Enqueue(ResUI.FillServerAddress);
			return;
		}
		string text = SelectedSource.Port.ToString();
		if (text.IsNullOrEmpty() || !Utils.IsNumeric(text) || SelectedSource.Port <= 0 || SelectedSource.Port >= 65536)
		{
			NoticeManager.Instance.Enqueue(ResUI.FillCorrectServerPort);
			return;
		}
		if (SelectedSource.ConfigType == EConfigType.Shadowsocks)
		{
			if (SelectedSource.Password.IsNullOrEmpty())
			{
				NoticeManager.Instance.Enqueue(ResUI.FillPassword);
				return;
			}
			if (SsMethod.IsNullOrEmpty())
			{
				NoticeManager.Instance.Enqueue(ResUI.PleaseSelectEncryption);
				return;
			}
		}
		EConfigType configType = SelectedSource.ConfigType;
		if (configType != EConfigType.SOCKS && configType != EConfigType.HTTP && SelectedSource.Password.IsNullOrEmpty())
		{
			NoticeManager.Instance.Enqueue(ResUI.FillUUID);
			return;
		}
		HyRealm realm = null;
		if (!Hy2RealmUrl.IsNullOrEmpty() && !HyRealm.TryParse(Hy2RealmUrl, out realm))
		{
			NoticeManager.Instance.Enqueue(ResUI.InvalidHy2RealmUrl);
			return;
		}
		if (HttpHeadersJson.IsNotEmpty() && JsonUtils.ParseJson(HttpHeadersJson) == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.InvalidHttpOutboundHeaders);
			return;
		}
		SelectedSource.CoreType = (CoreType.IsNullOrEmpty() ? ((ECoreType?)null) : new ECoreType?(Enum.Parse<ECoreType>(CoreType)));
		SelectedSource.AllowInsecure = (AllowInsecure ? "true" : "false");
		SelectedSource.MuxEnabled = MuxEnabled;
		SelectedSource.Cert = (Cert.IsNullOrEmpty() ? string.Empty : Cert);
		SelectedSource.CertSha = (CertSha.IsNullOrEmpty() ? string.Empty : CertSha);
		if (!Global.Networks.Contains(SelectedSource.Network))
		{
			SelectedSource.Network = "raw";
		}
		TransportExtraItem transportExtra = new TransportExtraItem
		{
			RawHeaderType = RawHeaderType.NullIfEmpty(),
			Host = Host.NullIfEmpty(),
			Path = Path.NullIfEmpty(),
			XhttpMode = XhttpMode.NullIfEmpty(),
			XhttpExtra = XhttpExtra.NullIfEmpty(),
			GrpcAuthority = GrpcAuthority.NullIfEmpty(),
			GrpcServiceName = GrpcServiceName.NullIfEmpty(),
			GrpcMode = GrpcMode.NullIfEmpty(),
			KcpHeaderType = KcpHeaderType.NullIfEmpty(),
			KcpSeed = KcpSeed.NullIfEmpty(),
			KcpMtu = ((KcpMtu > 0) ? KcpMtu : ((int?)null))
		};
		SelectedSource.SetProtocolExtra(SelectedSource.GetProtocolExtra()with
		{
			Ports = Ports.NullIfEmpty(),
			AlterId = ((AlterId > 0) ? AlterId.ToString() : null),
			Flow = Flow.NullIfEmpty(),
			SalamanderPass = SalamanderPass.NullIfEmpty(),
			UpMbps = UpMbps,
			DownMbps = DownMbps,
			HopInterval = HopInterval.NullIfEmpty(),
			VmessSecurity = VmessSecurity.NullIfEmpty(),
			VlessEncryption = VlessEncryption.NullIfEmpty(),
			SsMethod = SsMethod.NullIfEmpty(),
			HttpHeaders = ((SelectedSource.ConfigType == EConfigType.HTTP) ? HttpHeadersJson.NullIfEmpty() : null),
			WgPublicKey = WgPublicKey.NullIfEmpty(),
			WgPresharedKey = WgPresharedKey.NullIfEmpty(),
			WgInterfaceAddress = WgInterfaceAddress.NullIfEmpty(),
			WgReserved = WgReserved.NullIfEmpty(),
			WgMtu = ((WgMtu >= 576) ? new int?(WgMtu) : ((int?)null)),
			WgDns = WgDns.NullIfEmpty(),
			Uot = (Uot ? new bool?(true) : ((bool?)null)),
			CongestionControl = CongestionControl.NullIfEmpty(),
			InsecureConcurrency = ((InsecureConcurrency > 0) ? InsecureConcurrency : ((int?)null)),
			NaiveQuic = (NaiveQuic ? new bool?(true) : ((bool?)null)),
			Hy2RealmUrl = realm?.ToUri().NullIfEmpty(),
			GeckoMinPacketSize = ((GeckoMinPacketSize > 0) ? GeckoMinPacketSize.ToString() : null),
			GeckoMaxPacketSize = ((GeckoMaxPacketSize > 0) ? GeckoMaxPacketSize.ToString() : null),
			MasquePath = MasquePath.NullIfEmpty(),
			MasqueHeaders = MasqueHeaders.NullIfEmpty()
		});
		SelectedSource.SetTransportExtra(transportExtra);
		if (await ConfigHandler.AddServer(MyReactiveObject._config, SelectedSource) == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}

	private void UpdateCertTip(string? errorMessage = null)
	{
		CertTip = ((!errorMessage.IsNullOrEmpty()) ? errorMessage : ((Cert.IsNullOrEmpty() && CertSha.IsNullOrEmpty()) ? ResUI.CertNotSet : ResUI.CertSet));
	}

	private void UpdateCertSha()
	{
		if (Cert.IsNullOrEmpty())
		{
			return;
		}
		List<string> list = CertPemManager.ParsePemChain(Cert);
		if (list.Count == 0)
		{
			return;
		}
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			string certSha256Thumbprint = CertPemManager.GetCertSha256Thumbprint(item);
			if (certSha256Thumbprint.IsNullOrEmpty())
			{
				return;
			}
			list2.Add(certSha256Thumbprint);
		}
		CertSha = string.Join(',', list2);
	}

	private async Task FetchCert()
	{
		if (!(SelectedSource.StreamSecurity != "tls"))
		{
			string text = SelectedSource.Address;
			string text2 = SelectedSource.Sni;
			if (text2.IsNullOrEmpty())
			{
				text2 = GetCurrentTransportHost();
			}
			if (text2.IsNullOrEmpty())
			{
				text2 = SelectedSource.Address;
			}
			if (SelectedSource.Port > 0)
			{
				text += $":{SelectedSource.Port}";
			}
			string errorMessage;
			(Cert, errorMessage) = await CertPemManager.Instance.GetCertPemAsync(text, text2, Utils.String2List(SelectedSource.VerifyPeerCertByName));
			UpdateCertTip(errorMessage);
		}
	}

	private async Task FetchCertChain()
	{
		if (!(SelectedSource.StreamSecurity != "tls"))
		{
			string text = SelectedSource.Address;
			string text2 = SelectedSource.Sni;
			if (text2.IsNullOrEmpty())
			{
				text2 = GetCurrentTransportHost();
			}
			if (text2.IsNullOrEmpty())
			{
				text2 = SelectedSource.Address;
			}
			if (SelectedSource.Port > 0)
			{
				text += $":{SelectedSource.Port}";
			}
			(List<string>, string) obj = await CertPemManager.Instance.GetCertChainPemAsync(text, text2, Utils.String2List(SelectedSource.VerifyPeerCertByName));
			List<string> item = obj.Item1;
			string item2 = obj.Item2;
			Cert = CertPemManager.ConcatenatePemChain(item);
			UpdateCertTip(item2);
		}
	}

	private string GetCurrentTransportHost()
	{
		return SelectedSource.GetNetwork() switch
		{
			"raw" => Host, 
			"ws" => Host, 
			"httpupgrade" => Host, 
			"xhttp" => Host, 
			"grpc" => GrpcAuthority, 
			_ => string.Empty, 
		};
	}
}
