using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using ServiceLib.Enums;
using ServiceLib.Models.Dto;

namespace ServiceLib;

public class Global
{
	public const string AppName = "v2rayN";

	public const string GithubUrl = "https://github.com";

	public const string GithubApiUrl = "https://api.github.com/repos";

	public const string GeoUrl = "https://github.com/Loyalsoldier/v2ray-rules-dat/releases/latest/download/{0}.dat";

	public const string SingboxRulesetUrl = "https://raw.githubusercontent.com/2dust/sing-box-rules/rule-set-{0}/{1}.srs";

	public const string PromotionUrl = "aHR0cHM6Ly85LjIzNDQ1Ni54eXovYWJjLmh0bWw=";

	public const string ConfigFileName = "guiNConfig.json";

	public const string CoreConfigFileName = "config.json";

	public const string CorePreConfigFileName = "configPre.json";

	public const string CoreSpeedtestConfigFileName = "configTest{0}.json";

	public const string ClashMixinConfigFileName = "Mixin.yaml";

	public const string NamespaceSample = "ServiceLib.Sample.";

	public const string V2raySampleClient = "ServiceLib.Sample.SampleClientConfig";

	public const string SingboxSampleClient = "ServiceLib.Sample.SingboxSampleClientConfig";

	public const string V2raySampleHttpRequestFileName = "ServiceLib.Sample.SampleHttpRequest";

	public const string V2raySampleHttpResponseFileName = "ServiceLib.Sample.SampleHttpResponse";

	public const string V2raySampleInbound = "ServiceLib.Sample.SampleInbound";

	public const string V2raySampleOutbound = "ServiceLib.Sample.SampleOutbound";

	public const string V2raySampleTunInbound = "ServiceLib.Sample.SampleTunInbound";

	public const string V2raySampleTunRules = "ServiceLib.Sample.SampleTunRules";

	public const string SingboxSampleOutbound = "ServiceLib.Sample.SingboxSampleOutbound";

	public const string CustomRoutingFileName = "ServiceLib.Sample.custom_routing_";

	public const string TunSingboxDNSFileName = "ServiceLib.Sample.tun_singbox_dns";

	public const string TunSingboxInboundFileName = "ServiceLib.Sample.tun_singbox_inbound";

	public const string TunSingboxRulesFileName = "ServiceLib.Sample.tun_singbox_rules";

	public const string DNSV2rayNormalFileName = "ServiceLib.Sample.dns_v2ray_normal";

	public const string DNSSingboxNormalFileName = "ServiceLib.Sample.dns_singbox_normal";

	public const string ClashMixinYaml = "ServiceLib.Sample.clash_mixin_yaml";

	public const string ClashTunYaml = "ServiceLib.Sample.clash_tun_yaml";

	public const string LinuxAutostartConfig = "ServiceLib.Sample.linux_autostart_config";

	public const string PacFileName = "ServiceLib.Sample.pac";

	public const string ProxySetOSXShellFileName = "ServiceLib.Sample.proxy_set_osx_sh";

	public const string ProxySetLinuxShellFileName = "ServiceLib.Sample.proxy_set_linux_sh";

	public const string KillAsSudoOSXShellFileName = "ServiceLib.Sample.kill_as_sudo_osx_sh";

	public const string KillAsSudoLinuxShellFileName = "ServiceLib.Sample.kill_as_sudo_linux_sh";

	public const string SingboxFakeIPFilterFileName = "ServiceLib.Sample.singbox_fakeip_filter";

	public const string ChromeRootCertFileName = "ServiceLib.Sample.chrome_roots_pem";

	public const string MozillaRootCertFileName = "ServiceLib.Sample.mozilla_roots_pem";

	public const string ChromeRootProvider = "chrome";

	public const string MozillaRootProvider = "mozilla";

	public const string DefaultSecurity = "auto";

	public const string DefaultNetwork = "raw";

	public const string RawHeaderHttp = "http";

	public const string None = "none";

	public const string RawNetworkAlias = "tcp";

	public const string DefaultXhttpMode = "auto";

	public const string ProxyTag = "proxy";

	public const string DirectTag = "direct";

	public const string BlockTag = "block";

	public const string DnsOutboundTag = "dns";

	public const string DnsTag = "dns-module";

	public const string DirectDnsTag = "direct-dns";

	public const string BalancerTagSuffix = "-balancer";

	public const string StreamSecurity = "tls";

	public const string StreamSecurityReality = "reality";

	public const string Loopback = "127.0.0.1";

	public const string InboundAPIProtocol = "dokodemo-door";

	public const string HttpProtocol = "http://";

	public const string HttpsProtocol = "https://";

	public const string SocksProtocol = "socks://";

	public const string Socks5Protocol = "socks5://";

	public const string InnerUriProtocol = "v2rayn://";

	public const string SlipNetProtocolShare = "slipnet://";

	public const string SlipNetEncryptedProtocolShare = "slipnet-enc://";

	public const string AsIs = "AsIs";

	public const string IPIfNonMatch = "IPIfNonMatch";

	public const string IPOnDemand = "IPOnDemand";

	public const string GeoSitePrefix = "geosite:";

	public const string GeoIPPrefix = "geoip:";

	public const string UserEMail = "t@t.tt";

	public const string AutoRunRegPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	public const string AutoRunName = "v2rayNAutoRun";

	public const string SystemProxyExceptionsWindows = "localhost;127.*;10.*;172.16.*;172.17.*;172.18.*;172.19.*;172.20.*;172.21.*;172.22.*;172.23.*;172.24.*;172.25.*;172.26.*;172.27.*;172.28.*;172.29.*;172.30.*;172.31.*;192.168.*";

	public const string SystemProxyExceptionsLinux = "localhost,127.0.0.0/8,::1";

	public const string RoutingRuleComma = "<COMMA>";

	public const string GrpcGunMode = "gun";

	public const string GrpcMultiMode = "multi";

	public const int MaxPort = 65536;

	public const int MinFontSize = 8;

	public const int MinFontSizeCount = 13;

	public const string RebootAs = "rebootas";

	public const string AvaAssets = "avares://v2rayN/Assets/";

	public const string LocalAppData = "V2RAYN_LOCAL_APPLICATION_DATA_V2";

	public const string V2RayLocalAsset = "V2RAY_LOCATION_ASSET";

	public const string XrayLocalAsset = "XRAY_LOCATION_ASSET";

	public const string XrayLocalCert = "XRAY_LOCATION_CERT";

	public const int SpeedTestPageSize = 1000;

	public const int SpeedTestConcurrencyCountMin = 10;

	public const string LinuxBash = "/bin/bash";

	public const string StringTrue = "true";

	public const string StringFalse = "false";

	public const int SqliteMaxBatchSize = 10000;

	public static readonly TimeSpan LocalFetch = TimeSpan.FromSeconds(5L);

	public static readonly TimeSpan DirectFetch = TimeSpan.FromSeconds(10L);

	public static readonly TimeSpan ProxyFetch = TimeSpan.FromSeconds(30L);

