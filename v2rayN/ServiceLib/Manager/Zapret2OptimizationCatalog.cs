namespace ServiceLib.Manager;

/// <summary>
/// Source-derived Zapret2 v1.0.6 TLS strategy space used by W2 force/exhaustive evaluation.
/// It mirrors meaningful families/positions/repeat values from upstream blockcheck2 force-mode
/// rather than treating an unbounded Cartesian product as a useful test space.
/// </summary>
public static class Zapret2OptimizationCatalog
{
    private const string Payload = "tls_client_hello";
    private const string L7 = "tls";

    private static readonly string[] TcpSegPositions = ["0,1", "0,midsld"];
    private static readonly int[] TcpSegRepeats = [1, 20, 100, 260];
    private static readonly string[] MultiPositions =
    [
        "2",
        "1",
        "sniext+1",
        "sniext+4",
        "host+1",
        "midsld",
        "1,midsld",
        "1,midsld,1220",
        "1,sniext+1,host+1,midsld-2,midsld,midsld+2,endhost-1"
    ];
    private static readonly string[] MultiSplitSeqOvlPositions =
    [
        "10",
        "10,sniext+1",
        "10,sniext+4",
        "10,midsld"
    ];
    private static readonly (string Pos, string SeqOvl)[] MultiDisorderSeqOvl =
    [
        ("2", "1"),
        ("sniext+1", "sniext"),
        ("sniext+4", "sniext+3"),
        ("midsld", "midsld-1"),
        ("2,midsld", "1")
    ];
    private static readonly string[] TcpFoolings =
    [
        "tcp_md5",
        "badsum",
        "tcp_seq=-3000",
        "tcp_seq=1000000",
        "tcp_ack=-66000:tcp_ts_up",
        "tcp_ts=-1000",
        "tcp_flags_unset=ACK",
        "tcp_flags_set=SYN"
    ];
    private static readonly int[] FakeRepeats = [1, 2, 6, 11];

    public static IReadOnlyList<Zapret2OptimizationStrategy> BuildTlsForceSpace()
    {
        var result = new List<Zapret2OptimizationStrategy>();

        foreach (var repeats in TcpSegRepeats)
        {
            foreach (var pos in TcpSegPositions)
            {
                Add(result,
                    $"tcpseg-pos-{Slug(pos)}-r{repeats}",
                    $"tcpseg · pos {pos} · r{repeats}",
                    "tcpseg",
                    [$"tcpseg:pos={pos}:ip_id=rnd:repeats={repeats}"],
                    "blockcheck2.d/standard/15-misc.sh force-mode TLS repeat/position loop");
            }
        }

        foreach (var pos in MultiPositions)
        {
            Add(result,
                $"multisplit-pos-{Slug(pos)}",
                $"multisplit · pos {pos}",
                "multisplit",
                [$"multisplit:pos={pos}"],
                "blockcheck2.d/standard/20-multi.sh force-mode TLS split list");
            Add(result,
                $"multidisorder-pos-{Slug(pos)}",
                $"multidisorder · pos {pos}",
                "multidisorder",
                [$"multidisorder:pos={pos}"],
                "blockcheck2.d/standard/20-multi.sh force-mode TLS split list");
        }

        Add(result,
            "tcpseg-seqovl-1",
            "tcpseg · whole ClientHello · seqovl 1",
            "seqovl",
            ["tcpseg:pos=0,-1:seqovl=1", "drop"],
            "blockcheck2.d/standard/23-seqovl.sh TLS force path");

        foreach (var pos in MultiSplitSeqOvlPositions)
        {
            Add(result,
                $"multisplit-seqovl-1-pos-{Slug(pos)}",
                $"multisplit · pos {pos} · seqovl 1",
                "seqovl",
                [$"multisplit:pos={pos}:seqovl=1"],
                "blockcheck2.d/standard/23-seqovl.sh TLS force path");
        }

        foreach (var (pos, seqOvl) in MultiDisorderSeqOvl)
        {
            Add(result,
                $"multidisorder-seqovl-{Slug(seqOvl)}-pos-{Slug(pos)}",
                $"multidisorder · pos {pos} · seqovl {seqOvl}",
                "seqovl",
                [$"multidisorder:pos={pos}:seqovl={seqOvl}"],
                "blockcheck2.d/standard/23-seqovl.sh TLS force path");
        }

        foreach (var repeats in FakeRepeats)
        {
            Add(result,
                $"fake-default-r{repeats}",
                $"fake default TLS · r{repeats}",
                "fake",
                [$"fake:blob=fake_default_tls:repeats={repeats}"],
                "zapret2 fake TLS family; repeats include upstream default/examples 1,2,6,11");

            foreach (var fooling in TcpFoolings)
            {
                Add(result,
                    $"fake-{Slug(fooling)}-r{repeats}",
                    $"fake default TLS · {fooling} · r{repeats}",
                    "fake-fooling",
                    [$"fake:blob=fake_default_tls:{fooling}:repeats={repeats}"],
                    "blockcheck2.d/standard/25-fake.sh + def.inc FOOLINGS46_TCP");
            }
        }

        // Upstream's default TLS example intentionally composes fake fooling with multidisorder.
        Add(result,
            "fake-md5-seqminus10000-plus-multidisorder",
            "fake TLS tcp_md5/tcp_seq -10000 + multidisorder 1,midsld",
            "fake+multidisorder",
            ["fake:blob=fake_default_tls:tcp_md5:tcp_seq=-10000", "multidisorder:pos=1,midsld"],
            "config.default TLS profile in Zapret2 v1.0.6");

        return result;
    }

    public static Zapret2OptimizationStrategy FromProfile(Zapret2ProfileDefinition profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var luaDesync = profile.LuaDesync.Count > 0
            ? profile.LuaDesync
            : [$"tcpseg:pos={profile.Positions}:ip_id={profile.IpId}:repeats={profile.Repeats}"];
        return new(
            profile.Id,
            profile.Name,
            profile.LuaDesync.Count > 0 ? "profile-chain" : "profile-tcpseg",
            profile.Payload,
            profile.L7,
            luaDesync,
            $"Persisted Zapret2 profile {profile.Id}");
    }

    public static IReadOnlyList<string> BuildArguments(Zapret2OptimizationStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        if (!string.Equals(strategy.Payload, Payload, StringComparison.Ordinal)
            || !string.Equals(strategy.L7, L7, StringComparison.Ordinal)
            || strategy.LuaDesync.Count == 0)
        {
            throw new InvalidOperationException("W2 catalog strategy is not a supported TLS strategy.");
        }

        return [$"--payload={strategy.Payload}", .. strategy.LuaDesync.Select(x => $"--lua-desync={x}")];
    }

    private static void Add(
        ICollection<Zapret2OptimizationStrategy> result,
        string id,
        string name,
        string family,
        IReadOnlyList<string> luaDesync,
        string sourceEvidence)
    {
        result.Add(new(
            $"w2:{id}",
            name,
            family,
            Payload,
            L7,
            luaDesync,
            sourceEvidence));
    }

    private static string Slug(string value)
        => Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
}
