# V3 domain provider sources

## Design boundary

V2App does not scan arbitrary Internet domains. Domain discovery is profile-aware and field-aware:

- `SNI` is offered only for ordinary TLS profiles.
- `HOST` is offered for WS, H2/HTTP, HTTPUpgrade, XHTTP, and raw/TCP HTTP-header transports.
- `GRPC_AUTHORITY` is offered for gRPC.
- `DIAL_MODE` is Decoy222-only and never rewrites the real server, SNI, Host, or gRPC authority.
- REALITY does not expose its authentication SNI as a mutable SNI field.
- WireGuard, Hysteria2, KCP, and Hysteria transports do not expose Decoy222 dialMode.

Automatic discovery is allowed only when the selected profile's endpoint evidence resolves to exactly one supported provider class. If provider evidence is absent or conflicting, automatic expansion adds no domains; the user's comma/newline list and previously full-verified candidates remain available.

## Pinned sources

### Provider CIDR classification

Repository: `mansourjabin/cdn-ip-database`
Commit: `286121b33d0978dbf01bb0c52c06013091c6fa9f`
Path: `data/resolved_ips.json`

The repository resolves provider-published IPv4/IPv6 ranges. V3 ships only the bounded Cloudflare, Akamai, and Fastly CIDRs needed by the first provider-aware scanner iteration.

### Provider-specific candidate feed

Repository: `v2fly/domain-list-community`
Commit: `ed62611d7bee44136a630e233c29e4cd07cf155c`
Paths: `data/cloudflare`, `data/akamai`, `data/fastly`

The app fetches the pinned raw provider file only after the user explicitly starts a scan. Direct domain/full entries are normalized and bounded; include/regexp/keyword entries are not expanded. The filtered result is cached under the app cache directory using the source commit in the filename. There is no timer, background refresh, or service for these feeds.

### Provider fingerprint fallback

Repository: `projectdiscovery/cdncheck`
Commit: `3a06308b4c2bfda62d66b28ccdb6758a738d8457`
Path: `cmd/generate-index/provider.yaml`

A small provider-specific FQDN fingerprint set is retained only as an emergency fallback when the pinned provider feed cannot be fetched or cached. It is not a global candidate catalog.

## Candidate acceptance

Source membership is only eligibility evidence, never proof that a domain works for a profile. Every candidate is tested through the complete selected profile with the exact field mutation. Results are sequential, cancellable, bounded to 32 candidates, time-limited per candidate, and stop after five PASS results. Only a full-profile PASS can be applied or selected by Apply Best.

## Rejected source

`leadita/tech-stack-datasets` was evaluated because its samples contain real customer domains tagged by CDN. It is not a V3 dependency because an explicit repository LICENSE file was not present during this implementation review. This avoids relying on ambiguous redistribution/use terms.
