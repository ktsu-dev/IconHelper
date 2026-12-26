# ktsu.IconHelper

> A .NET command-line tool that batch-normalizes icon images into flat single-colour coverage masks by recoloring, trimming, squaring, and resizing them into consistent PNGs.

[![License](https://img.shields.io/github/license/ktsu-dev/IconHelper.svg?label=License&logo=nuget)](LICENSE.md)
[![NuGet Version](https://img.shields.io/nuget/v/ktsu.IconHelper.svg?label=NuGet&logo=nuget)](https://www.nuget.org/packages/ktsu.IconHelper/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ktsu.IconHelper.svg?label=Downloads&logo=nuget)](https://www.nuget.org/packages/ktsu.IconHelper/)
[![GitHub commit activity](https://img.shields.io/github/commit-activity/m/ktsu-dev/IconHelper?label=Commits&logo=github)](https://github.com/ktsu-dev/IconHelper/commits/main)
[![GitHub contributors](https://img.shields.io/github/contributors/ktsu-dev/IconHelper?label=Contributors&logo=github)](https://github.com/ktsu-dev/IconHelper/graphs/contributors)
[![GitHub Actions Workflow Status](https://img.shields.io/github/actions/workflow/status/ktsu-dev/IconHelper/dotnet.yml?branch=main&label=Build&logo=github)](https://github.com/ktsu-dev/IconHelper/actions)

## Introduction

`ktsu.IconHelper` is a small console application for preparing icon sets. Icon packs downloaded from
different sources rarely agree on colour, padding, or canvas size, which makes them look inconsistent
when placed side by side in a UI. IconHelper takes a directory of images, converts each one to a
flat coverage mask in a colour of your choosing, trims away the transparent margins, centres the
artwork on a square canvas, and writes out a uniformly sized PNG.

"Coverage mask" is the important part: every pixel of the output carries the same colour, and the
whole shape, anti-aliased edges included, lives in the alpha channel. Nothing in the result is a
darker shade of the tint, so the icons composite cleanly over a background of any colour.

It is built on [ktsu.Imaging](https://github.com/ktsu-dev/ImGuiApp/tree/main/Imaging), a
dependency-free image library, so it runs anywhere .NET does and needs no native image libraries or
platform-specific dependencies.

## Features

- **Batch Processing**: Processes every file at the top level of an input directory in a single run
- **Coverage Output**: Flattens each image to a mask painted in one flat colour, with the shape carried entirely by the alpha channel
- **Automatic Trimming**: Detects the bounding box of the pixels that end up visible and crops to it
- **Square Centring**: Pads the trimmed artwork to a square canvas so icons align consistently
- **Configurable Padding**: Insets the artwork by a fixed number of pixels per side without changing the output dimensions
- **Downscale-Only Resizing**: Shrinks artwork to a maximum size but never upscales, so nothing is blurred
- **Alpha Coverage**: Writes 8-bit RGBA PNGs whose alpha is the source transparency multiplied by the source brightness
- **Resilient**: Reports and skips any file it cannot process, so one bad input never aborts the batch

## Installation

IconHelper is distributed as a .NET tool. Install it globally from NuGet:

```bash
dotnet tool install --global ktsu.IconHelper
```

That puts an `iconhelper` command on your `PATH`. To update or remove it later:

```bash
dotnet tool update --global ktsu.IconHelper
dotnet tool uninstall --global ktsu.IconHelper
```

To pin the tool to a single repository instead of installing it machine-wide, use a local tool
manifest:

```bash
dotnet new tool-manifest
dotnet tool install ktsu.IconHelper
dotnet tool run iconhelper --input ./icons --output ./out
```

The package is framework-dependent and runtime-agnostic, so it needs the **.NET 10** runtime
installed. There is no standalone, self-contained binary.

### Build from source

```bash
git clone https://github.com/ktsu-dev/IconHelper.git
cd IconHelper
dotnet build -c Release
```

### Run directly

```bash
dotnet run --project IconHelper/IconHelper.csproj -- --input ./icons --output ./out
```

## Usage Examples

### Basic Example

Recolour every image in `./icons` to white and write the results to `./out`:

```bash
iconhelper --input ./icons --output ./out
```

### Choosing a Colour

Colours are parsed with [`ktsu.Semantics.Color`](https://github.com/ktsu-dev/Semantics). Hex values in
`#RGB`, `#RRGGBB` and `#RRGGBBAA` form are accepted, with the leading `#` optional, along with a small
set of colour names:

```bash
# Six digit hex
iconhelper -i ./icons -o ./out -c "#FF8800"

# Three digit shorthand, equivalent to #FF8800
iconhelper -i ./icons -o ./out -c "#F80"

# Eight digit hex. The alpha component is accepted but ignored, because the
# alpha channel of the output is the coverage, not the colour's own opacity.
iconhelper -i ./icons -o ./out -c "#FF8800AA"

# Named colour
iconhelper -i ./icons -o ./out -c "orange"
```

The known names are `black`, `white`, `red`, `green`, `blue`, `yellow`, `cyan`, `magenta`, `gray`,
`grey`, `orange` and `purple`, matched case insensitively. Any other colour must be given as hex.
An unrecognised value is rejected by validation with the list of names, rather than being silently
misread. A fully transparent colour, `transparent` or any hex whose alpha is `00`, is rejected too:
its alpha would be ignored and the icon painted opaque in its RGB, black in the case of
`transparent`.

### Setting a Maximum Size

Icons larger than 64x64 are scaled down to fit. Smaller icons are left at their natural size:

```bash
iconhelper -i ./icons -o ./out -s 64
```

### Adding Padding

Inset the artwork by 8 pixels on each side. The output canvas stays the same size, and the artwork
inside it is scaled down to make room:

```bash
iconhelper -i ./icons -o ./out -s 128 -p 8
```

### Full Example

```bash
iconhelper --input ./raw-icons --output ./themed-icons --color "#E0E0E0" --size 96 --padding 6
```

Output while running:

```
Processing ./raw-icons/save.png...
Processing ./raw-icons/open.png...
Processing ./raw-icons/notes.txt...
Failed to process ./raw-icons/notes.txt: InvalidImageDataException: Unrecognised image format...
Done. 2 file(s) written, 1 failed.
```

## How It Works

The whole design follows from one goal: reduce artwork of unknown origin to a single-colour coverage
mask without destroying the anti-aliased edges that make an icon look smooth at small sizes.
A naive approach, thresholding to pure black and white and painting the result, produces jagged
icons. Each stage below exists to avoid that.

### 1. Flatten to a single tonal channel

The image is loaded as RGBA8 and each pixel is reduced to one tonal value by a black-and-white
colour matrix (the one ImageSharp ships as `BlackWhite`, which earlier versions of the tool used):
red, green and blue rows all `1.5`, with a `-1` offset row. In normalized 0 to 1 terms:

```
tone = clamp01(1.5 * (R + G + B) - 1)
```

In bytes that is `1.5 * (R + G + B) - 255`, always a whole or half number, so it is computed exactly
in integers and rounded half up. Every later step works on that one tone.

For a pixel that is already grey with value `v` this reduces to `4.5v - 1`, a steep ramp that clamps
to black at `v <= 2/9` and to white at `v >= 4/9`. The result is deliberately *near* binary rather
than binary: most pixels land on pure black or pure white, and only a narrow band along
anti-aliased edges keeps genuine midtones. **Those midtones are the anti-aliasing**, and preserving
them is the reason for everything that follows.

Alpha passes through untouched.

### 2. Measure the brightest opaque pixel

A first pass records the highest tonal value across pixels whose alpha is not zero.

Transparent pixels are excluded deliberately. Many encoders leave arbitrary values in the RGB of a
transparent pixel, and the colour matrix would turn those into a tone like any other. Including them would skew the maximum
against artwork that is mostly empty canvas, which most icons are.

This has to be a separate pass, because the tint in stage 3 cannot start until the maximum for the
whole image is known.

### 3. Normalize, then merge the brightness into alpha

A second pass normalizes each pixel to full intensity, folds that intensity into the alpha channel,
and paints the colour channels flat:

```
intensity = 255 - (maxValue - tone)       // opaque pixels
intensity = 0                             // transparent pixels
alpha     = sourceAlpha * intensity / 255
channel   = targetChannel                 // every pixel, unmodulated
```

This is what makes the output a coverage mask. Brightness and transparency are two ways of saying
the same thing here, so they are merged into one: a half lit pixel comes out as the target colour at
half alpha rather than as a half dark version of that colour. The colour channels carry no shape
information at all.

The practical difference is what the result composites over. A darkened edge pixel is only correct
against the black it was implicitly matted against; the same pixel expressed as partial coverage is
correct against any background.

The normalization is an **offset rather than a scale**, and that choice matters. Adding
`255 - maxValue` to every pixel raises the brightest opaque pixel to exactly 255 while preserving
the absolute differences between neighbouring tones. Scaling instead would stretch those differences
apart and visibly harden the anti-aliased edge. Artwork whose brightest pixel is already 255, which
is most of it after stage 1, passes through unchanged.

Two details are load bearing:

- **All-black artwork is special-cased.** If every fully opaque pixel flattens to 0, the glyph is a
  solid black silhouette carrying its shape entirely in the alpha channel. Every visible pixel is
  then forced to full intensity, because normalizing would resolve the glyph to intensity 0, which
  collapses the alpha to 0 and the icon would come out fully transparent. Only fully opaque pixels
  decide this, so a grey half-transparent edge left by resizing, or one stray pixel at alpha 1,
  cannot switch it off and leave a hollow ring or a 1x1 icon. An image with no fully opaque pixel
  falls back to `maxValue`.
- **True black is never lifted.** The offset applies to every lit pixel, but a pixel that flattened
  to pure black keeps intensity 0. Otherwise dim artwork on an opaque black background, such as any
  JPEG, would raise the whole background to `255 - maxValue` and come out as a translucent square
  that is never cropped.
- **The colour is painted flat everywhere, transparent pixels included.** Whatever RGB the decoder
  left behind, and equally a zeroed one, gives the resize in stage 5 a different colour to blend
  inward at the edges, which is what produces a dark or off-colour halo. A uniform colour field
  cannot: every weighted average of a single colour is that colour. The field is kept in the saved
  PNG too, so a consumer that samples the icon in straight alpha, as ImGui and many game engines do,
  sees no dark fringe either.

### 4. Trim and square

The same pass accumulates the bounding box of the pixels that ended up with non-zero coverage, since
it is already visiting every pixel. The image is cropped to that box, which discards whatever empty
margin the source had. It is squared off in stage 5, after it has been scaled down, by padding with
transparency on the shorter axis. Padding rather than stretching keeps the artwork's aspect ratio
intact and centres it.

The bounds are measured against the merged alpha rather than the source alpha. An opaque but unlit
region contributes nothing visible once brightness has become coverage, so including it would pad
the canvas out around artwork that is no longer there.

The bounds are inclusive indices, so the width is `right - left + 1`. Dropping that `+ 1` costs the
rightmost column and bottom row of every icon.

### 5. Resize, pad, and save

The final side is `min(squareSize, --size)`. The minimum is what makes this **downscale only**:
enlarging a small icon would just interpolate detail that was never there, so a `--size` larger than
the artwork leaves it alone.

`--padding` insets the content without changing the canvas. The artwork is resized so that its
longest side is `finalSize - padding * 2`, keeping its aspect ratio (the shorter side never drops
below one pixel), and then padded back out to a `finalSize` square, so the output is always
`finalSize` square whatever the padding.

The artwork is scaled before it is squared, never the other way round. Squaring at source
resolution allocated a canvas the size of the artwork's longest side squared, so a 3 KB 20000×40
banner needed 1.6 GB and a 60000×1 divider failed outright. Memory now follows the input and the
output, not the square of the longest side.

Resizing is Lanczos-3 on premultiplied alpha, so shrinking averages every source pixel rather than
point-sampling a few. Unpremultiplying a faint edge pixel can round its colour a step away from the
target, so the colour channels are painted flat once more after the resize.

That holds only while the padding is positive, so a negative `--padding` is rejected rather than
clamped: it would resize the content *larger* than the canvas, and padding back out never shrinks
an image. `--size` must likewise be greater than zero.

Because the canvas is `min(squareSize, --size)` rather than `--size`, the padding is measured against
that effective canvas and **clamped to `(finalSize - 1) / 2`** so at least one pixel of content
survives. This only engages on artwork that trims smaller than `--size`: `--size 100 --padding 45`
passes validation, but artwork trimming to 80 square would otherwise ask for 90 pixels of padding on
an 80 pixel canvas. Padding that already fits the effective canvas is applied exactly as requested.

The result is written as an 8-bit RGBA PNG, with the encoder set to clear the colour channels of
fully transparent pixels so no invisible colour data is carried into the file.

### Edge cases

An image with no visible pixels has no bounding box to measure, so stages 4 and 5 are skipped and a
fully transparent square is written instead, sized by the same downscale-only rule applied to the
source canvas.

## Command-Line Reference

| Short | Long | Required | Default | Description |
|-------|------|----------|---------|-------------|
| `-i` | `--input` | Yes | n/a | Path to the directory containing the input files |
| `-o` | `--output` | Yes | n/a | Path to the directory where modified files are written |
| `-c` | `--color` | No | `#FFFFFF` | The colour to tint the icon with, as hex or a known name |
| `-s` | `--size` | No | `128` | The maximum size, in pixels, of the output icon |
| `-p` | `--padding` | No | `0` | Pixels of padding per side. Must be less than half of `size` (`padding * 2 < size`), and is clamped further on artwork that downscales to less than `size`. Does not change the output dimensions |

## Exit Codes

| Code | Meaning |
|------|---------|
| `0` | Every file was processed successfully. Also returned for `--help` and `--version` |
| `1` | The arguments were unusable, for example an `--input` directory that does not exist, an `--output` directory that cannot be created or written to, an unrecognised `--color`, or `padding * 2 >= size`. Also returned when `--input` holds nothing to process |
| `2` | The batch ran to completion but at least one file could not be processed |

Code `2` means the run finished and the remaining icons were still written. Check the summary line
for how many succeeded.

Diagnostics, meaning the reason for a code `1` and each file that failed under a code `2`, are written to
stderr. The `Processing …` progress lines and the closing `Done.` summary are written to stdout, so
discarding stdout silences the progress without hiding why a run failed.

The text `--help` and `--version` print is written to stdout, so `$(iconhelper --version)` captures the
version. When the arguments fail to parse, the errors and the help that follows them go to stderr.

## Notes and Limitations

- Output is always PNG, and the extension is rewritten to match, so `logo.jpg` becomes `logo.png`. If
  the input directory holds two files with the same base name but different extensions, the one whose
  file name sorts first by ordinal comparison is written and the other is reported as failed, so the run
  exits `2`. `save.bmp` wins over `save.png` on every platform. Rename
  one of them.
- Only the top level of `--input` is read, and subfolders are not searched. If that finds nothing
  to process, the run prints a warning that names the subfolders it skipped and exits `1`, so an
  `--input` pointed one level too high (`icons/` above `icons/ui/*.png`) is not mistaken for success.
- `--output` must not be the `--input` directory, because the outputs would replace the `.png`
  sources. That is rejected with exit code `1`.
- Input formats are PNG, JPEG (baseline and progressive), BMP and TGA, which is what ktsu.Imaging
  decodes. GIF, TIFF, WebP, PBM, QOI and vector formats such as SVG are not supported, and fail as
  an unrecognised format. Only the first frame of an animated PNG is used.
- Colour management is not applied: a PNG's `gAMA` or `iCCP` chunk and a JPEG's EXIF orientation are
  ignored, and the output carries no colour profile or metadata.
- The tool only ever shrinks artwork. Passing a `--size` larger than the source icon leaves it at its
  original size.
- Colour information in the source is discarded, so every icon becomes a single flat colour.
- Source brightness becomes transparency rather than a darker colour. A region that flattens to
  black is fully transparent in the output and falls outside the crop, instead of appearing as an
  opaque black patch. That holds whatever the brightness of the artwork: dim artwork is lifted to
  full coverage, and the black around it stays transparent.
- Every failure is reported and skipped, so the run always continues to the end and exits with
  code `2` if anything failed.

## Contributing

Contributions are welcome! Feel free to open issues or submit pull requests.

## License

This project is licensed under the MIT License. See the [LICENSE.md](LICENSE.md) file for details.
