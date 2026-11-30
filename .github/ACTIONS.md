# GitHub Actions Security & Reproducibility

## Why Pin to Commit SHAs?

This project pins all GitHub Actions to specific commit SHAs instead of version tags for two key reasons:

1. **Security:** Version tags can be reassigned or deleted. Pinning to a commit SHA ensures we always run the exact code we tested and approved. This prevents:
   - Unexpected behavior changes from tag reassignments
   - Supply chain attacks from compromised action repositories
   - Unintended breaking changes in minor version updates

2. **Reproducibility:** CI/CD pipelines must be deterministic. Using commit SHAs guarantees:
   - The same build output from the same source code, always
   - Easier debugging when behavior changes
   - Full audit trail and change control

## Action Pinning Reference

| Action | Current Pin | Tag | Reference |
|--------|------------|-----|-----------|
| `actions/checkout` | `3d3c42e5aac5ba805825da76410c181273ba90b1` | v7.0.1 | https://github.com/actions/checkout/releases/tag/v7 |
| `actions/setup-dotnet` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` | v6.1.0 | https://github.com/actions/setup-dotnet/releases/tag/v6 |
| `actions/upload-artifact` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` | v7.0.2 | https://github.com/actions/upload-artifact/releases/tag/v7 |
| `actions/download-artifact` | `9000827ccba6bdab643e8b6fd33ac0654aef8333` | v8.0.2 | https://github.com/actions/download-artifact/releases/tag/v8 |
| `docker/setup-buildx-action` | `f87e5991a6d7451dcb8d9637bfbc97413f497069` | v4.4.1 | https://github.com/docker/setup-buildx-action/releases/tag/v4 |
| `docker/build-push-action` | `c3c9e263c25d99ce0380d002d59b67737d91b0dc` | v7.4.0 | https://github.com/docker/build-push-action/releases/tag/v7 |

## Updating Actions

When updating a GitHub Action to a newer version:

1. Visit the action's GitHub releases page (see Reference column above)
2. Find the commit SHA in the release notes or the actual commit hash from the GitHub UI
3. Update the SHA in the workflow file, keeping the tag comment for reference
4. Format: `uses: owner/action@<commit_sha> # <tag>`
5. Test the workflow locally where possible, or push to a feature branch to run the CI
6. Keep this table updated with the new pin information

### Example Update
```yaml
# Old
uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1

# New (after checking v7.1.0 release)
uses: actions/checkout@abc123def456789abc123def456789abc123def4 # v7.1.0
```

## Related Files
- `.github/workflows/ci.yml` - Main CI pipeline with pinned actions
- `.github/workflows/deploy.yml` - Deployment workflow with pinned actions

## References
- [GitHub Actions Security Hardening Guide](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions)
- [Pinning Actions to Commit SHAs](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions#using-third-party-actions)
