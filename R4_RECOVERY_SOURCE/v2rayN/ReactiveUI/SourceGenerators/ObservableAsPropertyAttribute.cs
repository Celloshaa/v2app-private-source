using System;
using System.CodeDom.Compiler;

namespace ReactiveUI.SourceGenerators;

[GeneratedCode("ReactiveUI.SourceGenerators.ObservableAsPropertyGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
internal sealed class ObservableAsPropertyAttribute : Attribute
{
	public string? PropertyName { get; init; }

	public bool ReadOnly { get; init; } = true;

	public bool UseProtected { get; init; }

	public ReactiveUI.SourceGenerators.InheritanceModifier Inheritance { get; init; }

	public string? InitialValue { get; init; }
}