	public static readonly TimeSpan DirectDownloadConnect = TimeSpan.FromSeconds(5L);

	public static readonly TimeSpan ProxyDownloadConnect = TimeSpan.FromSeconds(10L);

	public const string SingboxDirectDNSTagPrefix = "direct-dns-";

	public const string SingboxRemoteDNSTagPrefix = "remote-dns-";

	public const string SingboxDirectDNSTag = "direct-dns-1";

	public const string SingboxRemoteDNSTag = "remote-dns-1";

	public const string SingboxDirectDNSTagTemplate = "direct-dns-{0}";

	public const string SingboxRemoteDNSTagTemplate = "remote-dns-{0}";

	public const string SingboxLocalDNSTag = "local-local";

	public const string SingboxHostsDNSTag = "hosts-dns";

	public const string SingboxFakeDNSTag = "fake-dns";

	public const string SingboxSrsDownloadHttpClientTag = "srs-download-http-client";

	public const int Hysteria2DefaultHopInt = 30;

	public const string PolicyGroupExcludeKeywords = "剩余|过期|到期|重置|[Rr]emaining|[Ee]xpir|[Rr]eset";

	public const string PolicyGroupDefaultAllFilter = "^(?!.*(?:剩余|过期|到期|重置|[Rr]emaining|[Ee]xpir|[Rr]eset)).*$";

	public static readonly List<string> PolicyGroupDefaultFilterList;

	public static readonly List<string> IEProxyProtocols;

	public static readonly List<string> SubConvertUrls;

	public static readonly List<string> SubConvertConfig;

	public static readonly List<string> SubConvertTargets;

	public static readonly List<string> SpeedTestUrls;

	public static readonly List<string> SpeedPingTestUrls;

	public static readonly List<string> GeoFilesSources;

	public static readonly List<string> SingboxRulesetSources;

	public static readonly List<string> RoutingRulesSources;

	public static readonly List<string> DNSTemplateSources;

	public static readonly Dictionary<string, string> RawHttpUserAgentTexts;

	public const string Hysteria2ProtocolShare = "hy2://";

	public const string Hysteria2RealmProtocolShare = "hysteria2+realm://";

	public const string Hysteria2HttpRealmProtocolShare = "hysteria2+realm+http://";

	public const string NaiveHttpsProtocolShare = "naive+https://";

	public const string NaiveQuicProtocolShare = "naive+quic://";

	public const string SOCKS5Protocol = "socks5://";

	public const string SOCKS4Protocol = "socks4://";

	public static readonly Dictionary<EConfigType, string> ProtocolShares;

	public static readonly Dictionary<EConfigType, string> ProtocolTypes;

	public static readonly List<string> VmessSecurities;

	public static readonly List<string> SsSecurities;

	public static readonly List<string> SsSecuritiesInXray;

	public static readonly List<string> SsSecuritiesInSingbox;

	public static readonly List<string> Flows;

	public static readonly List<string> Networks;

	public static readonly List<string> KcpHeaderTypes;

	public static readonly Dictionary<string, string> KcpHeaderMaskMap;

	public static readonly List<string> CoreTypes;

	public static readonly HashSet<EConfigType> XraySupportConfigType;

	public static readonly HashSet<EConfigType> SingboxSupportConfigType;

	public static readonly HashSet<EConfigType> SingboxOnlyConfigType;

	public static readonly List<string> DomainStrategies;

	public static readonly List<string> DomainStrategies4Sbox;

	public static readonly List<string> Fingerprints;

	public static readonly List<string> FragmentPacketsOptions;

	public static readonly List<string> UserAgent;

	public static readonly List<string> XhttpMode;

	public static readonly List<string> DomainStrategy;

	public static readonly List<string> DomainDirectDNSAddress;

	public static readonly List<string> DomainRemoteDNSAddress;

	public static readonly List<string> DomainPureIPDNSAddress;

	public static readonly List<LanguageOption> LanguageOptions;

	public static readonly List<string> Languages;

	public static readonly List<string> Alpns;

	public static readonly List<string> LogLevels;

	public static readonly Dictionary<string, string> LogLevelColors;

	public static readonly List<string> InboundTags;

	public static readonly List<string> RuleProtocols;

	public static readonly List<string> RuleNetworks;

	public static readonly List<string> destOverrideProtocols;

	public static readonly List<int> TunMtus;

	public static readonly List<string> TunStacks;

	public static readonly List<string> PresetMsgFilters;

	public static readonly List<string> SingboxMuxs;

	public static readonly List<string> TuicCongestionControls;

	public static readonly List<string> NaiveCongestionControls;

	public static readonly List<string> allowSelectType;

	public static readonly List<string> notAllowTestType;

	public static readonly List<string> proxyVehicleType;

	public static readonly Dictionary<ECoreType, string> CoreUrls;

	public static readonly List<string> OtherGeoUrls;

	public static readonly List<string> IPAPIUrls;

	public static readonly List<string> UdpTestTargets;

	public static readonly List<string> DefaultRealmStunList;

	public static readonly List<string> OutboundTags;

	public static readonly Dictionary<string, List<string>> PredefinedHosts;

	public static readonly List<string> ExpectedIPs;

	public static readonly List<string> TunIcmpRoutingPolicies;

	public static readonly List<string> FakeIPRanges;

	public static readonly List<string> RootCertProviders;

	public static readonly IReadOnlyList<string> TunIPv4Address;

	public static readonly IReadOnlyList<string> TunIPv6Address;

