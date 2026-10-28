using System;
using System.CodeDom.Compiler;

namespace ReactiveUI.SourceGenerators;

[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
internal sealed class BindableDerivedListAttribute : Attribute
{
	public ReactiveUI.SourceGenerators.PropertyAccessModifier AccessModifier { get; init; }
}
