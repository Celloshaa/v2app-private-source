using System;
using System.CodeDom.Compiler;
using Splat;

namespace ReactiveUI.SourceGenerators;

internal static class ReactiveUISourceGeneratorsExtensions
{
	[GeneratedCode("ReactiveUI.SourceGenerators.IViewForGenerator", "3.0.0.0")]
	public static void RegisterViewsForViewModelsSourceGenerated(this IMutableDependencyResolver resolver)
	{
		if (resolver == null)
		{
			throw new ArgumentNullException("resolver");
		}
	}
}
