using System;
using System.CodeDom.Compiler;

namespace ReactiveUI.SourceGenerators;

[GeneratedCode("ReactiveUI.SourceGenerators.IViewForGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class IViewForAttribute<T> : Attribute
{
	public ReactiveUI.SourceGenerators.SplatRegistrationType RegistrationType { get; init; }

	public ReactiveUI.SourceGenerators.SplatRegistrationType ViewModelRegistrationType { get; init; }
}
[GeneratedCode("ReactiveUI.SourceGenerators.IViewForGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class IViewForAttribute : Attribute
{
	public ReactiveUI.SourceGenerators.SplatRegistrationType RegistrationType { get; init; }

	public ReactiveUI.SourceGenerators.SplatRegistrationType ViewModelRegistrationType { get; init; }

	public IViewForAttribute(string? viewModelType)
	{
	}
}
