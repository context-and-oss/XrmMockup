# Release process

Core, metadata and permission analyzer releases are independent. A newly pushed
**annotated** product tag selects the package and version. Its nonblank Markdown
annotation is the sole release-note source for the package and symbol manifests'
`PackageReleaseNotes` and the published GitHub Release body. The saved Markdown
and GitHub body preserve the annotation; NuGet normalizes surrounding whitespace
and XML line endings without changing its prose.
Product labels help select PRs for each tool, but never generate or validate release
notes. There are no change-type label requirements, generated changelogs, history
commits, manual release previews or alternate generated descriptions.

| Tag prefix | NuGet.org package | CLI |
| --- | --- | --- |
| `core-v` | `XrmMockup365` | Library only |
| `metadata-v` | `XrmMockup.MetadataGenerator` | `xrmmockup-metadata` |
| `permissions-v` | `XrmMockup.PermissionAnalyzer` | `xrmmockup-permissions` |

The former note files are frozen in [the archive](docs/archive/release-notes/README.md).
Their pending entries are historical, not publication records. They are no longer
packaged. New release history lives in GitHub Releases.

## Maintainer setup

- Merge the migration to `master` in `context-and-oss/XrmMockup` before testing tags.
  Trusted release scripts are checked out from the repository's default branch.
- Keep the normal **ci** required check and source PR review. Remove obsolete
  **PR release labels**, **PR product labels**, **PR change category**, **validate**
  and any globally required path-filtered **Release automation tests** rules. Use
  **PR product labels** instead: select one or more of `product:core`,
  `product:metadata`, `product:permissions`, or the exclusive `product:none`.
  **Set up product labels** provisions only those labels. Retire old `change:*` labels
  manually if desired. Titles have no required change-type prefix. Product labels
  remain useful for maintainer/FlightControl PR selection; the release pipeline
  does not read PR metadata. Changelog generation and its old validation are gone.
- Keep `NUGET_USER` and NuGet Trusted Publishing policies for `release.yml` and all
  three IDs. If migrating from the old owner, check their repository binding.
- Set the repository Actions variable `FLIGHTCONTROL_ORIGIN` to
  `https://flightcontrol.greenforest-a19d0422.swedencentral.azurecontainerapps.io`.
  This is a public HTTPS origin, not a secret. No FlightControl credentials or
  private-repository access are needed by runners.
- Allow Actions `contents: write` and OIDC `id-token: write` for the publish job.
  The build job and ordinary CI stay read-only. No workflow writes branches or tags.
- Register each stream separately in FlightControl with `.github/workflows/release.yml`,
  branch `master`, and the exact prefixes above. All streams support prereleases.
  Review GitHub App installation access to this repository and tag rules allowing
  the App to create the three distinct prefixes on reviewed release commits.
- Test all three streams in a test repository, not by publishing throwaway versions
  to these production NuGet IDs. Configure test packages and their publishing policy.

## Choose a release

1. Review a commit on `master` and confirm CI is green. Choose a new semantic version
   for the selected product (for example `1.2.3` or `1.2.3-rc.1`). Numeric identifiers
   must not have leading zeroes; `+build` metadata is not accepted. NuGet versions
   cannot be overwritten. The pipeline no longer queries PR metadata or enforces
   a generated pending-change list or a previous-release boundary.
2. Supply complete public Markdown notes in the tag annotation. FlightControl can
   create this tag; for a maintainer-created tag, use a file, not a title-only message:

   ```bash
   git tag -a metadata-v1.2.3 <reviewed-source-sha> -F /path/to/release-notes.md
   ```

   Push the new tag through your normal authorized release process. Do not create,
   force-move or replace tags from the release workflow. The package version is
   exactly the portion after its registered prefix. Lightweight and empty/whitespace
   tags fail before any publishing. Terminal detached tag signatures are excluded
   from the release prose; all other annotation text is read as data, not evaluated.
3. The tag push runs the Windows release workflow. There is no manual publish mode.
   Existing tag updates and deletions do not start builds. Per-product concurrency
   retains the existing `queue: max`, with `cancel-in-progress: false`.

## Pipeline

1. Fetch full tag objects, check the annotated tag, resolve its exact commit and
   compare it with both the push-event SHA and checked-out HEAD. Write the annotation
   to `.release/notes.md` and generate product-scoped `.release/version.props` before
   restore/build. No tracked release-note file is rewritten.
2. Build and test the full solution, preserving Windows/.NET Framework and .NET 10
   coverage. Pack only the selected product and its matching `.snupkg`. Validate
   ID/version, exactly one package/symbol pair and annotation-backed manifest notes.
   Development builds keep development versions and notes.
3. For the two CLIs, derive a root-help plan from the registered `RootCommand` and
   the project's `ToolCommandName`, then install the exact local package using an
   isolated feed configuration. Both CLIs currently have no subcommands; the adapter
   fails if subcommand registrations appear, requiring command-tree enumeration
   before a release. Capture only public help, without live Dataverse authentication.
4. Download `/ci/v1/capture-cli-help.mjs` from `FLIGHTCONTROL_ORIGIN` over HTTPS and
   verify the pinned SHA-256 before running it. An outdated-helper warning is advisory;
   download or checksum failure stops the release. Attach the generated
   `flightcontrol-cli-help.json` to the same GitHub Release as the package/symbol pair.
   The helper and help output are not committed. Library releases skip capture.
5. Upload the recovery artifact. In the publish job, revalidate the exact tag object,
   commit, annotation and package notes before obtaining NuGet credentials. Reject an
   existing GitHub Release before feed publication. Push the `.nupkg` once; the same
   NuGet command publishes its matching `.snupkg`.
6. Only after the feed push succeeds, create one nondraft GitHub Release for the
   existing tag with `--verify-tag` and `--notes-file .release/notes.md`. Never generate
   substitute notes, overwrite a release, create a tag or dispatch a history writer.
   Prereleases are marked and never Latest; only stable core releases use Latest.
   FlightControl handles documentation after publication.

## Checks and recovery

Run `pwsh -NoProfile -File scripts/release/Test-Release.ps1` for offline tests of all
routes, semantic versions, annotated/lightweight/blank tags, literal notes, event
binding, tag replacement, help plans and annotation-backed package/symbol archives.
The Node subset can also run with `node --test scripts/release/Test-Release.mjs`.
These tests do not publish or require GitHub/NuGet credentials. Release builds run
these checks as well as the ordinary full solution tests.

NuGet and GitHub publication are not atomic. A timeout or symbol failure can happen
after NuGet accepts the package. Inspect the feed before any retry; never blindly
rerun or skip duplicates. Use the saved matching notes, help and packages to complete
an interrupted GitHub Release or symbol upload manually, without moving its successful
tag or republishing the version. If a release already exists, inspect it rather than
rerunning; retry documentation in FlightControl if that alone failed.

Maintainers must still verify Windows builds, actual packaged CLI help, the public
HTTPS helper download from a runner, per-stream queueing, OIDC/NuGet symbols, release
asset/body/prerelease behavior, and FlightControl discovery in a test repository.
A system administrator reviews and enables registration after those tests and the
workflow merge; a registration draft alone does not enable the tool.
