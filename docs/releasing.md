# Clc.Prtg releases

The [build-test-publish workflow](../.github/workflows/build-test-publish.yaml)
runs on branch pushes, pull requests to `master` and pushes to `v*` tags.
The Windows job uses locked restore, builds the full solution and tests both
.NET Framework 4.8 and .NET 10. It packs the tested Release build, runs the
[local package verifier](../scripts/Test-Package.ps1) and uploads both archives.

| Trigger | Package version | Destination |
| --- | --- | --- |
| Branch or pull request | `0.0.0-ci.<run>.<attempt>` | Workflow artifacts only |
| New tag such as `v0.1.0-beta.1` | `0.1.0-beta.1` | NuGet prerelease |
| New tag such as `v1.0.0` | `1.0.0` | NuGet stable release |

**Creating a release tag on GitHub requests publication, including beta tags.**
Use the [local packaging instructions](../readme.md#build-and-verify-packages-locally)
for a dry run. Rebuild after committing so the embedded revision identifies the
reviewed source. A local commit becomes accessible through Source Link once
it is on GitHub and the debugger has permission to read it.

## Before the first release

1. Confirm the package ID, Central Library Consortium ownership and MIT license.
   Restrict changes to `master` and creation, updates and deletion of `v*` tags
   to the approved release process.
2. Create the GitHub environment `nuget-production`. Restrict it to release
   tags, configure reviewers and set the environment variable `NUGET_USER`
   to the authorized NuGet profile name. Use the profile name rather than an email address.
3. Configure [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
   for the intended owner, repository `clcdpc/prtg-helper`, workflow
   `build-test-publish.yaml` and environment `nuget-production`. Scope it to
   `Clc.Prtg` and allow new package creation for the first release.
   The workflow exchanges GitHub identity for temporary publishing access.
   No stored NuGet API key is required.

## Release checks

Use a fresh `vMAJOR.MINOR.PATCH` tag with an optional SemVer prerelease suffix.
The [version](../scripts/resolve_package_version.sh) and
[tag checks](../scripts/check_release_tag.sh) follow the CLC logging workflow.
The tag, triggering commit and checkout must agree. The commit must be
reachable from `origin/master`. The publication job downloads the tested
artifacts, checks both SHA-256 hashes and rechecks the remote tag and branch
immediately before login. Only that job has `id-token: write`.

NuGet receives the package and its [matching symbols](https://learn.microsoft.com/nuget/create-packages/symbol-packages-snupkg).
Confirm both on NuGet after an authorized release. If a push fails, inspect
the package and symbol status before retrying. Published versions cannot be
overwritten. Never move a tag to a different commit to retry a release.

The version and tag regression scripts run under Bash. The tag tests create
disposable local repositories and exercise both accepted and rejected refs.

```bash
bash scripts/test_package_version.sh
bash scripts/test_release_tag.sh
```
