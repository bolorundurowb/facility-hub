# Contributing to Facility Hub

Thank you for your interest in contributing. This guide explains how to report problems and submit changes. Everyone taking part must follow the [code of conduct](CODE_OF_CONDUCT.md).

## Report a problem or suggest an idea

1. Search the [existing issues](https://github.com/bolorundurowb/facility-hub/issues) first.
2. Open a new issue with the bug report or feature request template.
3. Remove passwords, tokens and personal details from logs and screenshots.

Do not open a public issue for a security problem. Follow the [security policy](SECURITY.md) instead.

## Set up the project

Follow [Getting started](README.md#getting-started) in the README.

## Make a change

1. For a large change, open an issue first so that the approach can be agreed.
2. Fork the repository and create a branch from `dev`.
3. Keep the change focused on one purpose and match the style of the nearby code.
4. Follow the [design guideline](docs/design-guideline.md) when you change the web client.
5. Add or update tests when you change behaviour.
6. Run the checks below.
7. Open a pull request into `dev` and complete the template.

### Branches, commits and pull request titles

Use the GitHub issue number when there is one. Otherwise, use one of these prefixes:

| Prefix | Use it for |
| --- | --- |
| `ft` | Features |
| `ch` | Other changes |
| `bg` | Bug fixes |
| `doc` | Documentation |
| `tst` | Tests |

| Item | With an issue | Without an issue |
| --- | --- | --- |
| Branch | `123/fix-invitation-expiry` | `bg/fix-invitation-expiry` |
| Commit or pull request title | `#123: fix invitation expiry` | `bg: fix invitation expiry` |

### Checks

Build the API from the repository root:

```sh
dotnet build
```

Build and test the web client:

```sh
cd src/FacilityHub/ClientApp
npm ci
npm run build
npm test
```

Use `npm run test:coverage` to write a coverage report to `coverage/facilityhub`.

Run every test project affected by your change with `dotnet test <path-to-project>`. Tests that use a database may need Docker to be running.

### Releases

Before opening a release pull request from `dev` into `master`, increase `<Version>` in `src/FacilityHub/facilityhub.csproj` using semantic versioning (`major.minor.patch`). This is the version of the complete application, including the web client. The release workflow checks that the version is greater than the one on `master`.

Merging into `master` builds and publishes the application image to GitHub Container Registry and Docker Hub with the full version, major and minor version, and `latest` tags. Once both images are published, the workflow creates the matching Git tag and publishes a GitHub release with generated release notes.

The release workflow uses the `container-release` GitHub Actions environment, which permits deployments only from the `master` branch. Store `GHCR_TOKEN` and `DOCKERHUB_TOKEN` as environment secrets and remove any repository-level copies. Pull request workflows use read-only repository permissions and require no publishing credentials. Keep the registry tokens scoped to writing the application's images and rotate them when necessary.

### Database changes

Generate migrations with the Entity Framework Core tools rather than writing them by hand:

```sh
dotnet tool install --global dotnet-ef
dotnet ef migrations add <MigrationName> --project src/FacilityHub
```

Read the generated migration before you commit it, and check that it contains only the change you intended. Do not edit a migration that has already been merged.

## Licence

By contributing, you agree that your contributions are licensed under the project's [AGPL-3.0 licence](LICENSE).
