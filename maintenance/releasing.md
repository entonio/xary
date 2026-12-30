# Xary release guide

This guide covers maintainer release steps for NuGet, Maven Central, and npm. Never store credentials, tokens, or private keys in Git or this guide.

## Release checks

- Obtain explicit author approval for each registry upload.
- Recheck package ID and version availability immediately before an upload.
- Run the relevant SDK tests and inspect the package before publishing.
- Keep versions aligned in `sdks/csharp/Xary/Xary.csproj`, `sdks/java/pom.xml`, and `sdks/javascript/package.json`.
- Maven Central already contains `io.github.entonio:xary:1.0.0`; do not submit that version again.

| SDK | Registry | Publish command |
| --- | --- | --- |
| C# | NuGet (`Xary`) | GitHub Actions workflow; local fallback: `cd sdks/csharp && ./publish.sh` |
| Java | Maven Central | `cd sdks/java && ./publish.sh` |
| JavaScript | npm (`xary`) | `cd sdks/javascript && ./publish.sh` |

## NuGet

Use the [Publish NuGet workflow](../.github/workflows/publish-nuget.yml) from GitHub Actions on `main`. Choose **Run workflow**, enter the NuGet.org profile username, and type `Xary 1.0.0` as confirmation. The workflow checks the NuGet registration for that package version, obtains a short-lived API key through GitHub OIDC, then runs `sdks/csharp/publish.sh`, which tests, packs, and pushes the package.

Before the first upload:

- Confirm two-factor authentication on the NuGet.org account.
- Create a Trusted Publishing policy for owner `entonio`, repository `xary`, workflow file `publish-nuget.yml` (filename only), package `Xary`, and Push scope. Leave the optional environment blank.

The local C# publish script requires `NUGET_API_KEY`; prefer the GitHub OIDC workflow and never store a long-lived key in the repository.

## Maven Central

Maven Central published `io.github.entonio:xary:1.0.0`. For later releases, use `cd sdks/java && ./publish.sh` after updating the project version and verifying the target coordinates. The local Maven setup requires the `central` server entry in `~/.m2/settings.xml` and a GPG signing key. Keep token values and private signing material outside the repository.

## npm

For a later release, use `cd sdks/javascript && ./publish.sh` after updating the package version and checking registry availability. The npm account requires two-factor authentication.

## GitHub Pages

The visual companion deploys from branch `main` and folder `/docs`. Configure the Pages source in GitHub repository settings if that deployment source changes.