	static Global()
	{
		int num = 4;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		int num2 = 0;
		span[num2] = "^(?!.*(?:剩余|过期|到期|重置|[Rr]emaining|[Ee]xpir|[Rr]eset)).*$";
		num2++;
		span[num2] = "^.*(?:[×xX✕*]\\s*0\\.[0-9]+|0\\.[0-9]+\\s*[×xX✕*倍]).*$";
		num2++;
		span[num2] = "^(?!.*(?:剩余|过期|到期|重置|[Rr]emaining|[Ee]xpir|[Rr]eset)).*(?:专线|IPLC|IEPL|中转).*$";
		num2++;
		span[num2] = "^(?!.*(?:剩余|过期|到期|重置|[Rr]emaining|[Ee]xpir|[Rr]eset)).*(?:日本|\\\\b[Jj][Pp]\\\\b|\ud83c\uddef\ud83c\uddf5|[Jj]apan).*$";
		PolicyGroupDefaultFilterList = list;
		num2 = 5;
		List<string> list2 = new List<string>(num2);
		CollectionsMarshal.SetCount(list2, num2);
		Span<string> span2 = CollectionsMarshal.AsSpan(list2);
		num = 0;
		span2[num] = "{ip}:{http_port}";
		num++;
		span2[num] = "socks={ip}:{socks_port}";
		num++;
		span2[num] = "http={ip}:{http_port};https={ip}:{http_port};ftp={ip}:{http_port};socks={ip}:{socks_port}";
		num++;
		span2[num] = "http=http://{ip}:{http_port};https=http://{ip}:{http_port}";
		num++;
		span2[num] = "";
		IEProxyProtocols = list2;
		num = 4;
		List<string> list3 = new List<string>(num);
		CollectionsMarshal.SetCount(list3, num);
		Span<string> span3 = CollectionsMarshal.AsSpan(list3);
		num2 = 0;
		span3[num2] = "https://sub.xeton.dev/sub?url={0}";
		num2++;
		span3[num2] = "https://api.dler.io/sub?url={0}";
		num2++;
		span3[num2] = "http://127.0.0.1:25500/sub?url={0}";
		num2++;
		span3[num2] = "";
		SubConvertUrls = list3;
		num2 = 1;
		List<string> list4 = new List<string>(num2);
		CollectionsMarshal.SetCount(list4, num2);
		Span<string> span4 = CollectionsMarshal.AsSpan(list4);
		num = 0;
		span4[num] = "https://raw.githubusercontent.com/ACL4SSR/ACL4SSR/master/Clash/config/ACL4SSR_Online.ini";
		SubConvertConfig = list4;
		num = 5;
		List<string> list5 = new List<string>(num);
		CollectionsMarshal.SetCount(list5, num);
		Span<string> span5 = CollectionsMarshal.AsSpan(list5);
		num2 = 0;
		span5[num2] = "";
		num2++;
		span5[num2] = "mixed";
		num2++;
		span5[num2] = "v2ray";
		num2++;
		span5[num2] = "clash";
		num2++;
		span5[num2] = "ss";
		SubConvertTargets = list5;
		num2 = 7;
		List<string> list6 = new List<string>(num2);
		CollectionsMarshal.SetCount(list6, num2);
		Span<string> span6 = CollectionsMarshal.AsSpan(list6);
		num = 0;
		span6[num] = "https://cachefly.cachefly.net/50mb.test";
		num++;
		span6[num] = "https://cachefly.cachefly.net/100mb.test";
		num++;
		span6[num] = "https://cachefly.cachefly.net/1mb.test";
		num++;
		span6[num] = "https://cachefly.cachefly.net/10mb.test";
		num++;
		span6[num] = "https://speed.cloudflare.com/__down?bytes=10000000";
		num++;
		span6[num] = "https://speed.cloudflare.com/__down?bytes=50000000";
		num++;
		span6[num] = "https://speed.cloudflare.com/__down?bytes=99999999";
		SpeedTestUrls = list6;
		num = 6;
		List<string> list7 = new List<string>(num);
		CollectionsMarshal.SetCount(list7, num);
		Span<string> span7 = CollectionsMarshal.AsSpan(list7);
		num2 = 0;
		span7[num2] = "https://www.google.com/generate_204";
		num2++;
		span7[num2] = "https://www.youtube.com/generate_204";
		num2++;
		span7[num2] = "https://www.googlevideo.com/generate_204";
		num2++;
		span7[num2] = "https://www.gstatic.com/generate_204";
		num2++;
		span7[num2] = "https://www.apple.com/library/test/success.html";
		num2++;
		span7[num2] = "http://www.msftconnecttest.com/connecttest.txt";
		SpeedPingTestUrls = list7;
		num2 = 3;
		List<string> list8 = new List<string>(num2);
		CollectionsMarshal.SetCount(list8, num2);
		Span<string> span8 = CollectionsMarshal.AsSpan(list8);
		num = 0;
		span8[num] = "";
		num++;
		span8[num] = "https://github.com/runetfreedom/russia-v2ray-rules-dat/releases/latest/download/{0}.dat";
		num++;
		span8[num] = "https://github.com/Chocolate4U/Iran-v2ray-rules/releases/latest/download/{0}.dat";
		GeoFilesSources = list8;
		num = 3;
		List<string> list9 = new List<string>(num);
		CollectionsMarshal.SetCount(list9, num);
		Span<string> span9 = CollectionsMarshal.AsSpan(list9);
		num2 = 0;
		span9[num2] = "";
		num2++;
		span9[num2] = "https://raw.githubusercontent.com/runetfreedom/russia-v2ray-rules-dat/release/sing-box/rule-set-{0}/{1}.srs";
		num2++;
		span9[num2] = "https://raw.githubusercontent.com/chocolate4u/Iran-sing-box-rules/rule-set/{1}.srs";
		SingboxRulesetSources = list9;
		num2 = 3;
		List<string> list10 = new List<string>(num2);
		CollectionsMarshal.SetCount(list10, num2);
		Span<string> span10 = CollectionsMarshal.AsSpan(list10);
		num = 0;
		span10[num] = "";
		num++;
		span10[num] = "https://raw.githubusercontent.com/runetfreedom/russia-v2ray-custom-routing-list/main/v2rayN/template.json";
		num++;
		span10[num] = "https://raw.githubusercontent.com/Chocolate4U/Iran-v2ray-rules/main/v2rayN/template.json";
		RoutingRulesSources = list10;
		num = 3;
		List<string> list11 = new List<string>(num);
		CollectionsMarshal.SetCount(list11, num);
		Span<string> span11 = CollectionsMarshal.AsSpan(list11);
		num2 = 0;
		span11[num2] = "";
		num2++;
		span11[num2] = "https://raw.githubusercontent.com/runetfreedom/russia-v2ray-custom-routing-list/main/v2rayN/";
		num2++;
		span11[num2] = "https://raw.githubusercontent.com/Chocolate4U/Iran-v2ray-rules/main/v2rayN/";
		DNSTemplateSources = list11;
		RawHttpUserAgentTexts = new Dictionary<string, string>
		{
			{ "chrome", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/92.0.4515.131 Safari/537.36" },
			{ "firefox", "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:90.0) Gecko/20100101 Firefox/90.0" },
			{ "safari", "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/14.1.1 Safari/605.1.15" },
			{ "edge", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36 Edg/91.0.864.70" },
			{ "none", "" },
			{ "golang", "Go-http-client/1.1" },
			{ "curl", "curl/7.68.0" }
		};
		ProtocolShares = new Dictionary<EConfigType, string>
		{
			{
				EConfigType.VMess,
				"vmess://"
			},
			{
				EConfigType.Shadowsocks,
				"ss://"
			},
			{
				EConfigType.SOCKS,
				"socks://"
			},
			{
				EConfigType.VLESS,
				"vless://"
			},
			{
				EConfigType.Trojan,
				"trojan://"
			},
			{
				EConfigType.Hysteria2,
				"hysteria2://"
			},
			{
				EConfigType.TUIC,
				"tuic://"
			},
			{
				EConfigType.WireGuard,
				"wireguard://"
			},
			{
				EConfigType.Anytls,
				"anytls://"
			},
			{
				EConfigType.Naive,
				"naive://"
			},
			{
				EConfigType.SlipNet,
				"slipnet://"
			}
		};
		ProtocolTypes = new Dictionary<EConfigType, string>
		{
			{
				EConfigType.VMess,
				"vmess"
			},
			{
				EConfigType.Shadowsocks,
				"shadowsocks"
			},
			{
				EConfigType.SOCKS,
				"socks"
			},
			{
				EConfigType.HTTP,
				"http"
			},
			{
				EConfigType.VLESS,
				"vless"
			},
			{
				EConfigType.Trojan,
				"trojan"
			},
			{
				EConfigType.Hysteria2,
				"hysteria2"
			},
			{
				EConfigType.TUIC,
				"tuic"
			},
			{
				EConfigType.WireGuard,
				"wireguard"
			},
			{
				EConfigType.Anytls,
				"anytls"
			},
			{
				EConfigType.Naive,
				"naive"
			},
			{
				EConfigType.MASQUE,
				"masque"
			},
			{
				EConfigType.SlipNet,
				"slipnet"
			}
		};
		num2 = 5;
		List<string> list12 = new List<string>(num2);
		CollectionsMarshal.SetCount(list12, num2);
		Span<string> span12 = CollectionsMarshal.AsSpan(list12);
		num = 0;
		span12[num] = "aes-128-gcm";
		num++;
		span12[num] = "chacha20-poly1305";
		num++;
		span12[num] = "auto";
		num++;
		span12[num] = "none";
		num++;
		span12[num] = "zero";
		VmessSecurities = list12;
		num = 6;
		List<string> list13 = new List<string>(num);
		CollectionsMarshal.SetCount(list13, num);
		Span<string> span13 = CollectionsMarshal.AsSpan(list13);
		num2 = 0;
		span13[num2] = "aes-256-gcm";
		num2++;
		span13[num2] = "aes-128-gcm";
		num2++;
		span13[num2] = "chacha20-poly1305";
		num2++;
		span13[num2] = "chacha20-ietf-poly1305";
		num2++;
		span13[num2] = "none";
		num2++;
		span13[num2] = "plain";
		SsSecurities = list13;
		num2 = 11;
		List<string> list14 = new List<string>(num2);
		CollectionsMarshal.SetCount(list14, num2);
		Span<string> span14 = CollectionsMarshal.AsSpan(list14);
		num = 0;
		span14[num] = "aes-256-gcm";
		num++;
		span14[num] = "aes-128-gcm";
		num++;
		span14[num] = "chacha20-poly1305";
		num++;
		span14[num] = "chacha20-ietf-poly1305";
		num++;
		span14[num] = "xchacha20-poly1305";
		num++;
		span14[num] = "xchacha20-ietf-poly1305";
		num++;
		span14[num] = "none";
		num++;
		span14[num] = "plain";
		num++;
		span14[num] = "2022-blake3-aes-128-gcm";
		num++;
		span14[num] = "2022-blake3-aes-256-gcm";
		num++;
		span14[num] = "2022-blake3-chacha20-poly1305";
		SsSecuritiesInXray = list14;
		num = 18;
		List<string> list15 = new List<string>(num);
		CollectionsMarshal.SetCount(list15, num);
		Span<string> span15 = CollectionsMarshal.AsSpan(list15);
		num2 = 0;
		span15[num2] = "aes-256-gcm";
		num2++;
		span15[num2] = "aes-192-gcm";
		num2++;
		span15[num2] = "aes-128-gcm";
		num2++;
		span15[num2] = "chacha20-ietf-poly1305";
		num2++;
		span15[num2] = "xchacha20-ietf-poly1305";
		num2++;
		span15[num2] = "none";
		num2++;
		span15[num2] = "2022-blake3-aes-128-gcm";
		num2++;
		span15[num2] = "2022-blake3-aes-256-gcm";
		num2++;
		span15[num2] = "2022-blake3-chacha20-poly1305";
		num2++;
		span15[num2] = "aes-128-ctr";
		num2++;
		span15[num2] = "aes-192-ctr";
		num2++;
		span15[num2] = "aes-256-ctr";
		num2++;
		span15[num2] = "aes-128-cfb";
		num2++;
		span15[num2] = "aes-192-cfb";
		num2++;
		span15[num2] = "aes-256-cfb";
		num2++;
		span15[num2] = "rc4-md5";
		num2++;
		span15[num2] = "chacha20-ietf";
		num2++;
		span15[num2] = "xchacha20";
		SsSecuritiesInSingbox = list15;
		num2 = 3;
		List<string> list16 = new List<string>(num2);
		CollectionsMarshal.SetCount(list16, num2);
		Span<string> span16 = CollectionsMarshal.AsSpan(list16);
		num = 0;
		span16[num] = "";
		num++;
		span16[num] = "xtls-rprx-vision";
		num++;
		span16[num] = "xtls-rprx-vision-udp443";
		Flows = list16;
		num = 6;
		List<string> list17 = new List<string>(num);
		CollectionsMarshal.SetCount(list17, num);
		Span<string> span17 = CollectionsMarshal.AsSpan(list17);
		num2 = 0;
		span17[num2] = "raw";
		num2++;
		span17[num2] = "xhttp";
		num2++;
		span17[num2] = "kcp";
		num2++;
		span17[num2] = "grpc";
		num2++;
		span17[num2] = "ws";
		num2++;
		span17[num2] = "httpupgrade";
		Networks = list17;
		num2 = 6;
		List<string> list18 = new List<string>(num2);
		CollectionsMarshal.SetCount(list18, num2);
		Span<string> span18 = CollectionsMarshal.AsSpan(list18);
		num = 0;
		span18[num] = "srtp";
		num++;
		span18[num] = "utp";
		num++;
		span18[num] = "wechat-video";
		num++;
		span18[num] = "dtls";
		num++;
		span18[num] = "wireguard";
		num++;
		span18[num] = "dns";
		KcpHeaderTypes = list18;
		KcpHeaderMaskMap = new Dictionary<string, string>
		{
			{ "srtp", "srtp" },
			{ "utp", "utp" },
			{ "wechat-video", "wechat" },
			{ "dtls", "dtls" },
			{ "wireguard", "wireguard" },
			{ "dns", "dns" }
		};
		num = 2;
		List<string> list19 = new List<string>(num);
		CollectionsMarshal.SetCount(list19, num);
		Span<string> span19 = CollectionsMarshal.AsSpan(list19);
		num2 = 0;
		span19[num2] = "Xray";
		num2++;
		span19[num2] = "sing_box";
		CoreTypes = list19;
		XraySupportConfigType = new HashSet<EConfigType>
		{
			EConfigType.VMess,
			EConfigType.VLESS,
			EConfigType.Shadowsocks,
			EConfigType.Trojan,
			EConfigType.Hysteria2,
			EConfigType.WireGuard,
			EConfigType.MASQUE,
			EConfigType.SOCKS,
			EConfigType.HTTP
		};
		SingboxSupportConfigType = new HashSet<EConfigType>
		{
			EConfigType.VMess,
			EConfigType.VLESS,
			EConfigType.Shadowsocks,
			EConfigType.Trojan,
			EConfigType.Hysteria2,
			EConfigType.TUIC,
			EConfigType.Anytls,
			EConfigType.Naive,
			EConfigType.WireGuard,
			EConfigType.MASQUE,
			EConfigType.SOCKS,
			EConfigType.HTTP
		};
		SingboxOnlyConfigType = SingboxSupportConfigType.Except(XraySupportConfigType).ToHashSet();
		num2 = 3;
		List<string> list20 = new List<string>(num2);
		CollectionsMarshal.SetCount(list20, num2);
		Span<string> span20 = CollectionsMarshal.AsSpan(list20);
		num = 0;
		span20[num] = "AsIs";
		num++;
		span20[num] = "IPIfNonMatch";
		num++;
		span20[num] = "IPOnDemand";
		DomainStrategies = list20;
		num = 5;
		List<string> list21 = new List<string>(num);
		CollectionsMarshal.SetCount(list21, num);
		Span<string> span21 = CollectionsMarshal.AsSpan(list21);
		num2 = 0;
		span21[num2] = "";
		num2++;
		span21[num2] = "prefer_ipv4";
		num2++;
		span21[num2] = "prefer_ipv6";
		num2++;
		span21[num2] = "ipv4_only";
		num2++;
		span21[num2] = "ipv6_only";
		DomainStrategies4Sbox = list21;
		num2 = 11;
		List<string> list22 = new List<string>(num2);
		CollectionsMarshal.SetCount(list22, num2);
		Span<string> span22 = CollectionsMarshal.AsSpan(list22);
		num = 0;
		span22[num] = "chrome";
		num++;
		span22[num] = "firefox";
		num++;
		span22[num] = "safari";
		num++;
		span22[num] = "ios";
		num++;
		span22[num] = "android";
		num++;
		span22[num] = "edge";
		num++;
		span22[num] = "360";
		num++;
		span22[num] = "qq";
		num++;
		span22[num] = "random";
		num++;
		span22[num] = "randomized";
		num++;
		span22[num] = "";
		Fingerprints = list22;
		num = 6;
		List<string> list23 = new List<string>(num);
		CollectionsMarshal.SetCount(list23, num);
		Span<string> span23 = CollectionsMarshal.AsSpan(list23);
		num2 = 0;
		span23[num2] = "tlshello";
		num2++;
		span23[num2] = "1-1";
		num2++;
		span23[num2] = "1-2";
		num2++;
		span23[num2] = "1-3";
		num2++;
		span23[num2] = "1-4";
		num2++;
		span23[num2] = "1-5";
		FragmentPacketsOptions = list23;
		num2 = 5;
		List<string> list24 = new List<string>(num2);
		CollectionsMarshal.SetCount(list24, num2);
		Span<string> span24 = CollectionsMarshal.AsSpan(list24);
		num = 0;
		span24[num] = "chrome";
		num++;
		span24[num] = "firefox";
		num++;
		span24[num] = "edge";
		num++;
		span24[num] = "curl";
		num++;
		span24[num] = "golang";
		UserAgent = list24;
		num = 4;
		List<string> list25 = new List<string>(num);
		CollectionsMarshal.SetCount(list25, num);
		Span<string> span25 = CollectionsMarshal.AsSpan(list25);
		num2 = 0;
		span25[num2] = "auto";
		num2++;
		span25[num2] = "packet-up";
		num2++;
		span25[num2] = "stream-up";
		num2++;
		span25[num2] = "stream-one";
		XhttpMode = list25;
		num2 = 7;
		List<string> list26 = new List<string>(num2);
		CollectionsMarshal.SetCount(list26, num2);
		Span<string> span26 = CollectionsMarshal.AsSpan(list26);
		num = 0;
		span26[num] = "AsIs";
		num++;
		span26[num] = "UseIP";
		num++;
		span26[num] = "UseIPv4v6";
		num++;
		span26[num] = "UseIPv6v4";
		num++;
		span26[num] = "UseIPv4";
		num++;
		span26[num] = "UseIPv6";
		num++;
		span26[num] = "";
		DomainStrategy = list26;
		num = 7;
		List<string> list27 = new List<string>(num);
		CollectionsMarshal.SetCount(list27, num);
		Span<string> span27 = CollectionsMarshal.AsSpan(list27);
		num2 = 0;
		span27[num2] = "119.29.29.29";
		num2++;
		span27[num2] = "223.5.5.5";
		num2++;
		span27[num2] = "119.29.29.29,223.5.5.5,https://doh.pub/dns-query";
		num2++;
		span27[num2] = "https://doh.pub/dns-query";
		num2++;
		span27[num2] = "https://dns.alidns.com/dns-query";
		num2++;
		span27[num2] = "https://doh.pub/dns-query,https://dns.alidns.com/dns-query";
		num2++;
		span27[num2] = "localhost";
		DomainDirectDNSAddress = list27;
		num2 = 12;
		List<string> list28 = new List<string>(num2);
		CollectionsMarshal.SetCount(list28, num2);
		Span<string> span28 = CollectionsMarshal.AsSpan(list28);
		num = 0;
		span28[num] = "https://cloudflare-dns.com/dns-query";
		num++;
		span28[num] = "https://dns.google/dns-query";
		num++;
		span28[num] = "https://cloudflare-dns.com/dns-query,https://dns.google/dns-query,8.8.8.8";
		num++;
		span28[num] = "https://dns.cloudflare.com/dns-query";
		num++;
		span28[num] = "https://doh.dns.sb/dns-query";
		num++;
		span28[num] = "https://doh.opendns.com/dns-query";
		num++;
		span28[num] = "https://common.dot.dns.yandex.net/dns-query";
		num++;
		span28[num] = "8.8.8.8";
		num++;
		span28[num] = "1.1.1.1";
		num++;
		span28[num] = "185.222.222.222";
		num++;
		span28[num] = "208.67.222.222";
		num++;
		span28[num] = "77.88.8.8";
		DomainRemoteDNSAddress = list28;
		num = 3;
		List<string> list29 = new List<string>(num);
		CollectionsMarshal.SetCount(list29, num);
		Span<string> span29 = CollectionsMarshal.AsSpan(list29);
		num2 = 0;
		span29[num2] = "119.29.29.29";
		num2++;
		span29[num2] = "223.5.5.5";
		num2++;
		span29[num2] = "localhost";
		DomainPureIPDNSAddress = list29;
		num2 = 9;
		List<LanguageOption> list30 = new List<LanguageOption>(num2);
		CollectionsMarshal.SetCount(list30, num2);
		Span<LanguageOption> span30 = CollectionsMarshal.AsSpan(list30);
		num = 0;
		span30[num] = new LanguageOption("zh-Hans", "简体中文");
		num++;
		span30[num] = new LanguageOption("zh-Hant", "繁體中文");
		num++;
		span30[num] = new LanguageOption("en", "English");
		num++;
		span30[num] = new LanguageOption("fa", "فارسی");
		num++;
		span30[num] = new LanguageOption("fr", "Français");
		num++;
		span30[num] = new LanguageOption("ru", "Русский");
		num++;
		span30[num] = new LanguageOption("hu", "Magyar");
		num++;
		span30[num] = new LanguageOption("id", "Bahasa Indonesia");
		num++;
		span30[num] = new LanguageOption("az", "Azərbaycan dili");
		LanguageOptions = list30;
		Languages = LanguageOptions.Select((LanguageOption t) => t.Value).ToList();
		num = 7;
		List<string> list31 = new List<string>(num);
		CollectionsMarshal.SetCount(list31, num);
		Span<string> span31 = CollectionsMarshal.AsSpan(list31);
		num2 = 0;
		span31[num2] = "h3";
		num2++;
		span31[num2] = "h2";
		num2++;
		span31[num2] = "http/1.1";
		num2++;
		span31[num2] = "h3,h2";
		num2++;
		span31[num2] = "h2,http/1.1";
		num2++;
		span31[num2] = "h3,h2,http/1.1";
		num2++;
		span31[num2] = "";
		Alpns = list31;
		num2 = 5;
		List<string> list32 = new List<string>(num2);
		CollectionsMarshal.SetCount(list32, num2);
		Span<string> span32 = CollectionsMarshal.AsSpan(list32);
		num = 0;
		span32[num] = "debug";
		num++;
		span32[num] = "info";
		num++;
		span32[num] = "warning";
		num++;
		span32[num] = "error";
		num++;
		span32[num] = "none";
		LogLevels = list32;
		LogLevelColors = new Dictionary<string, string>
		{
			{ "debug", "#6C757D" },
			{ "info", "#2ECC71" },
			{ "warning", "#FFA500" },
			{ "error", "#E74C3C" }
		};
		num = 4;
		List<string> list33 = new List<string>(num);
		CollectionsMarshal.SetCount(list33, num);
		Span<string> span33 = CollectionsMarshal.AsSpan(list33);
		num2 = 0;
		span33[num2] = "tun";
		num2++;
		span33[num2] = "socks";
		num2++;
		span33[num2] = "socks2";
		num2++;
		span33[num2] = "socks3";
		InboundTags = list33;
		num2 = 4;
		List<string> list34 = new List<string>(num2);
		CollectionsMarshal.SetCount(list34, num2);
		Span<string> span34 = CollectionsMarshal.AsSpan(list34);
		num = 0;
		span34[num] = "http";
		num++;
		span34[num] = "tls";
		num++;
		span34[num] = "quic";
		num++;
		span34[num] = "bittorrent";
		RuleProtocols = list34;
		num = 4;
		List<string> list35 = new List<string>(num);
		CollectionsMarshal.SetCount(list35, num);
		Span<string> span35 = CollectionsMarshal.AsSpan(list35);
		num2 = 0;
		span35[num2] = "";
		num2++;
		span35[num2] = "tcp";
		num2++;
		span35[num2] = "udp";
		num2++;
		span35[num2] = "tcp,udp";
		RuleNetworks = list35;
		num2 = 3;
		List<string> list36 = new List<string>(num2);
		CollectionsMarshal.SetCount(list36, num2);
		Span<string> span36 = CollectionsMarshal.AsSpan(list36);
		num = 0;
		span36[num] = "http";
		num++;
		span36[num] = "tls";
		num++;
		span36[num] = "quic";
		destOverrideProtocols = list36;
		num = 6;
		List<int> list37 = new List<int>(num);
		CollectionsMarshal.SetCount(list37, num);
		Span<int> span37 = CollectionsMarshal.AsSpan(list37);
		num2 = 0;
		span37[num2] = 1280;
		num2++;
		span37[num2] = 1408;
		num2++;
		span37[num2] = 1500;
		num2++;
		span37[num2] = 4064;
		num2++;
		span37[num2] = 9000;
		num2++;
		span37[num2] = 65535;
		TunMtus = list37;
		num2 = 3;
		List<string> list38 = new List<string>(num2);
		CollectionsMarshal.SetCount(list38, num2);
		Span<string> span38 = CollectionsMarshal.AsSpan(list38);
		num = 0;
		span38[num] = "gvisor";
		num++;
		span38[num] = "system";
		num++;
		span38[num] = "mixed";
		TunStacks = list38;
		num = 4;
		List<string> list39 = new List<string>(num);
		CollectionsMarshal.SetCount(list39, num);
		Span<string> span39 = CollectionsMarshal.AsSpan(list39);
		num2 = 0;
		span39[num2] = "proxy";
		num2++;
		span39[num2] = "direct";
		num2++;
		span39[num2] = "block";
		num2++;
		span39[num2] = "";
		PresetMsgFilters = list39;
		num2 = 4;
		List<string> list40 = new List<string>(num2);
		CollectionsMarshal.SetCount(list40, num2);
		Span<string> span40 = CollectionsMarshal.AsSpan(list40);
		num = 0;
		span40[num] = "h2mux";
		num++;
		span40[num] = "smux";
		num++;
		span40[num] = "yamux";
		num++;
		span40[num] = "";
		SingboxMuxs = list40;
		num = 3;
		List<string> list41 = new List<string>(num);
		CollectionsMarshal.SetCount(list41, num);
		Span<string> span41 = CollectionsMarshal.AsSpan(list41);
		num2 = 0;
		span41[num2] = "cubic";
		num2++;
		span41[num2] = "new_reno";
		num2++;
		span41[num2] = "bbr";
		TuicCongestionControls = list41;
		num2 = 4;
		List<string> list42 = new List<string>(num2);
		CollectionsMarshal.SetCount(list42, num2);
		Span<string> span42 = CollectionsMarshal.AsSpan(list42);
		num = 0;
		span42[num] = "bbr";
		num++;
		span42[num] = "bbr2";
		num++;
		span42[num] = "cubic";
		num++;
		span42[num] = "reno";
		NaiveCongestionControls = list42;
		num = 4;
		List<string> list43 = new List<string>(num);
		CollectionsMarshal.SetCount(list43, num);
		Span<string> span43 = CollectionsMarshal.AsSpan(list43);
		num2 = 0;
		span43[num2] = "selector";
		num2++;
		span43[num2] = "urltest";
		num2++;
		span43[num2] = "loadbalance";
		num2++;
		span43[num2] = "fallback";
		allowSelectType = list43;
		num2 = 8;
		List<string> list44 = new List<string>(num2);
		CollectionsMarshal.SetCount(list44, num2);
		Span<string> span44 = CollectionsMarshal.AsSpan(list44);
		num = 0;
		span44[num] = "selector";
		num++;
		span44[num] = "urltest";
		num++;
		span44[num] = "direct";
		num++;
		span44[num] = "reject";
		num++;
		span44[num] = "compatible";
		num++;
		span44[num] = "pass";
		num++;
		span44[num] = "loadbalance";
		num++;
		span44[num] = "fallback";
		notAllowTestType = list44;
		num = 2;
		List<string> list45 = new List<string>(num);
		CollectionsMarshal.SetCount(list45, num);
		Span<string> span45 = CollectionsMarshal.AsSpan(list45);
		num2 = 0;
		span45[num2] = "file";
		num2++;
		span45[num2] = "http";
		proxyVehicleType = list45;
		CoreUrls = new Dictionary<ECoreType, string>
		{
			{
				ECoreType.v2fly,
				"v2fly/v2ray-core"
			},
			{
				ECoreType.v2fly_v5,
				"v2fly/v2ray-core"
			},
			{
				ECoreType.Xray,
				"XTLS/Xray-core"
			},
			{
				ECoreType.sing_box,
				"SagerNet/sing-box"
			},
			{
				ECoreType.mihomo,
				"MetaCubeX/mihomo"
			},
			{
				ECoreType.hysteria,
				"apernet/hysteria"
			},
			{
				ECoreType.hysteria2,
				"apernet/hysteria"
			},
			{
				ECoreType.naiveproxy,
				"klzgrad/naiveproxy"
			},
			{
				ECoreType.tuic,
				"EAimTY/tuic"
			},
			{
				ECoreType.juicity,
				"juicity/juicity"
			},
			{
				ECoreType.brook,
				"txthinking/brook"
			},
			{
				ECoreType.overtls,
				"ShadowsocksR-Live/overtls"
			},
			{
				ECoreType.shadowquic,
				"spongebob888/shadowquic"
			},
			{
				ECoreType.mieru,
				"enfein/mieru"
			},
			{
				ECoreType.v2rayN,
				"2dust/v2rayN"
			}
		};
		num2 = 3;
		List<string> list46 = new List<string>(num2);
		CollectionsMarshal.SetCount(list46, num2);
		Span<string> span46 = CollectionsMarshal.AsSpan(list46);
		num = 0;
		span46[num] = "https://raw.githubusercontent.com/Loyalsoldier/geoip/release/geoip-only-cn-private.dat";
		num++;
		span46[num] = "https://raw.githubusercontent.com/Loyalsoldier/geoip/release/Country.mmdb";
		num++;
		span46[num] = "https://github.com/MetaCubeX/meta-rules-dat/releases/download/latest/geoip.metadb";
		OtherGeoUrls = list46;
		num = 5;
		List<string> list47 = new List<string>(num);
		CollectionsMarshal.SetCount(list47, num);
		Span<string> span47 = CollectionsMarshal.AsSpan(list47);
		num2 = 0;
		span47[num2] = "https://api.ip.sb/geoip";
		num2++;
		span47[num2] = "https://api-ipv4.ip.sb/geoip";
		num2++;
		span47[num2] = "https://api-ipv6.ip.sb/geoip";
		num2++;
		span47[num2] = "https://api.ipapi.is";
		num2++;
		span47[num2] = "";
		IPAPIUrls = list47;
		num2 = 14;
		List<string> list48 = new List<string>(num2);
		CollectionsMarshal.SetCount(list48, num2);
		Span<string> span48 = CollectionsMarshal.AsSpan(list48);
		num = 0;
		span48[num] = "ntp:pool.ntp.org";
		num++;
		span48[num] = "ntp:time.google.com";
		num++;
		span48[num] = "dns:1.1.1.1";
		num++;
		span48[num] = "dns:8.8.8.8";
		num++;
		span48[num] = "dns:dns.google";
		num++;
		span48[num] = "stun:stun.voztovoice.org";
		num++;
		span48[num] = "stun:stun.cloudflare.com";
		num++;
		span48[num] = "stun:stun.l.google.com:19302";
		num++;
		span48[num] = "mcbe:pms.mc-complex.com";
		num++;
		span48[num] = "mcbe:bedrock.opblocks.com";
		num++;
		span48[num] = "mcbe:opsucht.net";
		num++;
		span48[num] = "mcbe:play.craftersmc.net";
		num++;
		span48[num] = "mcbe:mps.lemoncloud.net";
		num++;
		span48[num] = "mcbe:bedrock.talonmc.net";
		UdpTestTargets = list48;
		num = 4;
		List<string> list49 = new List<string>(num);
		CollectionsMarshal.SetCount(list49, num);
		Span<string> span49 = CollectionsMarshal.AsSpan(list49);
		num2 = 0;
		span49[num2] = "turn.cloudflare.com:3478";
		num2++;
		span49[num2] = "stun.nextcloud.com:3478";
		num2++;
		span49[num2] = "stun.sip.us:3478";
		num2++;
		span49[num2] = "global.stun.twilio.com:3478";
		DefaultRealmStunList = list49;
		num2 = 3;
		List<string> list50 = new List<string>(num2);
		CollectionsMarshal.SetCount(list50, num2);
		Span<string> span50 = CollectionsMarshal.AsSpan(list50);
		num = 0;
		span50[num] = "proxy";
		num++;
		span50[num] = "direct";
		num++;
		span50[num] = "block";
		OutboundTags = list50;
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>();
		num = 4;
		List<string> list51 = new List<string>(num);
		CollectionsMarshal.SetCount(list51, num);
		Span<string> span51 = CollectionsMarshal.AsSpan(list51);
		num2 = 0;
		span51[num2] = "8.8.8.8";
		num2++;
		span51[num2] = "8.8.4.4";
		num2++;
		span51[num2] = "2001:4860:4860::8888";
		num2++;
		span51[num2] = "2001:4860:4860::8844";
		dictionary.Add("dns.google", list51);
		num2 = 4;
		List<string> list52 = new List<string>(num2);
		CollectionsMarshal.SetCount(list52, num2);
		Span<string> span52 = CollectionsMarshal.AsSpan(list52);
		num = 0;
		span52[num] = "223.5.5.5";
		num++;
		span52[num] = "223.6.6.6";
		num++;
		span52[num] = "2400:3200::1";
		num++;
		span52[num] = "2400:3200:baba::1";
		dictionary.Add("dns.alidns.com", list52);
		num = 4;
		List<string> list53 = new List<string>(num);
		CollectionsMarshal.SetCount(list53, num);
		Span<string> span53 = CollectionsMarshal.AsSpan(list53);
		num2 = 0;
		span53[num2] = "1.1.1.1";
		num2++;
		span53[num2] = "1.0.0.1";
		num2++;
		span53[num2] = "2606:4700:4700::1111";
		num2++;
		span53[num2] = "2606:4700:4700::1001";
		dictionary.Add("one.one.one.one", list53);
		num2 = 4;
		List<string> list54 = new List<string>(num2);
		CollectionsMarshal.SetCount(list54, num2);
		Span<string> span54 = CollectionsMarshal.AsSpan(list54);
		num = 0;
		span54[num] = "1.1.1.1";
		num++;
		span54[num] = "1.0.0.1";
		num++;
		span54[num] = "2606:4700:4700::1111";
		num++;
		span54[num] = "2606:4700:4700::1001";
		dictionary.Add("1dot1dot1dot1.cloudflare-dns.com", list54);
		num = 4;
		List<string> list55 = new List<string>(num);
		CollectionsMarshal.SetCount(list55, num);
		Span<string> span55 = CollectionsMarshal.AsSpan(list55);
		num2 = 0;
		span55[num2] = "104.16.249.249";
		num2++;
		span55[num2] = "104.16.248.249";
		num2++;
		span55[num2] = "2606:4700::6810:f8f9";
		num2++;
		span55[num2] = "2606:4700::6810:f9f9";
		dictionary.Add("cloudflare-dns.com", list55);
		num2 = 4;
		List<string> list56 = new List<string>(num2);
		CollectionsMarshal.SetCount(list56, num2);
		Span<string> span56 = CollectionsMarshal.AsSpan(list56);
		num = 0;
		span56[num] = "162.159.61.8";
		num++;
		span56[num] = "172.64.41.8";
		num++;
		span56[num] = "2a06:98c1:52::8";
		num++;
		span56[num] = "2803:f800:53::8";
		dictionary.Add("dns.cloudflare.com", list56);
		num = 2;
		List<string> list57 = new List<string>(num);
		CollectionsMarshal.SetCount(list57, num);
		Span<string> span57 = CollectionsMarshal.AsSpan(list57);
		num2 = 0;
		span57[num2] = "1.12.12.12";
		num2++;
		span57[num2] = "120.53.53.53";
		dictionary.Add("dot.pub", list57);
		num2 = 2;
		List<string> list58 = new List<string>(num2);
		CollectionsMarshal.SetCount(list58, num2);
		Span<string> span58 = CollectionsMarshal.AsSpan(list58);
		num = 0;
		span58[num] = "1.12.12.12";
		num++;
		span58[num] = "120.53.53.53";
		dictionary.Add("doh.pub", list58);
		num = 4;
		List<string> list59 = new List<string>(num);
		CollectionsMarshal.SetCount(list59, num);
		Span<string> span59 = CollectionsMarshal.AsSpan(list59);
		num2 = 0;
		span59[num2] = "9.9.9.9";
		num2++;
		span59[num2] = "149.112.112.112";
		num2++;
		span59[num2] = "2620:fe::fe";
		num2++;
		span59[num2] = "2620:fe::9";
		dictionary.Add("dns.quad9.net", list59);
		num2 = 4;
		List<string> list60 = new List<string>(num2);
		CollectionsMarshal.SetCount(list60, num2);
		Span<string> span60 = CollectionsMarshal.AsSpan(list60);
		num = 0;
		span60[num] = "77.88.8.8";
		num++;
		span60[num] = "77.88.8.1";
		num++;
		span60[num] = "2a02:6b8::feed:0ff";
		num++;
		span60[num] = "2a02:6b8:0:1::feed:0ff";
		dictionary.Add("dns.yandex.net", list60);
		num = 4;
		List<string> list61 = new List<string>(num);
		CollectionsMarshal.SetCount(list61, num);
		Span<string> span61 = CollectionsMarshal.AsSpan(list61);
		num2 = 0;
		span61[num2] = "45.11.45.11";
		num2++;
		span61[num2] = "185.222.222.222";
		num2++;
		span61[num2] = "2a09::";
		num2++;
		span61[num2] = "2a11::";
		dictionary.Add("dns.sb", list61);
		num2 = 4;
		List<string> list62 = new List<string>(num2);
		CollectionsMarshal.SetCount(list62, num2);
		Span<string> span62 = CollectionsMarshal.AsSpan(list62);
		num = 0;
		span62[num] = "208.67.220.220";
		num++;
		span62[num] = "208.67.222.222";
		num++;
		span62[num] = "2620:119:35::35";
		num++;
		span62[num] = "2620:119:53::53";
		dictionary.Add("dns.umbrella.com", list62);
		num = 4;
		List<string> list63 = new List<string>(num);
		CollectionsMarshal.SetCount(list63, num);
		Span<string> span63 = CollectionsMarshal.AsSpan(list63);
		num2 = 0;
		span63[num2] = "208.67.220.220";
		num2++;
		span63[num2] = "208.67.222.222";
		num2++;
		span63[num2] = "2620:119:35::35";
		num2++;
		span63[num2] = "2620:119:53::53";
		dictionary.Add("dns.sse.cisco.com", list63);
		num2 = 2;
		List<string> list64 = new List<string>(num2);
		CollectionsMarshal.SetCount(list64, num2);
		Span<string> span64 = CollectionsMarshal.AsSpan(list64);
		num = 0;
		span64[num] = "162.159.192.1";
		num++;
		span64[num] = "2606:4700:d0::a29f:c001";
		dictionary.Add("engage.cloudflareclient.com", list64);
		PredefinedHosts = dictionary;
		num = 4;
		List<string> list65 = new List<string>(num);
		CollectionsMarshal.SetCount(list65, num);
		Span<string> span65 = CollectionsMarshal.AsSpan(list65);
		num2 = 0;
		span65[num2] = "geoip:cn";
		num2++;
		span65[num2] = "geoip:ir";
		num2++;
		span65[num2] = "geoip:ru";
		num2++;
		span65[num2] = "";
		ExpectedIPs = list65;
		num2 = 5;
		List<string> list66 = new List<string>(num2);
		CollectionsMarshal.SetCount(list66, num2);
		Span<string> span66 = CollectionsMarshal.AsSpan(list66);
		num = 0;
		span66[num] = "rule";
		num++;
		span66[num] = "direct";
		num++;
		span66[num] = "unreachable";
		num++;
		span66[num] = "drop";
		num++;
		span66[num] = "reply";
		TunIcmpRoutingPolicies = list66;
		num = 2;
		List<string> list67 = new List<string>(num);
		CollectionsMarshal.SetCount(list67, num);
		Span<string> span67 = CollectionsMarshal.AsSpan(list67);
		num2 = 0;
		span67[num2] = "198.18.0.0/15";
		num2++;
		span67[num2] = "11.0.0.0/8";
		FakeIPRanges = list67;
		num2 = 3;
		List<string> list68 = new List<string>(num2);
		CollectionsMarshal.SetCount(list68, num2);
		Span<string> span68 = CollectionsMarshal.AsSpan(list68);
		num = 0;
		span68[num] = "system";
		num++;
		span68[num] = "chrome";
		num++;
		span68[num] = "mozilla";
		RootCertProviders = list68;
		TunIPv4Address = new global::_003C_003Ez__ReadOnlyArray<string>(new string[8] { "172.18.0.1/30", "172.31.0.1/30", "172.20.0.1/30", "172.16.0.1/30", "192.168.100.1/30", "10.10.14.1/30", "10.1.0.1/30", "10.0.0.1/30" });
		TunIPv6Address = new global::_003C_003Ez__ReadOnlyArray<string>(new string[8] { "fc00::172:18:0:1/126", "fc00::172:31:0:1/126", "fc00::172:20:0:1/126", "fc00::172:16:0:1/126", "fc00::192:168:100:1/126", "fc00::10:10:14:1/126", "fc00::10:1:0:1/126", "fc00::10:0:0:1/126" });
	}
}
