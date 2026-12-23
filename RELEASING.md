# Releasing TotpAuthSharp

Releases are published by the **Release** GitHub Actions workflow (`.github/workflows/release.yml`) when a version tag is pushed. It builds and tests the code, then publishes the package to nuget.org and GitHub Packages and creates a GitHub release with the package files attached.

## One-time setup

The workflow signs in to nuget.org with [trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing). nuget.org checks that the request comes from this repository's release workflow and returns a key that lasts one hour, so there is no stored API key to renew.

1. On nuget.org, open your username menu > **Trusted Publishing** and add a policy:

   | Field | Value |
   |---|---|
   | Policy owner | `SmithSoftStudios` |
   | Repository Owner | `SmithSoft-Studios` |
   | Repository | `TotpAuthSharp` |
   | Workflow File | `release.yml` |
   | Environment | leave empty |

   If it asks for scopes, allow new versions of existing packages and limit the policy to `TotpAuthSharp`.
2. Save the nuget.org username (the profile name, not the email address) of the person who added the policy as a repository variable:
   ```
   gh variable set NUGET_USER --repo SmithSoft-Studios/TotpAuthSharp --body <nuget.org username>
   ```

If "Sign in to nuget.org" fails, check that the policy is active and matches the table, and that `NUGET_USER` is right. Renaming the repository or `release.yml` means updating the policy.

GitHub Packages normally needs no setup: the workflow uses the built-in `GITHUB_TOKEN`. The package there was first pushed by hand, so if the "Push to GitHub Packages" step fails with `403`, open the package on GitHub (organisation > Packages > TotpAuthSharp > Package settings), and under "Manage Actions access" add the TotpAuthSharp repository with the Write role.

## Releasing a version

1. **Update the version** in `TotpAuthSharp/TotpAuthSharp.csproj` (`<Version>`), and add a section for it under "What's New" in `README.md`. The README is shipped inside the package and shown on nuget.org.
2. **Check the samples.** The README samples should compile against the new version, and anything they rely on should still behave as described.
3. **Merge to `main`** through a pull request. The **CI** workflow must pass (Windows, Linux and Alpine).
4. **Tag the merge commit and push the tag.** The tag must be `v` followed by the exact project version, otherwise the workflow stops:
   ```
   git checkout main && git pull
   git tag -a v3.0.0 -m "TotpAuthSharp 3.0.0"
   git push origin v3.0.0
   ```
5. **Watch the run** under the repository's Actions tab, or with `gh run watch`. nuget.org then validates and indexes the package, which usually takes 10 to 15 minutes before it appears at https://www.nuget.org/packages/TotpAuthSharp.

To retry a failed release, re-run it from the Actions tab. A re-run uses the workflow as it was when the tag was pushed, so if the workflow itself has been fixed since, publish the existing tag with the current one instead:

```
gh workflow run release.yml --repo SmithSoft-Studios/TotpAuthSharp --ref main -f tag=v3.1.0
```

Retrying is safe: pushes use `--skip-duplicate`, and an existing GitHub release gets its files replaced instead of being duplicated. A version can never be overwritten on nuget.org. To withdraw one, unlist it on nuget.org and release a new version.

## After a major release

Package validation (`EnablePackageValidation` in the project file) compares the public API with the previous release, `PackageValidationBaselineVersion`. After publishing a new version, set the baseline to that version so the next release is checked against it. `TotpAuthSharp.Tests/Golden/public-api.txt` needs no change at that point: it is updated in the pull request that adds the members. When you do, delete `CompatibilitySuppressions.xml`, because its entries only apply to the old baseline.

## Publishing by hand

If Actions is unavailable, build on `main` and push the package yourself, with a short-lived key from https://www.nuget.org/account/apikeys:

```
dotnet test -c Release
cd TotpAuthSharp/bin/Release
dotnet nuget push "TotpAuthSharp.3.0.0.nupkg" --api-key <nuget.org key> --source https://api.nuget.org/v3/index.json --skip-duplicate
```

Use `dotnet test` or `dotnet build`, not `dotnet pack`: the project packs on build, and `dotnet pack` straight after a clean fails with NU5026.
