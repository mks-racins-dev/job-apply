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
| `actions/checkout` | `692973e3d937d1030713307d8687abf281ec727ff` | v7.0.0 | https://github.com/actions/checkout/releases/tag/v7 |
| `actions/setup-dotnet` | `7c38516edbab02aae72b6e2e1a8f1ca7fdff9d4c` | v6.1.0 | https://github.com/actions/setup-dotnet/releases/tag/v6 |
| `actions/upload-artifact` | `3f99c92b98cfbb3fc6150195f4f823f49222ce2d6` | v7.0.4 | https://github.com/actions/upload-artifact/releases/tag/v7 |
| `actions/download-artifact` | `fa0a91b85d4f404e444e00e005971372dc801d16` | v8.1.8 | https://github.com/actions/download-artifact/releases/tag/v8 |
| `docker/setup-buildx-action` | `c47758b519c27c63412b4a59ff548cfeea00c133` | v4.0.1 | https://github.com/docker/setup-buildx-action/releases/tag/v4 |
| `docker/build-push-action` | `94f8f8c2eec4bc3f1d7bc1790e83ee72821458d8` | v7.0.1 | https://github.com/docker/build-push-action/releases/tag/v7 |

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
uses: actions/checkout@692973e3d937d1030713307d8687abf281ec727ff # v7.0.0

# New (after checking v7.1.0 release)
uses: actions/checkout@abc123def456789abc123def456789abc123def4 # v7.1.0
```

## Related Files
- `.github/workflows/ci.yml` - Main CI pipeline with pinned actions
- `.github/workflows/deploy.yml` - Deployment workflow with pinned actions

## References
- [GitHub Actions Security Hardening Guide](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions)
- [Pinning Actions to Commit SHAs](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions#using-third-party-actions)
