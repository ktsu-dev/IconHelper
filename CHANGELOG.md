## v1.6.9-pre.5 (prerelease)

Changes since v1.6.9-pre.4:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.6.9-pre.4 (prerelease)

Changes since v1.6.9-pre.3:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.6.9-pre.3 (prerelease)

Changes since v1.6.9-pre.2:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.6.9-pre.2 (prerelease)

Changes since v1.6.9-pre.1:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.6.9-pre.1 (prerelease)

Changes since v1.6.8:

- Bump Polyfill from 12.1.0 to 12.2.0 (dependabot[bot])
- Bump the ktsu group with 3 updates (dependabot[bot])
- Pin ktsu SDKs to one version (github-actions[bot])

## v1.6.8 (patch)

Changes since v1.6.7:

- Merge remote-tracking branch 'origin/main' into fix/190-empty-input-on-stderr (Claude)
- Merge remote-tracking branch 'origin/main' into fix/191-help-version-on-stdout (Claude)
- Write --help and --version to stdout [patch] (Claude)
- Write the nothing-to-process warning to stderr [patch] (Claude)

## v1.6.8-pre.1 (prerelease)

Changes since v1.6.7:

- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.6.7 (patch)

Changes since v1.6.6:

- Ask the file system, not the OS, whether two paths are one [patch] (Claude)
- Merge main into fix/161-keep-transparent-colour (Claude)
- Keep the target colour in transparent pixels of saved PNGs (Claude)

## v1.6.7-pre.2 (prerelease)

Changes since v1.6.7-pre.1:

- Bump Polyfill from 12.0.0 to 12.1.0 (dependabot[bot])

## v1.6.7-pre.1 (prerelease)

Changes since v1.6.6:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.6.6 (patch)

Changes since v1.6.5:

- Scale wide or tall artwork before squaring it [patch] (Claude)

## v1.6.5 (patch)

Changes since v1.6.4:

- Merge main into fix/132-opaque-max-value (Claude)
- Merge main into fix/149-drop-new-png-skip (Claude)
- Decide the all-black glyph case from fully opaque pixels only [patch] (Claude)
- Process inputs named *.new.png instead of silently skipping them [patch] (Claude)

## v1.6.4 (patch)

Changes since v1.6.3:

- Remove the stale test that expects "transparent" to parse [patch] (Claude)
- Cover ResolveLinks' fallbacks for link loops and self-nesting links [patch] (Claude)
- Build the console-stream test images with ktsu.Imaging (Claude)
- Merge remote-tracking branch 'origin/main' into fix/158-reject-transparent-color (matt-edmondson)
- Merge main into fix/green-is-008000-169 (matt-edmondson)
- Merge main into fix/167-reject-unbound-arguments (matt-edmondson)
- Merge main into fix/157-symlinked-output (matt-edmondson)
- Merge main into fix/153-padding-overflow (matt-edmondson)
- Merge main into fix/150-diagnostics-to-stderr (matt-edmondson)
- Revert the ImageSharp 3.2.0 bump: it needs a Six Labors license key in CI (matt-edmondson)
- Bump SixLabors.ImageSharp from 3.1.12 to 3.2.0 so restore passes NuGet audit (matt-edmondson)
- Paint --color green as #008000 again, not lime [patch] (matt-edmondson)
- Exit 1 for a stray argument instead of silently dropping it [patch] (Claude)
- Refuse an --output that reaches --input through a symlink [patch] (Claude)
- Reject a fully transparent --color instead of painting icons black [patch] (Claude)
- Reject a padding whose double overflows instead of letting it pass validation [patch] (Claude)
- Write diagnostics to stderr so discarding stdout no longer hides why a run failed [patch] (Claude)

## v1.6.3 (patch)

Changes since v1.6.2:

- Merge remote-tracking branch 'origin/main' into fix/163-finder-icon-file (Claude)
- Port the collision-order test to ktsu.Imaging after main replaced ImageSharp (Claude)
- Merge main into fix/171-ordinal-input-order (Claude)
- Merge main into fix/162-read-only-output-folder (Claude)
- Revert the ImageSharp 3.2.0 bump: 3.2.0 needs a Six Labors licence key in CI (Claude)
- Bump SixLabors.ImageSharp to 3.2.0 so restore passes NU1903 (Claude)
- Drop a README example that only collides on case-insensitive platforms (Claude)
- Keep the ordinally first input when base names collide, on every platform [patch] (Claude)
- Revert the ImageSharp 3.2.0 bump: 3.2.0 fails CI without a Six Labors license (Claude)
- Revert the ImageSharp 3.2.0 bump: 3.2.0 fails CI without a Six Labors license (Claude)
- Bump SixLabors.ImageSharp to 3.2.0 so restore passes NU1903 (Claude)
- Bump SixLabors.ImageSharp to 3.2.0 so restore passes NU1903 (Claude)
- Exit 1 for an existing output folder that can't be written to [patch] (Claude)
- Skip Finder's Icon\r folder-icon file instead of failing it [patch] (Claude)

