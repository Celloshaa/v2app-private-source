using ServiceLib.Models.CoreConfigs;

namespace ServiceLib.Handler.Builder;

public record CoreConfigContextBuilderResult(CoreConfigContext Context, NodeValidatorResult ValidatorResult)
{
	public bool Success => ValidatorResult.Success;
}
