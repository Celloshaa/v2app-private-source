namespace ServiceLib.ViewModels;

public partial class SlipNetViewModel : MyReactiveObject, ICloseable
{
    private CancellationTokenSource? _scanCts;

    public event EventHandler? RequestClose;

    public ProfileItem SelectedSource { get; }

    [Reactive] public partial string Remarks { get; set; } = string.Empty;
    [Reactive] public partial string RawUri { get; set; } = string.Empty;

    // Connect/runtime overrides. Null/empty means "leave the original CLI default/config value authoritative".
    [Reactive] public partial string DnsOverride { get; set; } = string.Empty;
    [Reactive] public partial bool Direct { get; set; }
    [Reactive] public partial string ListenHost { get; set; } = string.Empty;
    [Reactive] public partial int? ListenPort { get; set; }
    [Reactive] public partial string Utls { get; set; } = string.Empty;
    [Reactive] public partial int? MaxQuerySize { get; set; }
    [Reactive] public partial int? MaxQnameLen { get; set; }
    [Reactive] public partial string ResolverMode { get; set; } = string.Empty;
    [Reactive] public partial int? SpreadCount { get; set; }
    [Reactive] public partial string VayRecordType { get; set; } = string.Empty;
    [Reactive] public partial int? VayRps { get; set; }
    [Reactive] public partial bool VayDnsttCompat { get; set; }
    [Reactive] public partial int? VayIdleTimeout { get; set; }
    [Reactive] public partial int? VayKeepalive { get; set; }
    [Reactive] public partial int? VayUdpTimeout { get; set; }
    [Reactive] public partial int? VayMaxLabels { get; set; }
    [Reactive] public partial int? VayClientIdSize { get; set; }

    // Scanner state. These are intentionally transient UI values, not a second persisted config schema.
    [Reactive] public partial bool ScannerUseConfig { get; set; } = true;
    [Reactive] public partial string ScannerDomain { get; set; } = string.Empty;
    [Reactive] public partial string ScannerResolverFile { get; set; } = string.Empty;
    [Reactive] public partial string ScannerSingleIp { get; set; } = string.Empty;
    [Reactive] public partial string ScannerIps { get; set; } = string.Empty;
    [Reactive] public partial int? ScannerTimeoutMs { get; set; }
    [Reactive] public partial int? ScannerConcurrency { get; set; }
    [Reactive] public partial int? ScannerDnsPort { get; set; }
    [Reactive] public partial bool ScannerE2E { get; set; }
    [Reactive] public partial bool ScannerE2EOnly { get; set; }
    [Reactive] public partial string ScannerPubKey { get; set; } = string.Empty;
    [Reactive] public partial string ScannerMode { get; set; } = "DNSTT";
    [Reactive] public partial int? ScannerE2EConcurrency { get; set; }
    [Reactive] public partial int? ScannerE2ETimeoutMs { get; set; }
    [Reactive] public partial string ScannerE2EUrl { get; set; } = string.Empty;
    [Reactive] public partial int? ScannerE2EThreshold { get; set; }
    [Reactive] public partial bool ScannerVerify { get; set; }
    [Reactive] public partial int? ScannerPrismTimeoutMs { get; set; }
    [Reactive] public partial int? ScannerProbes { get; set; }
    [Reactive] public partial int? ScannerThreshold { get; set; }
    [Reactive] public partial int? ScannerResponseSize { get; set; }
    [Reactive] public partial bool ScannerPrefilter { get; set; }
    [Reactive] public partial int? ScannerMaxQuerySize { get; set; }
    [Reactive] public partial string ScannerOutputPath { get; set; } = string.Empty;

    [Reactive] public partial string ScannerOutput { get; set; } = string.Empty;
    [Reactive] public partial string StatusText { get; set; } = "Ready";
    [Reactive] public partial bool IsScanning { get; set; }
    [Reactive] public partial string ConnectCommandPreview { get; set; } = string.Empty;
    [Reactive] public partial string ScanCommandPreview { get; set; } = string.Empty;

