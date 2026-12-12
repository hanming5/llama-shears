---
name: Forwarded headers from private networks
description: X-Forwarded-* is applied only when the immediate peer is loopback or a private CIDR
type: project
---

`UsePrivateNetworkForwardedHeaders` runs first in the HTTP pipeline. It honors `X-Forwarded-For`, `X-Forwarded-Proto`, `X-Forwarded-Host`, and `X-Forwarded-Prefix` when the direct connection is loopback or a private network: `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, IPv6 ULA `fc00::/7`, and the IPv4-mapped forms of those three IPv4 ranges.

A peer on a public address cannot rewrite the scheme, host, or client IP. One hop is trusted (`ForwardLimit` stays at the framework default of 1). This is the prerequisite for optional front-end OIDC behind a load balancer.