## v1.6.2 (patch)

Changes since v1.6.1:

- ci: call the shared Update SDKs workflow instead of the inline script (#187) (matt-edmondson)
- Merge main into dependabot/nuget/MSTest.Sdk-4.5.3 (Claude)

## v1.6.1 (patch)

Changes since v1.6.0:

- Exit 1 and name the skipped subfolders when the input has nothing to process [patch] (#178) (matt-edmondson)
- Write each output through a temporary file so a failed save keeps the earlier icon [patch] (#177) (matt-edmondson)
- Keep an opaque black background transparent behind dim artwork [patch] (#173) (matt-edmondson)

## v1.6.0 (minor)

Changes since v1.5.0:

- Drop the ImageSharp tags from TAGS.md [patch] (Claude)
- Regenerate gold masters for the ktsu.Imaging resampler (matt-edmondson)
- Use Path.Join for test file paths the PR touched (Claude)
- Replace ImageSharp with ktsu.Imaging [minor] (Claude)
- Cover Execute's validation branch and make Run a one-line wrapper (Claude)
- Use Path.Join in the new Execute tests, as the code-quality check asks (Claude)
- Exit 1 for an output folder that can't be created instead of crashing [patch] (Claude)
- Suppress the unpatched ImageSharp 3.1.12 advisories so restore passes (matt-edmondson)
- Use Path.Join for the metadata test's fixture paths [patch] (Claude)
- Skip Finder and Explorer metadata files instead of counting them as failed [patch] (Claude)
- Accept padding that leaves one pixel of content on odd and tiny sizes [patch] (Claude)
- Use Path.Join for the collision test's input paths (Claude)
- Report inputs that share an output name, and reject --output equal to --input [patch] (Claude)
- Reduce an animated input to its first frame [patch] (Claude)
- Move CI onto the shared ci-shared.yml pipeline (Claude)
- Reject a negative padding and a non-positive size [patch] (Claude)
- Skip generated icons by file name, not by full path [patch] (Claude)
- Clamp padding to the canvas the artwork actually gets [patch] (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)

## v1.5.17 (patch)

Changes since v1.5.16:

- Cover Execute's validation branch and make Run a one-line wrapper (Claude)
- Use Path.Join in the new Execute tests, as the code-quality check asks (Claude)
- Exit 1 for an output folder that can't be created instead of crashing [patch] (Claude)

## v1.5.17-pre.1 (prerelease)

Changes since v1.5.16:

- Bump Polyfill from 11.4.3 to 11.4.5 (dependabot[bot])
- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.16 (patch)

Changes since v1.5.15:

- Accept padding that leaves one pixel of content on odd and tiny sizes [patch] (Claude)

## v1.5.15 (patch)

Changes since v1.5.14:

- Suppress the unpatched ImageSharp 3.1.12 advisories so restore passes (matt-edmondson)
- Use Path.Join for the metadata test's fixture paths [patch] (Claude)
- Skip Finder and Explorer metadata files instead of counting them as failed [patch] (Claude)

## v1.5.14 (patch)

Changes since v1.5.13:

- Use Path.Join for the collision test's input paths (Claude)
- Report inputs that share an output name, and reject --output equal to --input [patch] (Claude)
- Reduce an animated input to its first frame [patch] (Claude)

## v1.5.14-pre.6 (prerelease)

Changes since v1.5.14-pre.5:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.14-pre.5 (prerelease)

Changes since v1.5.14-pre.4:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.5.14-pre.4 (prerelease)

Changes since v1.5.14-pre.3:

- Bump Polyfill from 11.4.1 to 11.4.3 (dependabot[bot])

## v1.5.14-pre.3 (prerelease)

Changes since v1.5.14-pre.2:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.14-pre.2 (prerelease)

Changes since v1.5.14-pre.1:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.14-pre.1 (prerelease)

Changes since v1.5.13:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.5.13 (patch)

Changes since v1.5.12:

- Move CI onto the shared ci-shared.yml pipeline (Claude)

## v1.5.13-pre.1 (prerelease)

Changes since v1.5.12:

- Bump Polyfill from 11.4.0 to 11.4.1 (dependabot[bot])
- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.5.12 (patch)

Changes since v1.5.11:

- Reject a negative padding and a non-positive size [patch] (Claude)
- Skip generated icons by file name, not by full path [patch] (Claude)

## v1.5.11 (patch)

Changes since v1.5.10:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.10 (patch)

Changes since v1.5.9:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.5.9 (patch)

Changes since v1.5.8:

- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.5.8 (patch)

Changes since v1.5.7:

- Clamp padding to the canvas the artwork actually gets [patch] (Claude)

## v1.5.7 (patch)

Changes since v1.5.6:

- Bump Polyfill from 11.3.0 to 11.4.0 (dependabot[bot])
- Bump the ktsu group with 13 updates (dependabot[bot])

## v1.5.6 (patch)

Changes since v1.5.5:

- Bump the ktsu group with 13 updates (dependabot[bot])

## v1.5.5 (patch)

Changes since v1.5.4:

- Bump MSTest.Sdk from 4.4.0 to 4.4.1 (dependabot[bot])
- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.5.4 (patch)

Changes since v1.5.3:

- Bump the ktsu group with 13 updates (dependabot[bot])

## v1.5.3 (patch)

Changes since v1.5.2:

- Gate Dependabot auto-merge on CI actually being green (Claude)

## v1.5.2 (patch)

Changes since v1.5.1:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.5.1 (patch)

Changes since v1.5.0:

- Bump the ktsu group with 13 updates (dependabot[bot])

## v1.5.0 (minor)

Changes since v1.4.0:

- Extract NormalizedIntensity to address two SonarQube findings (Claude)
- Update DESCRIPTION.md and TAGS.md for the coverage output (Claude)
- Emit coverage masks: merge brightness into alpha, flat colour in RGB (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)
- Refactor build and distribution instructions in CLAUDE.md; update project SDKs in IconHelper.csproj; enhance README.md with installation details and usage examples; add icon.png for tool branding (matt-edmondson)
- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)
- Stop Update SDKs failing when there is nothing to update (matt-edmondson)
- Add PrivateAssets="all" to Polyfill package reference to fix KTSU0007 [patch] (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- chore: update ktsu.Sdk to 2.21.1 [patch] (matt-edmondson)
- [patch] Explain the algorithm and its rationale in the README (matt-edmondson)

## v1.4.26 (patch)

Changes since v1.4.25:

- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.4.25 (patch)

Changes since v1.4.24:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.4.24 (patch)

Changes since v1.4.23:

- Bump Polyfill from 11.2.0 to 11.3.0 (dependabot[bot])
- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.23 (patch)

Changes since v1.4.22:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.22 (patch)

Changes since v1.4.21:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.21 (patch)

Changes since v1.4.20:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.20 (patch)

Changes since v1.4.19:

- Bump MSTest.Sdk from 4.3.3 to 4.4.0 (dependabot[bot])
- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.4.19 (patch)

Changes since v1.4.18:

- Refactor build and distribution instructions in CLAUDE.md; update project SDKs in IconHelper.csproj; enhance README.md with installation details and usage examples; add icon.png for tool branding (matt-edmondson)

## v1.4.18 (patch)

Changes since v1.4.17:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.17 (patch)

Changes since v1.4.16:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.4.16 (patch)

No significant changes detected since v1.4.15.

## v1.4.15 (patch)

Changes since v1.4.14:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.4.14 (patch)

Changes since v1.4.13:

- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)

## v1.4.13 (patch)

Changes since v1.4.12:

- Bump the ktsu group with 12 updates (dependabot[bot])

## v1.4.12 (patch)

No significant changes detected since v1.4.11.

## v1.4.11 (patch)

Changes since v1.4.10:

- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.4.10 (patch)

Changes since v1.4.9:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.4.9 (patch)

Changes since v1.4.8:

- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)

## v1.4.8 (patch)

Changes since v1.4.7:

- Stop Update SDKs failing when there is nothing to update (matt-edmondson)

## v1.4.7 (patch)

Changes since v1.4.6:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.4.6 (patch)

Changes since v1.4.5:

- Add PrivateAssets="all" to Polyfill package reference to fix KTSU0007 [patch] (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)

## v1.4.5 (patch)

Changes since v1.4.4:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.4.4 (patch)

Changes since v1.4.3:

- chore: update ktsu.Sdk to 2.21.1 [patch] (matt-edmondson)

## v1.4.3 (patch)

Changes since v1.4.2:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.4.2 (patch)

Changes since v1.4.1:

- Bump the ktsu group with 4 updates (dependabot[bot])

## v1.4.1 (patch)

Changes since v1.4.0:

- [patch] Explain the algorithm and its rationale in the README (matt-edmondson)

## v1.4.0 (minor)

Changes since v1.3.0:

- [patch] Modernize the MSTest assertions the analyzer flagged (matt-edmondson)
- [patch] Clear the two SonarCloud smells in the image pipeline (matt-edmondson)
- [minor] Adopt ktsu.Semantics for paths and colours (matt-edmondson)
- [patch] Pin the component detection action to a full commit SHA (matt-edmondson)
- [patch] Key the NuGet cache on the files that actually pin versions (matt-edmondson)
- [patch] Update all GitHub Actions off the deprecated Node runtimes (matt-edmondson)
- [patch] Read the Sonar token from the environment instead of expanding it in the run block (matt-edmondson)
- [patch] Scope Sonar analysis to the workspace, narrow workflow permissions (matt-edmondson)

## v1.3.2 (patch)

Changes since v1.3.1:

- [patch] Pin the component detection action to a full commit SHA (matt-edmondson)
- [patch] Key the NuGet cache on the files that actually pin versions (matt-edmondson)
- [patch] Update all GitHub Actions off the deprecated Node runtimes (matt-edmondson)

## v1.3.1 (patch)

Changes since v1.3.0:

- [patch] Read the Sonar token from the environment instead of expanding it in the run block (matt-edmondson)
- [patch] Scope Sonar analysis to the workspace, narrow workflow permissions (matt-edmondson)

## v1.3.0 (minor)

Changes since v1.2.0:

- [minor] Fix icon cropping bugs, harden batch processing, add test suite (matt-edmondson)
- chore: remove unused SourceLink package versions (matt-edmondson)
- chore: adjust ImageSharp version and remove SourceLink refs (matt-edmondson)
- Add TAGS.md with NuGet package tags (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Remove legacy build scripts (matt-edmondson)
- Remove .github\workflows\project.yml (matt-edmondson)
- Remove Polyfill package reference from project file because it is in the sdk now (matt-edmondson)
- Add Directory.Build.props and Directory.Build.targets files; clean up IconHelper.csproj formatting (matt-edmondson)
- Update package versions in Directory.Packages.props (matt-edmondson)
- Update package management and improve code clarity (matt-edmondson)
- Update .editorconfig, .gitignore, and .runsettings for improved settings and new files; modify PSBuild.psm1 for enhanced build and publish processes (matt-edmondson)
- Remove Directory.Build.props and Directory.Build.targets files; add copyright headers to IconHelper files; delete unused PowerShell scripts for metadata and version management. (matt-edmondson)
- Update README and project file for ktsu.IconHelper (matt-edmondson)
- Update packages (matt-edmondson)

## v1.2.24 (patch)

Changes since v1.2.23:

- Bump MSTest.Sdk from 4.3.2 to 4.3.3 (dependabot[bot])

## v1.2.23 (patch)

Changes since v1.2.22:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.2.22 (patch)

Changes since v1.2.21:

- Bump MSTest.Sdk from 4.3.0 to 4.3.2 (dependabot[bot])

## v1.2.21 (patch)

Changes since v1.2.20:

- Bump MSTest.Sdk from 4.2.3 to 4.3.0 (dependabot[bot])

## v1.2.20 (patch)

Changes since v1.2.19:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.2.19 (patch)

Changes since v1.2.18:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.2.18 (patch)

Changes since v1.2.17:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.2.17 (patch)

Changes since v1.2.16:

- chore: remove unused SourceLink package versions (matt-edmondson)
- chore: adjust ImageSharp version and remove SourceLink refs (matt-edmondson)

## v1.2.16 (patch)

Changes since v1.2.15:

- Add TAGS.md with NuGet package tags (matt-edmondson)

## v1.2.15 (patch)

Changes since v1.2.14:

- Bump MSTest.Sdk from 4.2.1 to 4.2.2 (dependabot[bot])

## v1.2.14 (patch)

Changes since v1.2.13:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.2.13 (patch)

Changes since v1.2.12:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.2.12 (patch)

Changes since v1.2.11:

- Bump MSTest.Sdk from 4.1.0 to 4.2.1 (dependabot[bot])

## v1.2.11 (patch)

Changes since v1.2.10:

- Sync .github\workflows\dotnet.yml (KtsuTools)

## v1.2.11-pre.1 (prerelease)

Changes since v1.2.10:

- Sync .github\workflows\dotnet.yml (KtsuTools)

## v1.2.10 (patch)

Changes since v1.2.9:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.2.9 (patch)

Changes since v1.2.8:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.2.9-pre.1 (prerelease)

Changes since v1.2.8:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.2.8 (patch)

Changes since v1.2.7:

- Remove legacy build scripts (matt-edmondson)

## v1.2.7 (patch)

Changes since v1.2.6:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])
- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Bump MSTest.Sdk from 4.0.2 to 4.1.0 (dependabot[bot])
- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync global.json (ktsu[bot])
- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])
- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])
- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])
- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.2.7-pre.10 (prerelease)