    public string MaskedUri => SlipNetFmt.MaskUri(RawUri);
    public string CliVersionLabel => $"SlipNet CLI {SlipNetManager.PinnedVersion} · pinned original core";
    public IReadOnlyList<string> ResolverModes { get; } = ["", "fast", "reliable"];
    public IReadOnlyList<string> VayRecordTypes { get; } = ["", "txt", "cname", "a", "aaaa", "mx", "ns", "srv", "null", "caa"];
    public IReadOnlyList<string> ScannerModes { get; } = ["DNSTT", "NoizDNS", "VayDNS"];

    public string CliHelpText =>
        """
        Connect: --dns, --direct, --port, --host, --utls, --max-query-size/-mqs, --max-qname-len/-mqn,
        --resolver-mode, --spread-count, --vaydns-record-type, --vaydns-rps, --vaydns-dnstt-compat,
        --vaydns-idle-timeout, --vaydns-keepalive, --vaydns-udp-timeout, --vaydns-max-labels,
        --vaydns-client-id-size, --version, --help.

        Scan: --domain or --config, --ips or --ip, --timeout, --concurrency, --port, --e2e, --e2e-only,
        --pubkey, --noizdns, --vaydns, --e2e-concurrency, --e2e-timeout, --e2e-url, --e2e-threshold,
        --verify, --prism-timeout, --probes, --threshold, --response-size, --prefilter,
        --max-query-size/-mqs, --output.

        Blank advanced values are omitted so SlipNet's own v2.5.5 defaults remain authoritative.
        The normal Scan action uses the current opaque profile and the pinned bundled resolver repository.
        """;

    public SlipNetViewModel(ProfileItem profileItem)
    {
        _config = AppManager.Instance.Config;
        SelectedSource = profileItem.IndexId.IsNullOrEmpty()
            ? profileItem
            : JsonUtils.DeepCopy(profileItem);

        SelectedSource.ConfigType = EConfigType.SlipNet;
        SelectedSource.CoreType = ECoreType.Xray;

        Remarks = SlipNetFmt.GetDisplayName(SelectedSource.Address, SelectedSource.Remarks);
        RawUri = SelectedSource.Address;
        var extra = SelectedSource.GetProtocolExtra();
        DnsOverride = extra.SlipNetDns ?? string.Empty;
        Direct = extra.SlipNetDirect == true;
        ListenHost = extra.SlipNetHost ?? string.Empty;
        ListenPort = extra.SlipNetPort;
        Utls = extra.SlipNetUtls ?? string.Empty;
        MaxQuerySize = extra.SlipNetMaxQuerySize;
        MaxQnameLen = extra.SlipNetMaxQnameLen;
        ResolverMode = extra.SlipNetResolverMode ?? string.Empty;
        SpreadCount = extra.SlipNetSpreadCount;
        VayRecordType = extra.SlipNetVayRecordType ?? string.Empty;
        VayRps = extra.SlipNetVayRps;
        VayDnsttCompat = extra.SlipNetVayDnsttCompat == true;
        VayIdleTimeout = extra.SlipNetVayIdleTimeout;
        VayKeepalive = extra.SlipNetVayKeepalive;
        VayUdpTimeout = extra.SlipNetVayUdpTimeout;
        VayMaxLabels = extra.SlipNetVayMaxLabels;
        VayClientIdSize = extra.SlipNetVayClientIdSize;

        var automaticRemarks = SlipNetFmt.GetDisplayName(RawUri);
        this.WhenAnyValue(x => x.RawUri)
            .Subscribe(uri =>
            {
                var nextAutomaticRemarks = SlipNetFmt.GetDisplayName(uri);
                Remarks = ResolveRemarksAfterUriChange(Remarks, automaticRemarks, nextAutomaticRemarks);
                automaticRemarks = nextAutomaticRemarks;
                this.RaisePropertyChanged(nameof(MaskedUri));
            });

        this.Changed
            .Where(change => change.PropertyName is not nameof(ConnectCommandPreview)
                and not nameof(ScanCommandPreview)
                and not nameof(StatusText)
                and not nameof(ScannerOutput)
                and not nameof(IsScanning))
            .Subscribe(_ => RefreshCommandPreviews());

        RefreshCommandPreviews();
    }

