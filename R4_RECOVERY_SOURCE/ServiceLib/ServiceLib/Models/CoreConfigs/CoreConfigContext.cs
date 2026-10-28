using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ServiceLib.Enums;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Entities;

namespace ServiceLib.Models.CoreConfigs;

public record CoreConfigContext
{
	public required ProfileItem Node { get; init; }

	public required ECoreType RunCoreType { get; init; }

	public RoutingItem? RoutingItem { get; init; }

	public DNSItem? RawDnsItem { get; init; }

	public SimpleDNSItem SimpleDnsItem { get; init; } = new SimpleDNSItem();

	public Dictionary<string, ProfileItem> AllProxiesMap { get; init; } = new Dictionary<string, ProfileItem>();

	public Config AppConfig { get; init; } = new Config();

	public FullConfigTemplateItem? FullConfigTemplate { get; init; } = new FullConfigTemplateItem();

	public Dictionary<string, string> CustomOutboundContent { get; init; } = new Dictionary<string, string>();

	public Dictionary<string, string> ServerTestItemMap { get; init; } = new Dictionary<string, string>();

	public bool IsTunEnabled { get; init; }

	public HashSet<string> ProtectDomainList { get; init; } = new HashSet<string>();

	public HashSet<ECoreType> ProtectCoreTypeList { get; init; } = new HashSet<ECoreType>();

	public bool IsWindows { get; init; }

	public bool IsMacOS { get; init; }

	public bool IsLinux { get; init; }

	public bool HasGlobalIPv6Address { get; init; } = true;

	public Dictionary<object, string> CustomOutboundMap { get; init; } = new Dictionary<object, string>();

	[CompilerGenerated]
	[SetsRequiredMembers]
	protected CoreConfigContext(CoreConfigContext original)
	{
		Node = original.Node;
		RunCoreType = original.RunCoreType;
		RoutingItem = original.RoutingItem;
		RawDnsItem = original.RawDnsItem;
		SimpleDnsItem = original.SimpleDnsItem;
		AllProxiesMap = original.AllProxiesMap;
		AppConfig = original.AppConfig;
		FullConfigTemplate = original.FullConfigTemplate;
		CustomOutboundContent = original.CustomOutboundContent;
		ServerTestItemMap = original.ServerTestItemMap;
		IsTunEnabled = original.IsTunEnabled;
		ProtectDomainList = original.ProtectDomainList;
		ProtectCoreTypeList = original.ProtectCoreTypeList;
		IsWindows = original.IsWindows;
		IsMacOS = original.IsMacOS;
		IsLinux = original.IsLinux;
		HasGlobalIPv6Address = original.HasGlobalIPv6Address;
		CustomOutboundMap = original.CustomOutboundMap;
	}

	public CoreConfigContext()
	{
	}
}