Changes since v1.2.7-pre.9:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])

## v1.2.7-pre.9 (prerelease)

Changes since v1.2.7-pre.8:

- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])

## v1.2.7-pre.8 (prerelease)

Changes since v1.2.7-pre.7:

- Bump MSTest.Sdk from 4.0.2 to 4.1.0 (dependabot[bot])

## v1.2.7-pre.7 (prerelease)

Changes since v1.2.7-pre.6:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])

## v1.2.7-pre.6 (prerelease)

Changes since v1.2.7-pre.5:

- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.2.7-pre.5 (prerelease)

Changes since v1.2.7-pre.4:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.2.7-pre.4 (prerelease)

Changes since v1.2.7-pre.3:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])

## v1.2.7-pre.3 (prerelease)

Changes since v1.2.7-pre.2:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])

## v1.2.7-pre.2 (prerelease)

Changes since v1.2.7-pre.1:

- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])
- Sync global.json (ktsu[bot])
- Sync COPYRIGHT.md (ktsu[bot])

## v1.2.7-pre.1 (prerelease)

Changes since v1.2.6:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.2.6 (patch)

Changes since v1.2.5:

- Remove .github\workflows\project.yml (matt-edmondson)

## v1.2.6-pre.6 (prerelease)

Changes since v1.2.6-pre.5:

- Bump the ktsu group with 3 updates (dependabot[bot])

## v1.2.6-pre.5 (prerelease)

Changes since v1.2.6-pre.4:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.2.6-pre.4 (prerelease)

Changes since v1.2.6-pre.3:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .gitignore (ktsu[bot])

## v1.2.6-pre.3 (prerelease)

Changes since v1.2.6-pre.2:

- Bump the ktsu group with 1 update (dependabot[bot])
- Bump the ktsu group with 1 update (dependabot[bot])

## v1.2.6-pre.2 (prerelease)

Changes since v1.2.6-pre.1:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\update-winget-manifests.ps1 (ktsu[bot])

## v1.2.6-pre.1 (prerelease)

Changes since v1.2.5:

- Sync global.json (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync .github\workflows\update-sdks.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .gitignore (ktsu[bot])
- Bump the ktsu group with 4 updates (dependabot[bot])
- Bump the microsoft group with 2 updates (dependabot[bot])
- Bump Polyfill from 8.8.0 to 9.7.1 (dependabot[bot])

## v1.2.5 (patch)

Changes since v1.2.4:

- Remove Polyfill package reference from project file because it is in the sdk now (matt-edmondson)

## v1.2.4 (patch)

Changes since v1.2.3:

- Add Directory.Build.props and Directory.Build.targets files; clean up IconHelper.csproj formatting (matt-edmondson)

## v1.2.3 (patch)

Changes since v1.2.2:

- Update package versions in Directory.Packages.props (matt-edmondson)
- Update package management and improve code clarity (matt-edmondson)
- Update .editorconfig, .gitignore, and .runsettings for improved settings and new files; modify PSBuild.psm1 for enhanced build and publish processes (matt-edmondson)

## v1.2.3-pre.21 (prerelease)

Changes since v1.2.3-pre.20:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.2.3-pre.20 (prerelease)

Changes since v1.2.3-pre.19:

- Bump SixLabors.ImageSharp from 3.1.8 to 3.1.9 (dependabot[bot])

## v1.2.3-pre.19 (prerelease)

Changes since v1.2.3-pre.18:

- Update ktsu.Extensions to 1.5.6 (dependabot[bot])

## v1.2.3-pre.18 (prerelease)

Changes since v1.2.3-pre.17:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .gitattributes (ktsu[bot])
- Sync .gitignore (ktsu[bot])
- Sync .mailmap (ktsu[bot])
- Sync .runsettings (ktsu[bot])

## v1.2.3-pre.17 (prerelease)

Changes since v1.2.3-pre.16:

- Update: - ktsu.CaseConverter to 1.3.2 - ktsu.Extensions to 1.5.5 (dependabot[bot])

## v1.2.3-pre.16 (prerelease)

Changes since v1.2.3-pre.15:

- Sync scripts\PSBuild.psm1 (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .gitattributes (ktsu[bot])
- Sync .gitignore (ktsu[bot])
- Sync .mailmap (ktsu[bot])
- Sync .runsettings (ktsu[bot])

## v1.2.3-pre.15 (prerelease)

No significant changes detected since v1.2.3-pre.14.

## v1.2.3-pre.14 (prerelease)

No significant changes detected since v1.2.3-pre.13.

## v1.2.3-pre.13 (prerelease)

No significant changes detected since v1.2.3-pre.12.

## v1.2.3-pre.12 (prerelease)

No significant changes detected since v1.2.3-pre.11.

## v1.2.3-pre.11 (prerelease)

No significant changes detected since v1.2.3-pre.10.

## v1.2.3-pre.10 (prerelease)

No significant changes detected since v1.2.3-pre.9.

## v1.2.3-pre.9 (prerelease)

No significant changes detected since v1.2.3-pre.8.

## v1.2.3-pre.8 (prerelease)

No significant changes detected since v1.2.3-pre.7.

## v1.2.3-pre.7 (prerelease)

No significant changes detected since v1.2.3-pre.6.

## v1.2.3-pre.6 (prerelease)

No significant changes detected since v1.2.3-pre.5.

## v1.2.3-pre.5 (prerelease)

No significant changes detected since v1.2.3-pre.4.

## v1.2.3-pre.4 (prerelease)

No significant changes detected since v1.2.3-pre.3.

## v1.2.3-pre.3 (prerelease)

Changes since v1.2.3-pre.2:

- Update: - ktsu.CaseConverter to 1.3.1 - ktsu.Extensions to 1.5.3 (dependabot[bot])

## v1.2.3-pre.2 (prerelease)

No significant changes detected since v1.2.3-pre.1.

## v1.2.3-pre.1 (prerelease)

Changes since v1.2.2:

- Sync scripts\PSBuild.psm1 (ktsu[bot])

## v1.2.2 (patch)

Changes since v1.2.1:

- Remove Directory.Build.props and Directory.Build.targets files; add copyright headers to IconHelper files; delete unused PowerShell scripts for metadata and version management. (matt-edmondson)
- Update README and project file for ktsu.IconHelper (matt-edmondson)

## v1.2.2-pre.6 (prerelease)

Changes since v1.2.2-pre.5:

- Bump SixLabors.ImageSharp from 3.1.7 to 3.1.8 (dependabot[bot])

## v1.2.2-pre.5 (prerelease)

Changes since v1.2.2-pre.4:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .runsettings (ktsu[bot])

## v1.2.2-pre.4 (prerelease)

Changes since v1.2.2-pre.3:

- Bump ktsu.Extensions from 1.5.1 to 1.5.2 in the ktsu group (dependabot[bot])

## v1.2.2-pre.3 (prerelease)

Changes since v1.2.2-pre.2:

- Bump Microsoft.DotNet.ILCompiler in the microsoft group (dependabot[bot])

## v1.2.2-pre.2 (prerelease)

Changes since v1.2.2-pre.1:

- Sync .editorconfig (ktsu[bot])

## v1.2.2-pre.1 (prerelease)

Changes since v1.2.1:

- Bump ktsu.Extensions from 1.5.0 to 1.5.1 in the ktsu group (dependabot[bot])

## v1.2.1 (patch)

Changes since v1.2.0:

- Update packages (matt-edmondson)

## v1.2.0 (minor)

Changes since v1.1.0:

- Add LICENSE template (matt-edmondson)
- Update packages (matt-edmondson)

## v1.1.1 (patch)

Changes since v1.1.0:

- Update packages (matt-edmondson)

## v1.1.1-pre.6 (prerelease)

Changes since v1.1.1-pre.5:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.1.1-pre.5 (prerelease)

Changes since v1.1.1-pre.4:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])
- Sync .editorconfig (ktsu[bot])
- Sync .gitignore (ktsu[bot])
- Sync Directory.Build.targets (ktsu[bot])

