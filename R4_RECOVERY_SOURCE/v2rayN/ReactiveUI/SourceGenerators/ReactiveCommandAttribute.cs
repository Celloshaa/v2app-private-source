using System;
using System.CodeDom.Compiler;

namespace ReactiveUI.SourceGenerators;

[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveCommandGenerator", "3.0.0.0")]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
internal sealed class ReactiveCommandAttribute : Attribute
{
	public string? CanExecute { get; init; }

	public string? OutputScheduler { get; init; }

	public bool RunInBackground { get; init; }

	public ReactiveUI.SourceGenerators.PropertyAccessModifier AccessModifier { get; init; }
}
