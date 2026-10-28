using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using ServiceLib.Enums;

namespace ServiceLib.Models.Dto;

public class CheckUpdateModel : ReactiveObject
{
	[CompilerGenerated]
	private string? _003CRemarks_003Ek__BackingField;

	public bool? IsSelected { get; set; }

	public bool IsCheckPreRelease { get; set; }

	public bool ShowCheckPreRelease { get; set; }

	public ECoreType? CoreType { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Remarks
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

	public string? FileName { get; set; }

	public bool? IsFinished { get; set; }

	public bool IsGeoFile { get; set; }

	public string CoreTypeForStorage
	{
		get
		{
			object obj;
			if (!IsGeoFile)
			{
				obj = CoreType?.ToString();
				if (obj == null)
				{
					return "";
				}
			}
			else
			{
				obj = "GeoFiles";
			}
			return (string)obj;
		}
	}
}