    internal static string ResolveRemarksAfterUriChange(
        string? currentRemarks,
        string? previousAutomaticRemarks,
        string nextAutomaticRemarks)
    {
        var current = currentRemarks?.TrimEx() ?? string.Empty;
        return current.IsNullOrEmpty()
            || string.Equals(current, "SlipNet", StringComparison.Ordinal)
            || string.Equals(current, previousAutomaticRemarks, StringComparison.Ordinal)
                ? nextAutomaticRemarks
                : current;
    }

    public async Task<bool> SaveAsync()
    {
        if (!TryBuildProfile(out var profile, out var error))
        {
            StatusText = error;
            return false;
        }

        SelectedSource.Remarks = profile.Remarks;
        SelectedSource.Address = profile.Address;
        SelectedSource.SetProtocolExtra(profile.GetProtocolExtra());

        if (await ConfigHandler.AddSlipNetServer(_config, SelectedSource) != 0)
        {
            StatusText = "SlipNet profile could not be saved.";
            return false;
        }

        StatusText = "SlipNet profile saved.";
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
        RequestClose?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public async Task<SlipNetScanResult> RunScannerAsync()
    {
        if (!TryBuildProfile(out var profile, out var profileError))
        {
            throw new InvalidOperationException(profileError);
        }

        var options = BuildScanOptions();
        if (!TryValidateScan(options, out var scanError))
        {
            throw new InvalidOperationException(scanError);
        }

        _scanCts?.Dispose();
        _scanCts = new CancellationTokenSource();
        IsScanning = true;
        ScannerOutput = string.Empty;
        StatusText = "SlipNet scanner running with the original v2.5.5 CLI…";

        try
        {
            var result = await SlipNetManager.Instance.ScanAsync(
                profile,
                options,
                line =>
                {
                    RxSchedulers.MainThreadScheduler.Schedule(() =>
                    {
                        ScannerOutput = ScannerOutput.IsNullOrEmpty()
                            ? line
                            : $"{ScannerOutput}{Environment.NewLine}{line}";
                    });
                    return Task.CompletedTask;
                },
                _scanCts.Token);

            ScannerOutput = result.Output;
            StatusText = result.Message;
            return result;
        }
        finally
        {
            IsScanning = false;
        }
    }

    public async Task CancelScannerAsync()
    {
        _scanCts?.Cancel();
        await SlipNetManager.Instance.CancelScanAsync();
        StatusText = "SlipNet scanner cancelled.";
    }

    internal SlipNetScanOptions BuildScanOptions()
    {
        return new SlipNetScanOptions
        {
            UseConfig = ScannerUseConfig,
            Domain = ScannerDomain.TrimEx().NullIfEmpty(),
            ResolverFile = ScannerResolverFile.TrimEx().NullIfEmpty(),
            ResolverIp = ScannerSingleIp.TrimEx().NullIfEmpty(),
            ResolverIps = ScannerIps.TrimEx().NullIfEmpty(),
            TimeoutMs = ScannerTimeoutMs,
            Concurrency = ScannerConcurrency,
            DnsPort = ScannerDnsPort,
            E2E = ScannerE2E,
            E2EOnly = ScannerE2EOnly,
            PublicKey = ScannerPubKey.TrimEx().NullIfEmpty(),
            NoizDns = ScannerMode == "NoizDNS",
            VayDns = ScannerMode == "VayDNS",
            E2EConcurrency = ScannerE2EConcurrency,
            E2ETimeoutMs = ScannerE2ETimeoutMs,
            E2EUrl = ScannerE2EUrl.TrimEx().NullIfEmpty(),
            E2EThreshold = ScannerE2EThreshold,
            Verify = ScannerVerify,
            PrismTimeoutMs = ScannerPrismTimeoutMs,
            Probes = ScannerProbes,
            Threshold = ScannerThreshold,
            ResponseSize = ScannerResponseSize,
            Prefilter = ScannerPrefilter,
            MaxQuerySize = ScannerMaxQuerySize,
            OutputPath = ScannerOutputPath.TrimEx().NullIfEmpty()
        };
    }

    internal bool TryBuildProfile(out ProfileItem profile, out string error)
    {
        profile = JsonUtils.DeepCopy(SelectedSource);
        error = string.Empty;

        var raw = RawUri.TrimEx();
        if (!SlipNetFmt.IsSupportedUri(raw))
        {
            error = "Enter a valid slipnet:// or slipnet-enc:// configuration.";
            return false;
        }

        var remarks = Remarks.TrimEx();
        if (remarks.IsNullOrEmpty())
        {
            error = "Remarks are required.";
            return false;
        }

        if (ListenPort is not null && ListenPort is not (> 0 and < 65536))
        {
            error = "Local SOCKS port must be between 1 and 65535.";
            return false;
        }
        if (MaxQuerySize is not null && MaxQuerySize < 50)
        {
            error = "Max query size must be at least 50 bytes.";
            return false;
        }
        if (MaxQnameLen is not null && MaxQnameLen < 10)
        {
            error = "Max qname length must be at least 10.";
            return false;
        }
        if (ResolverMode.IsNotEmpty() && ResolverMode is not ("fast" or "reliable"))
        {
            error = "Resolver mode must be fast or reliable.";
            return false;
        }
        if (SpreadCount is not null && SpreadCount is not (>= 1 and <= 5))
        {
            error = "Spread count must be between 1 and 5.";
            return false;
        }
        if (VayRecordType.IsNotEmpty() && !VayRecordTypes.Contains(VayRecordType))
        {
            error = "VayDNS record type is not supported by SlipNet v2.5.5.";
            return false;
        }
        if (VayRps is < 0 || VayIdleTimeout is < 0 || VayKeepalive is < 0 || VayUdpTimeout is < 0
            || VayMaxLabels is < 0 || VayClientIdSize is < 0)
        {
            error = "VayDNS numeric overrides cannot be negative.";
            return false;
        }

        profile.Remarks = remarks;
        profile.Address = raw;
        profile.ConfigType = EConfigType.SlipNet;
        profile.CoreType = ECoreType.Xray;
        profile.SetProtocolExtra(profile.GetProtocolExtra() with
        {
            SlipNetDns = DnsOverride.TrimEx().NullIfEmpty(),
            SlipNetDirect = Direct ? true : null,
            SlipNetHost = ListenHost.TrimEx().NullIfEmpty(),
            SlipNetPort = ListenPort,
            SlipNetUtls = Utls.TrimEx().NullIfEmpty(),
            SlipNetMaxQuerySize = MaxQuerySize,
            SlipNetMaxQnameLen = MaxQnameLen,
            SlipNetResolverMode = ResolverMode.TrimEx().NullIfEmpty(),
            SlipNetSpreadCount = SpreadCount,
            SlipNetVayRecordType = VayRecordType.TrimEx().NullIfEmpty(),
            SlipNetVayRps = VayRps,
            SlipNetVayDnsttCompat = VayDnsttCompat ? true : null,
            SlipNetVayIdleTimeout = VayIdleTimeout,
            SlipNetVayKeepalive = VayKeepalive,
            SlipNetVayUdpTimeout = VayUdpTimeout,
            SlipNetVayMaxLabels = VayMaxLabels,
            SlipNetVayClientIdSize = VayClientIdSize
        });
        return true;
    }

    internal bool TryValidateScan(SlipNetScanOptions options, out string error)
    {
        error = string.Empty;
        if (!options.UseConfig && options.Domain.IsNullOrEmpty())
        {
            error = "Enter a tunnel domain or use the current SlipNet profile.";
            return false;
        }

        var resolverOverrides = 0;
        resolverOverrides += options.ResolverFile.IsNotEmpty() ? 1 : 0;
        resolverOverrides += options.ResolverIp.IsNotEmpty() ? 1 : 0;
        resolverOverrides += options.ResolverIps.IsNotEmpty() ? 1 : 0;
        if (resolverOverrides > 1)
        {
            error = "Use only one resolver override: file, single IP, or pasted IP list.";
            return false;
        }
        if (options.ResolverFile.IsNotEmpty() && !File.Exists(options.ResolverFile))
        {
            error = "The custom resolver file does not exist.";
            return false;
        }
        if (options.ResolverIp.IsNotEmpty() && !IPAddress.TryParse(options.ResolverIp, out _))
        {
            error = "The single resolver override is not a valid IP address.";
            return false;
        }
        if (options.ResolverIps.IsNotEmpty() && SlipNetManager.ParseResolverIps(options.ResolverIps).Count == 0)
        {
            error = "The pasted resolver list contains no valid IP addresses.";
            return false;
        }

        if (!PositiveOrNull(options.TimeoutMs)
            || !PositiveOrNull(options.Concurrency)
            || !PortOrNull(options.DnsPort)
            || !PositiveOrNull(options.E2EConcurrency)
            || !PositiveOrNull(options.E2ETimeoutMs)
            || !PositiveOrNull(options.PrismTimeoutMs)
            || !PositiveOrNull(options.Probes)
            || !PositiveOrNull(options.Threshold))
        {
            error = "Timeout, concurrency, port, probe, and threshold overrides must be positive values.";
            return false;
        }
        if (options.E2EThreshold is not null && options.E2EThreshold is not (>= 0 and <= 6))
        {
            error = "E2E threshold must be between 0 and 6.";
            return false;
        }
        if (options.ResponseSize is not null
            && options.ResponseSize != 0
            && options.ResponseSize is not (>= 200 and <= 4096))
        {
            error = "Response size must be 0 or between 200 and 4096.";
            return false;
        }
        if (options.MaxQuerySize is not null && options.MaxQuerySize < 50)
        {
            error = "Scanner max query size must be at least 50 bytes.";
            return false;
        }
        if (options.E2E && options.E2EOnly)
        {
            error = "Choose either E2E or E2E-only, not both.";
            return false;
        }
        if (!options.UseConfig
            && (options.E2E || options.E2EOnly || options.Verify)
            && options.PublicKey.IsNullOrEmpty())
        {
            error = "A public key is required for E2E/Prism when scanning by domain instead of --config.";
            return false;
        }
        if (options.Probes is > 0 && options.Threshold is > 0 && options.Threshold > options.Probes)
        {
            error = "Prism threshold cannot exceed the number of probes.";
            return false;
        }

        return true;
    }

    private void RefreshCommandPreviews()
    {
        try
        {
            if (!TryBuildProfile(out var profile, out _))
            {
                profile = JsonUtils.DeepCopy(SelectedSource);
                profile.Address = RawUri.TrimEx();
                profile.Remarks = Remarks.TrimEx();
                profile.SetProtocolExtra(profile.GetProtocolExtra() with
                {
                    SlipNetDns = DnsOverride.TrimEx().NullIfEmpty(),
                    SlipNetDirect = Direct ? true : null,
                    SlipNetHost = ListenHost.TrimEx().NullIfEmpty(),
                    SlipNetPort = ListenPort,
                    SlipNetUtls = Utls.TrimEx().NullIfEmpty(),
                    SlipNetMaxQuerySize = MaxQuerySize,
                    SlipNetMaxQnameLen = MaxQnameLen,
                    SlipNetResolverMode = ResolverMode.TrimEx().NullIfEmpty(),
                    SlipNetSpreadCount = SpreadCount,
                    SlipNetVayRecordType = VayRecordType.TrimEx().NullIfEmpty(),
                    SlipNetVayRps = VayRps,
                    SlipNetVayDnsttCompat = VayDnsttCompat ? true : null,
                    SlipNetVayIdleTimeout = VayIdleTimeout,
                    SlipNetVayKeepalive = VayKeepalive,
                    SlipNetVayUdpTimeout = VayUdpTimeout,
                    SlipNetVayMaxLabels = VayMaxLabels,
                    SlipNetVayClientIdSize = VayClientIdSize
                });
            }

            ConnectCommandPreview = SlipNetManager.BuildConnectCommandPreview(profile);
            ScanCommandPreview = SlipNetManager.BuildScanCommandPreview(profile, BuildScanOptions());
        }
        catch
        {
            ConnectCommandPreview = "slipnet <invalid connect options>";
            ScanCommandPreview = "slipnet scan <invalid scan options>";
        }
    }

    private static bool PositiveOrNull(int? value) => value is null or > 0;

    private static bool PortOrNull(int? value) => value is null or (> 0 and < 65536);
}