## v1.1.1-pre.4 (prerelease)

Changes since v1.1.1-pre.3:

- Bump Microsoft.DotNet.ILCompiler in the microsoft group (dependabot[bot])

## v1.1.1-pre.3 (prerelease)

Changes since v1.1.1-pre.2:

- Bump SixLabors.ImageSharp from 3.1.6 to 3.1.7 (dependabot[bot])

## v1.1.1-pre.2 (prerelease)

Changes since v1.1.1-pre.1:

- Bump ktsu.Extensions from 1.3.2 to 1.4.0 in the ktsu group (dependabot[bot])

## v1.1.1-pre.1 (prerelease)

Changes since v1.1.0:

- Bump ktsu.CaseConverter from 1.1.1 to 1.2.0 in the ktsu group (dependabot[bot])

## v1.1.0 (minor)

Changes since v1.0.5-pre.4:

- Apple new editorconfig (matt-edmondson)

## v1.0.5-pre.4 (prerelease)

Changes since v1.0.5-pre.3:

- Bump Microsoft.DotNet.ILCompiler in the microsoft group (dependabot[bot])

## v1.0.5-pre.3 (prerelease)

Changes since v1.0.5-pre.2:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.0.5-pre.2 (prerelease)

Changes since v1.0.5-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.5-pre.1 (prerelease)

