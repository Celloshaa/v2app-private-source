using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using ServiceLib.Common;
using ServiceLib.Enums;

namespace ServiceLib.Models.Dto;

[Serializable]
public class ProfileItemModel : ReactiveObject
{
	[CompilerGenerated]
	private string _003CConnectionState_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private string _003CConnectionEvidence_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private int _003CDelay_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CDelayVal_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CSpeedVal_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CIpInfo_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTodayUp_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTodayDown_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTotalUp_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CTotalDown_003Ek__BackingField;

	public bool IsActive { get; set; }

	public bool IsConnectionCondition { get; set; }

	public string ParentIndexId { get; set; } = string.Empty;

	public string ConnectionStrategyId { get; set; } = string.Empty;

	public string ConnectionStrategyName { get; set; } = string.Empty;

	public string ConfigTypeDisplay
	{
		get
		{
			if (!IsConnectionCondition)
			{
				return ConfigType.ToString();
			}
			return string.Empty;
		}
	}

	public string PortDisplay
	{
		get
		{
			if (!IsConnectionCondition && Port > 0)
			{
				return Port.ToString();
			}
			return string.Empty;
		}
	}

	public bool CanResolveDomains { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConnectionState
	{
		get
		{
			return _003CConnectionState_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CConnectionState_003Ek__BackingField, value, "ConnectionState");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConnectionEvidence
	{
		get
		{
			return _003CConnectionEvidence_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CConnectionEvidence_003Ek__BackingField, value, "ConnectionEvidence");
		}
	}

	public string IndexId { get; set; }

	public EConfigType ConfigType { get; set; }

	public string Remarks { get; set; }

	public string Address { get; set; }

	public int Port { get; set; }

	public string Network { get; set; }

	public string StreamSecurity { get; set; }

	public string Subid { get; set; }

	public string SubRemarks { get; set; }

	public int Sort { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int Delay
	{
		get
		{
			return _003CDelay_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDelay_003Ek__BackingField, value, "Delay");
		}
	}

	public decimal Speed { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string DelayVal
	{
		get
		{
			return _003CDelayVal_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDelayVal_003Ek__BackingField, value, "DelayVal");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string SpeedVal
	{
		get
		{
			return _003CSpeedVal_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSpeedVal_003Ek__BackingField, value, "SpeedVal");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string IpInfo
	{
		get
		{
			return _003CIpInfo_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CIpInfo_003Ek__BackingField, value, "IpInfo");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TodayUp
	{
		get
		{
			return _003CTodayUp_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTodayUp_003Ek__BackingField, value, "TodayUp");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TodayDown
	{
		get
		{
			return _003CTodayDown_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTodayDown_003Ek__BackingField, value, "TodayDown");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TotalUp
	{
		get
		{
			return _003CTotalUp_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTotalUp_003Ek__BackingField, value, "TotalUp");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string TotalDown
	{
		get
		{
			return _003CTotalDown_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CTotalDown_003Ek__BackingField, value, "TotalDown");
		}
	}

	public string GetSummary()
	{
		string text = $"[{ConfigType}] {Remarks}";
		if (!ConfigType.IsComplexType())
		{
			text += $"({Address}:{Port})";
		}
		return text;
	}
}
