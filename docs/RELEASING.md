# Releasing

A release is a git tag on GitHub, `v<major>.<minor>.<patch>`. The **Release** workflow on Forgejo turns it into a container image at `git.thefipster.de/felix/pitlane`.

| Git tag | Image tags |
|---|---|
| `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| `v1.2.3-rc1` | `1.2.3-rc1` |

## Cut a release

1. Check that CI on `main` is green.
2. Create the tag on GitHub, on a commit that is on `main`, for example with a GitHub release and its notes.
3. In Forgejo, open `felix/pitlane` → **Actions** → **Release** → **Run workflow** and enter the tag. There is no need to sync the mirror first.
4. When the run is done, change the image version in the deployment.

The run repeats every CI check on the tagged commit and pushes only if all of them pass. The SBOM and the full vulnerability report are attached to the run for 30 days.

Releasing an older version again moves `latest` and the other rolling tags back to it.

## When a check fails

- **Vulnerable NuGet package or image:** update it, merge to `main` and tag a new version. A tag that passed before can fail later, because the scan uses today's advisories.
- **The vulnerability doesn't affect Pitlane:** for the image scan, add its ID to `ci/.trivyignore` with a comment saying why. The exception counts only for tags that contain it.
- **Timeout while waiting for the tag:** check that the tag is on GitHub, then look at **Settings → Mirror Settings** in Forgejo.
- **403 while syncing the mirror:** `REPOSITORY_TOKEN` is missing `write:repository`.

## One-time setup in Forgejo

1. In `felix/pitlane` → **Settings**, enable **Actions** for the repository.
2. In your user settings → **Applications**, create two access tokens. Add them in the repository's **Settings → Actions → Secrets**:

| Secret | Scope | Used for |
|---|---|---|
| `REGISTRY_TOKEN` | `write:package` | pushing the image |
| `REPOSITORY_TOKEN` | `write:repository` | syncing the mirror |
