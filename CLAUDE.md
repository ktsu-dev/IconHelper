# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build Commands

```bash
# Restore, build and test
dotnet restore
dotnet build
dotnet test

# Build release
dotnet build -c Release

# Run a single test
dotnet test --filter "FullyQualifiedName~OutputMatchesTheGoldMaster"

# Run the tool against a directory of icons
dotnet run --project IconHelper/IconHelper.csproj -- --input ./icons --output ./out

# Pack the tool package the way CI does: --no-build, solution context reconstructed by hand
dotnet pack IconHelper/IconHelper.csproj -c Release --no-build --output ./pkg -p:SolutionDir="$PWD/" -p:SolutionName=IconHelper

# Install the packed tool locally and run it. If the machine has NuGet package source mapping
# configured, --add-source is rejected; point --configfile at a throwaway nuget.config instead.
dotnet tool install ktsu.IconHelper --add-source ./pkg --tool-path ./toolpath
./toolpath/iconhelper --input ./icons --output ./out
```

## Project Structure

This is a .NET **console application** (`IconHelper`), not a library. It batch-processes icon
images: reducing them to a single-colour coverage mask, trimming transparent margins, squaring the
canvas, and resizing to a maximum dimension.

It is distributed as a **dotnet tool**: package `ktsu.IconHelper`, command `iconhelper`. See
[Distribution](#distribution) for what that constrains.

The solution uses:

- **ktsu.Sdk** + **ktsu.Sdk.Tool** - Custom SDKs providing shared build configuration. The Tool SDK
  is what makes this a dotnet tool rather than a plain executable
- Single target framework: `net10.0`, set by `ktsu.Sdk.Tool`. Do not add a `TargetFramework` or
  `TargetFrameworks` override to the csproj; the SDK already pins one and blanks the other
- Central package management via `Directory.Packages.props`

### Key Files

- `IconHelper/IconHelper.cs` - `Main`, `Run` (CLI wiring), `ProcessDirectory` (file I/O loop) and
  `ProcessImage` (the pixel pipeline). The latter two are `internal` specifically so the tests can
  drive them.
- `IconHelper/Arguments.cs` - CommandLineParser options class and its `Validate` method
- `IconHelper/BatchResult.cs` - the written and failed counts returned by `ProcessDirectory`
- `IconHelper/AssemblyInfo.cs` - `InternalsVisibleTo("ktsu.IconHelper.Test")`
- `IconHelper.Test/` - MSTest suite, including the gold master fixtures
- `Directory.Packages.props` - Central package versions
- `global.json` - Pins the .NET SDK, ktsu SDK versions, and the test runner

### Dependencies

- **ktsu.Imaging** - All image decoding (PNG, JPEG, BMP, TGA), cropping, padding, Lanczos-3
  resizing and PNG encoding. It is the org's shared replacement for SixLabors.ImageSharp, published
  from ktsu-dev/ImGuiApp. Never add ImageSharp back: 3.1.x fails restore on NU1903 and 3.2.0 needs a
  licence key in Release builds (#155)
- **CommandLineParser** - Attribute-driven CLI argument parsing
- **ktsu.Extensions** - Used for `ToCollection()` on the file enumeration
- **ktsu.Semantics.Paths** - `AbsoluteDirectoryPath`, `AbsoluteFilePath` and `FileName` for the input
  and output directories, replacing raw strings and `Path.Join`
- **ktsu.Semantics.Color** - colour parsing, replacing `System.Drawing.ColorTranslator`
- **ktsu.Semantics.Strings** - referenced directly only because `SemanticString.Create`, which the
  path types inherit, lives there and the ktsu analyzer requires direct references
- **Polyfill** - Backfills newer BCL APIs. Pinned centrally at 11.0.1, which is the floor
  ktsu.Semantics.Strings requires

## Architecture

The program is a single-pass batch processor with no abstraction layers, which is appropriate for its size.
`Run` hands parsing to `CommandLineParser`, and `Execute` does the work:

```
Parse args → Validate → enumerate input dir → per file:
  ImageDecoder.Load → find max opaque tone → fold tone into alpha and
  paint the colour flat → crop to coverage bounding box → resize, longest side to the content size
  → repaint the colour flat → pad to final size → PngEncoder.Save
```

The coverage algorithm is documented step-by-step in inline comments in `IconHelper.cs`. Read
those before changing the pixel maths. Four details in particular:

- **The output is a coverage mask, not a tinted silhouette.** Every pixel's RGB is the target colour
  flat, transparent pixels included, and the normalized brightness is multiplied into the alpha
  instead (`alpha = sourceAlpha * intensity / 255`). Source brightness therefore becomes
  transparency, not a darker colour. A region that flattens to black comes out fully transparent and
  is excluded from the bounding box rather than cropped around. Painting the colour into transparent
  pixels too is deliberate: a uniform colour field gives `Resize` nothing to blend inward at the
  edges, which is what used to produce the halo that zeroing them was guarding against.
- **The tone is computed exactly.** `Tone` is the black-and-white colour matrix the tool always
  used (ImageSharp's `BlackWhite`), in integers with half-up rounding. Outputs that need no resize
  are pixel-identical to the ImageSharp-era gold masters; keep it that way.
- **Two pixel passes.** The first finds the brightest opaque pixel (`maxValue`). The
  second applies the coverage *and* accumulates the bounding box. They cannot be merged, because the
  normalization depends on `maxValue` being known up front.
- **The all-black special case.** If every fully opaque (alpha 255) pixel has tone 0, every visible
  pixel is treated as full intensity. Without this, solid black glyphs would resolve to zero
  coverage and come out fully transparent. Translucent pixels don't decide it, because a grey
  resize edge or a stray alpha-1 pixel would switch it off (#132); with no fully opaque pixel the
  test falls back to `maxValue == 0`. `maxValue` itself still covers every non-transparent pixel,
  which the `midtone-grey-shape` gold master depends on.

Sizing is deliberately downscale-only: `finalSize = Math.Min(trimmedSquareSize, args.Size)`. Padding
is applied by shrinking the *content* (`finalSize - padding * 2`) and padding back out, so the output
canvas is always `finalSize` square regardless of padding. The padding is first clamped against
`finalSize` by `EffectivePadding`, because `Validate` can only check it against `args.Size` and the
two differ whenever the artwork downscales. See the fixed bugs below.

An image with no opaque pixels has no bounding box to measure, so `ProcessImage` short-circuits and
emits a fully transparent square sized by the downscale-only rule against the source canvas.

`ProcessDirectory` catches **all** exceptions per file, reports them with the exception type name and
carries on, returning a `BatchResult` of written and failed counts. The broad catch is deliberate and
carries a targeted `SuppressMessage` for CA1031 explaining why. Do not narrow it back to specific
exception types, that is exactly what used to let a locked or malformed file kill an entire run.

### Semantic types

Paths and colours are semantic types rather than strings.

- `Arguments.TryResolveInput` and `TryResolveOutput` turn the raw option strings into
  `AbsoluteDirectoryPath`, resolving relative values against the working directory first because the
  semantic type only accepts absolute paths. `Validate` calls both, so a missing input directory is a
  clean exit 1 instead of the unhandled `DirectoryNotFoundException` it used to be.
- Output file paths are composed with the `/` operator, `outputDirectory / FileName.Create(...)`,
  which also rejects a file name carrying a directory separator.
- Semantic strings define an implicit conversion to `string`, so pass them straight to BCL APIs
  rather than calling `ToString()`.
- `ColorParser.TryParse` accepts a `NamedColors` name or a hex value. `Color` stores **linear**
  channels as doubles, so `ProcessImage` calls `ToBytes()` once up front rather than per pixel. The
  alpha component of an `#RRGGBBAA` colour is discarded, since alpha is what carries the coverage.
  `FromHex(...).ToBytes()` round-trips byte for byte, which is why swapping the parser left every
  gold master unchanged.

The named colour set is 13 entries, where `System.Drawing.ColorTranslator` understood roughly 140 CSS
names. That narrowing is deliberate and pinned by `ColorParserTests.RejectsCssNamesOutsideTheKnownSet`.

Every name keeps the colour `ColorTranslator` gave it, pinned per name by
`ColorParserTests.EachKnownNameKeepsTheColourItPaintedBeforeTheNamedColorsSwitch`. `green` is the one
exception in `ktsu.Semantics.Color` 5.x, whose `NamedColors.Green` is `#00FF00` (CSS `lime`), so
`ColorParser` maps it to `#008000` itself. Drop that special case once Semantics 6, which fixes the
table upstream, is on NuGet.

### Exit codes

`ExitSuccess` (0), `ExitInvalidArguments` (1) and `ExitSomeFilesFailed` (2) are constants on
`IconHelper`. Two pure helpers decide them so the logic is testable without spawning a process:

- `ExitCodeFor(BatchResult)` maps a finished batch, non-zero `Failed` gives 2

`Execute` checks one case before `ExitCodeFor`. A batch that wrote nothing and failed nothing found
nothing to process, because only the top level of the input folder is read. It prints
`DescribeEmptyInput`'s warning to stderr, like every other reason for a 1, naming the skipped
subfolders, and returns 1. Before this, an `--input` one level too high printed "Done. 0 file(s)
written." and exited 0. Pinned by
`ProcessDirectoryTests.AnInputWhoseImagesAllSitInSubfoldersExitsNonZeroAndNamesThem`, and the stream
by `ConsoleStreamTests.AnInputWithNothingToProcessIsReportedOnStandardError` (#190).

- `ExitCodeForParseErrors(IEnumerable<ErrorType>)` maps CommandLineParser failures. `--help` and
  `--version` arrive here as errors but must still exit 0, which is the case that helper exists for

`Run(string[])` uses the second one for parse failures. Without it a missing required option printed the
help text and exited 0. `Run` builds its own parser with `HelpWriter = null` rather than using
`Parser.Default`, whose writer is stderr, and writes the help or version text itself: to stdout when
every error is `HelpRequestedError` or `VersionRequestedError`, otherwise to stderr (#191). Pinned by
`ConsoleStreamTests.HelpIsWrittenToStandardOutput`, `VersionIsWrittenToStandardOutput` and
`AParseErrorAndItsHelpAreWrittenToStandardError`.

`Main` is a one-line `Environment.Exit` wrapper around `Run(string[])`, which parses and then calls
`Execute(Arguments)`. Both return the exit code so a whole run is testable. `Execute` also turns an `IOException` or `UnauthorizedAccessException` from
`ProcessDirectory` into exit 1. Only the up-front `Directory.CreateDirectory`, the `PrepareOutputDirectory` probe
and `Directory.GetFiles` can raise one, since each file's own failures are caught inside the batch, and
a folder that cannot be created or listed used to end the run with a stack trace and exit 134. The probe
writes and deletes a dot-named temp file, because `CreateDirectory` is a no-op on an existing folder:
without it a read-only output folder failed every icon one by one and exited 2.

### Known Rough Edges

Do not "fix" these silently, they are documented in the README as limitations:

- A run that fails every single file still exits `2`, the same as a run that failed one file. The
  exit status says "something failed", the summary line says how much.

### Fixed Bugs Worth Knowing About

Each is covered by regression tests. Do not reintroduce them.

- **Bounding-box off-by-one.** The crop used `right - left`, but `right` and `bottom` are *inclusive*
  indices of the last opaque pixel, so the span needs `+ 1`. Every icon used to lose its rightmost
  column and bottom row. Pinned by `ProcessImageTests.CropsExactlyTheArtworkBoundingBox` and
  `KeepsTheOutermostColumnAndRowOfTheArtwork`.
- **Fully transparent input crashed the batch.** With nothing opaque to measure, the bounds stay
  inverted and the computed crop width went negative, throwing `ArgumentOutOfRangeException`. That is
  not one of the three caught types, so one blank file aborted the whole run. `ProcessImage` now
  detects the inverted bounds and emits an empty square instead. Pinned by
  `ProcessImageTests.ProducesATransparentSquareWhenTheArtworkHasNoOpaquePixels` and
  `ProcessDirectoryTests.AFullyTransparentFileDoesNotStopTheBatch`.
- **Padding validated against the wrong size.** `Validate` checks `padding < size / 2`, but the
  canvas is `min(trimmedSquareSize, size)`. Artwork trimming smaller than `--size` therefore got a
  canvas the validated padding did not fit on, driving the content size to zero or negative, and
  `Resize` threw. The broad per-file catch turned that into a silently failed file and exit code 2
  on a batch the user had configured exactly as documented. `EffectivePadding` now clamps to
  `(finalSize - 1) / 2`. Pinned by
  `ProcessImageTests.PaddingValidAgainstTheRequestedSizeStillWorksOnSmallerArtwork`,
  `PaddingTooLargeForTheCanvasStillLeavesVisibleContent`,
  `PaddingThatFitsIsAppliedExactlyAndNotClamped` and
  `ProcessDirectoryTests.SmallArtworkWithValidatedPaddingDoesNotFailTheBatch`.

- **Inputs overwrote each other, and the output could overwrite the input.** Every output is
  `<base name>.png`, so `save.png` and `save.bmp` wrote the same file: the later one won while the
  summary counted both, and `--output` equal to `--input` replaced the source icons with their masks
  and exited 0. `ProcessDirectory` now remembers the names it has written in a run and counts a
  collision as a failed file, and `Validate` rejects an output directory that is the input directory.
  Pinned by `ProcessDirectoryTests.InputsSharingABaseNameDoNotOverwriteEachOther` and
  `ArgumentsTests.ValidateRejectsAnOutputThatIsTheInputDirectory`.

- **Both checks guessed case sensitivity from the OS (#166).** Case sensitivity belongs to the file
  system: WSL's `/mnt/c` and an exFAT USB drive are case insensitive under Linux, and APFS can be case
  sensitive. On such a volume `-o icons` over `-i Icons` replaced the sources, and `Save.png` and
  `save.PNG` overwrote each other while both counted as written. Both now ask the file system.
  `Arguments.SharesFilesWith` creates a dot-named file in `--output` and looks for it in `--input`,
  which also sees through symlinks and bind mounts; the text and link comparison under
  `Arguments.PathComparison` is only the fallback for an output folder that does not exist yet or is
  read-only. `PrepareOutputDirectory`'s write probe also reports whether the output folder finds the
  probe under its upper-case name, and that picks the collision comparer. Tests stand in for a
  case-insensitive volume through the `ProcessDirectory` overload that takes the probe. Pinned by
  `ProcessDirectoryTests.InputsDifferingOnlyInCaseCollideOnACaseInsensitiveOutput` and
  `ArgumentsTests.SharesFilesWith*`.

- **Which colliding input was kept depended on the file system.** "First" meant `Directory.GetFiles`
  order, which is hash order on ext4 and alphabetical on NTFS, so one folder gave different icons on
  Linux and Windows and the winning extension changed from one base name to the next.
  `ProcessDirectory` now sorts the inputs with `StringComparer.Ordinal` before the loop, so the input
  whose name sorts first wins (`save.bmp` over `save.png`) and the `Processing …` lines come out in the
  same order everywhere. Pinned by `ProcessDirectoryTests.InputsSharingABaseNameKeepTheOrdinallyFirstInput`.

- **Wide or tall artwork was squared at source resolution.** `CropSquareAndResize` padded the crop to
  a `max(width, height)` square before resizing, so memory grew with the square of the longest side:
  a 20000×40 PNG peaked at 1.6 GB and a 60000×1 PNG threw `InvalidMemoryOperationException` (#133).
  The crop is now resized first, by `ScaledContentSize`, and padded to the square only at its final
  size. Pinned by `ProcessImageTests.ProcessesAVeryLongThinImageWithoutSquaringItAtSourceResolution`
  and `ScalesTheArtworkByItsLongestSideBeforeSquaringIt`.

- **A failed save destroyed the earlier output.** `SaveAsPng(path)` truncates the destination before
  encoding, so a save that failed part-way (a full disk, say) left a truncated or 0-byte PNG under
  the output name, replacing the good icon from an earlier run. `WriteReplacing` now encodes to a
  `<name>.png.<random>.tmp` file beside the output and moves it into place, and deletes it on
  failure. Pinned by `ProcessDirectoryTests.ASaveThatFailsPartWayLeavesTheEarlierOutputUntouched`.

## Testing

`IconHelper.Test` is an MSTest project (`MSTest.Sdk`, Microsoft Testing Platform). Both it and the
app target `net10.0`. It reaches the app's `internal` members via `InternalsVisibleTo`.

The gold master fixtures are stored in Git LFS (`.gitattributes` maps `*.png`). In a working copy
where LFS objects have not been fetched they are pointer text, and every gold master test fails with
`InvalidImageDataException`. That is a missing `git lfs pull`, not a pipeline
regression.

- `ArgumentsTests` - option defaults and the padding-versus-size validation rule
- `ProcessImageTests` - the pixel pipeline in isolation: squaring, downscale-only clamping, trimming,
  colouring, the all-black branch, midtone normalization, the brightness-into-alpha merge, source
  alpha multiplying through, unlit regions dropping out of the crop, colour flattening, padding and
  the blank image case
- `ProcessDirectoryTests` - the I/O layer: output directory creation, `.png` extension rewriting,
  per-file error recovery for both decode failures and locked files, the written and failed counts,
  and the PNG encoder settings
- `GoldMasterTests` - characterization tests

### Gold master

`IconHelper.Test/GoldMaster/` holds committed input fixtures and the expected output for a matrix of
`(input, colour, size, padding)` cases. Each case runs the real `ProcessDirectory` path and compares
the result pixel-for-pixel against the committed expectation.

These lock in *current* behaviour. Any deliberate change to the pipeline is expected to break them.
To update:

```powershell
./IconHelper.Test/GoldMaster/regenerate.ps1
```

Then **review the image diff before committing**. Regenerating without looking defeats the purpose.
Keep the case list in `regenerate.ps1` in sync with `GoldMasterTests.Cases`. Two guard tests fail if
a fixture or expectation is left unreferenced by either side.

## Distribution

The app ships as a dotnet tool and nothing else. `ktsu.Sdk.Tool` supplies the whole configuration,
so the csproj stays declarative:

| Value | Resolves to | Source |
| --- | --- | --- |
| `PackageId` | `ktsu.IconHelper` | `AssemblyName`, which the core SDK forces to `RootNamespace` |
| `ToolCommandName` | `iconhelper` | lowercased `$(SolutionName)` |
| `TargetFramework` | `net10.0` | `ktsu.Sdk.Tool`, single-target by necessity |
| `PackAsTool` / `IsPackable` / `IsPublishable` | `true` | `ktsu.Sdk.Tool` |
| `RuntimeIdentifiers` | empty | cleared by `ktsu.Sdk.Tool` |

Three of those have sharp edges worth knowing before you touch the csproj:

- **`RuntimeIdentifiers` must stay empty.** Under `PackAsTool` the .NET 10 SDK turns every entry in
  that list into its own RID-specific tool package, so restoring the core SDK's seven-entry list
  emits seven packages that race each other over one intermediate directory.
- **`IsPublishable` must stay `true`.** `PackAsTool` builds the `tools/` payload from a publish.
  With it false the package still contains a valid `DotnetToolSettings.xml` and none of the
  assemblies it points at, so it installs cleanly and then fails at run time. Asserting the manifest
  exists does not catch this; installing the tool and running it does.
- **Never re-declare `TargetFrameworks`.** The csproj's own `PropertyGroup` is evaluated after the
  SDK imports, so an override wins. `ktsu.Sdk.Tool` fails the build with `KTSU1001` if it is set.

Packing requires `LICENSE.md`, `README.md` and `icon.png` in the solution directory, or pack fails
NU5030/NU5039/NU5046. `icon.png` is the shared ktsu logo, identical across every ktsu repo, and it
only exists here because the project packs. Do not delete it.

There is deliberately no standalone, self-contained binary. The tool is framework-dependent and
needs the .NET 10 runtime on the user's machine. Adding one back means a second
`ktsu.Sdk.ConsoleApp` project alongside this one, not properties bolted onto this project.

### How KtsuBuild treats this project

KtsuBuild classifies projects by pattern-matching the **csproj text**, which is worth knowing
because the results are counterintuitive:

- `PackAsync` packs every non-test project with `--no-build`, reconstructing `SolutionDir` and
  `SolutionName` on the command line because ktsu.Sdk derives package metadata from them. Packing a
  previously built tool project with `--no-build` produces a complete payload.
- `IsExecutableProject` matches `<OutputType>Exe|WinExe</OutputType>`, `Sdk="….App"` or `Sdk="….Ios"`
  as literal text. This project uses the `<Sdk Name="…" />` element form and lets the SDK set
  `OutputType`, so it matches none of them and is correctly skipped for RID zip publishing. That
  exclusion is by project *selection*, not by any property on this project.
- Packages go to GitHub Packages whenever a GitHub token is present, and additionally to nuget.org
  when `NUGET_API_KEY` is set, which the workflow feeds from the `NUGET_KEY` repository secret. That
  secret must exist or the package is published to GitHub Packages only.

## CI/CD

GitHub Actions via `.github/workflows/dotnet.yml`. The pipeline installs
[KtsuBuild](https://github.com/ktsu-dev/KtsuBuild) as a dotnet tool
(`dotnet tool install ktsu.KtsuBuild.Tool`) and drives the build with `ktsubuild test all`,
`ktsubuild ci` and `ktsubuild release`. This repo does **not** contain a local `scripts/PSBuild.psm1`.
The workflow also runs SonarQube Cloud analysis (when `SONAR_TOKEN` is set) and submits a dependency
graph for security scanning.

Version increments are controlled by commit message tags: `[major]`, `[minor]`, `[patch]`, `[pre]`.

Do not manually edit the auto-generated files: `VERSION.md`, `CHANGELOG.md`, `LATEST_CHANGELOG.md`,
`LICENSE.md`, `AUTHORS.md`.

## Code Quality

Do not add global suppressions for warnings. Use explicit suppression attributes with justifications
when needed, with preprocessor defines only as fallback. Make the smallest, most targeted
suppressions possible.

The existing suppression in `Arguments.cs` is the pattern to follow, a narrowly scoped
`#pragma warning disable CA1812` with an inline comment explaining that CommandLineParser
instantiates the class reflectively.