Changes since v1.0.4:

- Review feedback (Damon3000s)
- Review feedback (Damon3000s)
- Review feedback (Damon3000s)
- Delete accidentally added file (Damon3000s)
- Review feedback (Damon3000s)
- Delete generate-launcher-icons.bat (matt-edmondson)
- Add optional padding to the image (Damon3000s)
- Delete icon.png (matt-edmondson)
- Add automation scripts for metadata generation and project management (matt-edmondson)

## v1.0.4

No significant changes detected since v1.0.4-pre.33.

## v1.0.4-pre.33 (prerelease)

Changes since v1.0.4-pre.32:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4-pre.32 (prerelease)

Changes since v1.0.4-pre.31:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4-pre.31 (prerelease)

No significant changes detected since v1.0.4-pre.30.

## v1.0.4-pre.30 (prerelease)

No significant changes detected since v1.0.4-pre.29.

## v1.0.4-pre.29 (prerelease)

Changes since v1.0.4-pre.28:

- Bump MSTest from 3.7.2 to 3.7.3 (dependabot[bot])

## v1.0.4-pre.28 (prerelease)

No significant changes detected since v1.0.4-pre.27.

## v1.0.4-pre.27 (prerelease)

No significant changes detected since v1.0.4-pre.26.

## v1.0.4-pre.26 (prerelease)

