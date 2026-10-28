using System;
using System.CodeDom.Compiler;

namespace ReactiveUI.SourceGenerators;

[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
internal sealed class ReactiveAttribute : Attribute
{
	public ReactiveUI.SourceGenerators.AccessModifier SetModifier { get; init; }

	public ReactiveUI.SourceGenerators.InheritanceModifier Inheritance { get; init; }

	public bool UseRequired { get; init; }

	public string[]? AlsoNotify { get; }

	public ReactiveAttribute(params string[] alsoNotify)
	{
		AlsoNotify = alsoNotify;
	}
}
