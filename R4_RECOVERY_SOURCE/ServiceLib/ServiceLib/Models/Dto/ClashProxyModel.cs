using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace ServiceLib.Models.Dto;

[Serializable]
public class ClashProxyModel : ReactiveObject
{
	[CompilerGenerated]
	private int _003CDelay_003Ek__BackingField;

	[CompilerGenerated]
	private string? _003CDelayName_003Ek__BackingField;

	public string Name { get; set; }

	public string Type { get; set; }

	public string? Now { get; set; }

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

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? DelayName
	{
		get
		{
			return _003CDelayName_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CDelayName_003Ek__BackingField, value, "DelayName");
		}
	}

	public bool IsActive { get; set; }
}