Changes since v1.0.4-pre.25:

- Bump MSTest from 3.7.1 to 3.7.2 (dependabot[bot])

## v1.0.4-pre.25 (prerelease)

Changes since v1.0.4-pre.24:

- Bump coverlet.collector from 6.0.3 to 6.0.4 (dependabot[bot])

## v1.0.4-pre.24 (prerelease)

No significant changes detected since v1.0.4-pre.23.

## v1.0.4-pre.23 (prerelease)

No significant changes detected since v1.0.4-pre.22.

## v1.0.4-pre.22 (prerelease)

Changes since v1.0.4-pre.21:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.0.4-pre.21 (prerelease)

Changes since v1.0.4-pre.20:

- Bump MSTest from 3.7.0 to 3.7.1 (dependabot[bot])

## v1.0.4-pre.20 (prerelease)

No significant changes detected since v1.0.4-pre.19.

## v1.0.4-pre.19 (prerelease)

No significant changes detected since v1.0.4-pre.18.

## v1.0.4-pre.18 (prerelease)

Changes since v1.0.4-pre.17:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4-pre.17 (prerelease)

Changes since v1.0.4-pre.16:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.0.4-pre.16 (prerelease)

No significant changes detected since v1.0.4-pre.15.

## v1.0.4-pre.15 (prerelease)

Changes since v1.0.4-pre.14:

- Review feedback (Damon3000s)
- Review feedback (Damon3000s)
- Review feedback (Damon3000s)
- Delete accidentally added file (Damon3000s)
- Review feedback (Damon3000s)
- Add optional padding to the image (Damon3000s)

## v1.0.4-pre.14 (prerelease)

Changes since v1.0.4-pre.13:

