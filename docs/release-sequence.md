# Release sequence

See [RELEASE.md](../RELEASE.md) for setup, policy and recovery.

```mermaid
sequenceDiagram
    actor Maintainer
    participant FC as FlightControl
    participant GitHub
    participant Build as Read-only Windows build
    participant Publish as Publish job
    participant NuGet as NuGet.org
    Maintainer->>FC: Approve version and Markdown annotation
    FC->>GitHub: Create new annotated product tag at reviewed commit
    GitHub->>Build: Tag push event
    Build->>Build: Validate annotation, event SHA and exact checkout
    Build->>Build: Build/test solution and pack selected product + symbols
    opt CLI stream
        Build->>Build: Install exact local package and generate root-help plan
        Build->>FC: HTTPS download pinned public help helper
        Build->>Build: Verify checksum and capture public CLI help
    end
    Build->>Publish: Packages, symbols, annotation, tag identity and optional help
    Publish->>GitHub: Revalidate original tag object; reject existing release
    Publish->>NuGet: One package push (includes matching symbols)
    NuGet-->>Publish: Success
    Publish->>GitHub: One published release for existing tag, annotation body and assets
    GitHub-->>FC: Published release available
    FC->>FC: Generate documentation
```

No generated changelog commits, change-type label gates, tag movement or second release publisher
remain. NuGet/GitHub operations are not atomic; use saved artifacts for manual recovery
rather than blindly republishing an accepted version.