- Delete generate-launcher-icons.bat (matt-edmondson)

## v1.0.4-pre.13 (prerelease)

Changes since v1.0.4-pre.12:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4-pre.12 (prerelease)

Changes since v1.0.4-pre.11:

- Delete icon.png (matt-edmondson)

## v1.0.4-pre.11 (prerelease)

No significant changes detected since v1.0.4-pre.10.

## v1.0.4-pre.10 (prerelease)

Changes since v1.0.4-pre.9:

- Bump the ktsu group with 2 updates (dependabot[bot])

## v1.0.4-pre.9 (prerelease)

Changes since v1.0.4-pre.8:

- Sync scripts\make-version.ps1 (ktsu[bot])
- Sync .mailmap (ktsu[bot])

## v1.0.4-pre.8 (prerelease)

Changes since v1.0.4-pre.7:

- Sync scripts\make-changelog.ps1 (ktsu[bot])

## v1.0.4-pre.7 (prerelease)

Changes since v1.0.4-pre.6:

- Add automation scripts for metadata generation and project management (matt-edmondson)

## v1.0.4-pre.6 (prerelease)

No significant changes detected since v1.0.4-pre.5.

## v1.0.4-pre.5 (prerelease)

Changes since v1.0.4-pre.4:

- Bump coverlet.collector from 6.0.2 to 6.0.3 (dependabot[bot])

## v1.0.4-pre.4 (prerelease)

Changes since v1.0.4-pre.3:

- Bump ktsu.Extensions from 1.2.14 to 1.3.1 in the ktsu group (dependabot[bot])

## v1.0.4-pre.3 (prerelease)

No significant changes detected since v1.0.4-pre.2.

## v1.0.4-pre.2 (prerelease)

Changes since v1.0.4-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4-pre.1 (prerelease)

Changes since v1.0.3-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.3-pre.1 (prerelease)

Changes since v1.0.2-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.2-pre.1 (prerelease)

Changes since v1.0.1-pre.1:

- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.1-pre.1 (prerelease)

Changes since v1.0.0-alpha.12:

- Renamed metadata files (matt-edmondson)

## v1.0.0-alpha.12 (prerelease)

Changes since v1.0.0-alpha.11:

- Bump the ktsu group with 2 updates (dependabot[bot])

## v1.0.0-alpha.11 (prerelease)

Changes since v1.0.0-alpha.10:

- Sync icon.png (ktsu[bot])

## v1.0.0-alpha.10 (prerelease)

Changes since v1.0.0-alpha.9:

- Refactor Arguments class to be sealed and enhance error handling in IconHelper (matt-edmondson)
- Remove global.json, setup.nsi, and azure-pipelines.yml; rename LICENSE to LICENSE.md (matt-edmondson)

## v1.0.0-alpha.9 (prerelease)

Changes since v1.0.0-alpha.8:

- Update VERSION to 1.0.0-alpha.9 (matt-edmondson)

## v1.0.0-alpha.8 (prerelease)

Changes since v1.0.0-alpha.7:

- Update VERSION to 1.0.0-alpha.8 (matt-edmondson)

## v1.0.0-alpha.7 (prerelease)

Changes since v1.0.0-alpha.6:

- Update VERSION to 1.0.0-alpha.7 (matt-edmondson)

## v1.0.0-alpha.6 (prerelease)

Changes since v1.0.0-alpha.5:

- Update VERSION to 1.0.0-alpha.6 (matt-edmondson)

## v1.0.0-alpha.5 (prerelease)

Changes since v1.0.0-alpha.4:

- Update VERSION to 1.0.0-alpha.5 (matt-edmondson)

## v1.0.0-alpha.4 (prerelease)

Changes since v1.0.0-alpha.3:

- Update VERSION to 1.0.0-alpha.4 (matt-edmondson)
- Update ktsu.Extensions package reference to version 1.0.31 (matt-edmondson)

## v1.0.0-alpha.3 (prerelease)

Changes since v1.0.0-alpha.2:

- Update VERSION to 1.0.0-alpha.3 (matt-edmondson)
- Update package references for ktsu.CaseConverter and ktsu.Extensions; add ILCompiler and ILLink.Tasks (matt-edmondson)
- Refactor namespace and package references for consistency; update Azure Pipeline email configuration (matt-edmondson)

## v1.0.0-alpha.2 (prerelease)

- Update VERSION to 1.0.0-alpha.2 (matt-edmondson)
- Initial commit (matt-edmondson)

