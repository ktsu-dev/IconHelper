// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

using CommandLine;
using CommandLine.Text;

using ktsu.Extensions;
using ktsu.Imaging;
using ktsu.Semantics.Paths;

using Color = ktsu.Semantics.Color.Color;

internal static class IconHelper
{
	/// <summary>
	/// The encoder settings every output file is written with. Shared so that the gold master
	/// tests assert against the same settings the tool actually ships.
	/// </summary>
	/// <remarks>
	/// <see cref="PngEncoder"/> always writes eight-bit RGBA, so the only choice left is what happens
	/// to the colour of fully transparent pixels. It is kept: the pipeline paints them the target
	/// colour on purpose, so that straight-alpha bilinear sampling never blends a dark fringe into the
	/// edges. Clearing them to black on save undid that in the file (#161).
	/// </remarks>
	internal static PngEncoderOptions EncoderOptions { get; } = new()
	{
		ClearTransparentPixels = false,
	};

	private static void Main(string[] args) => Environment.Exit(Run(args));

	/// <summary>
	/// Parses the command line and runs it, returning the exit code. Help and version text that was
	/// asked for goes to stdout, so <c>$(iconhelper --version)</c> and <c>iconhelper --help | less</c>
	/// work. Help printed because the arguments did not parse is a diagnostic and goes to stderr.
	/// </summary>
	internal static int Run(string[] args)
	{
		// Parser.Default writes every help and version text to Console.Error, so the parser here
		// writes nothing and WriteParseErrorText picks the stream.
		using Parser parser = new(settings => settings.HelpWriter = null);
		ParserResult<Arguments> result = parser.ParseArguments<Arguments>(args);
		return result.MapResult(Execute, errors => WriteParseErrorText(result, errors));
	}

	private static int WriteParseErrorText(ParserResult<Arguments> result, IEnumerable<Error> errors)
	{
		ErrorType[] errorTypes = [.. errors.Select(e => e.Tag)];
		int exitCode = ExitCodeForParseErrors(errorTypes);

		string text = errorTypes.Contains(ErrorType.VersionRequestedError)
			? HeadingInfo.Default
			: HelpText.AutoBuild(result);

		(exitCode == ExitSuccess ? Console.Out : Console.Error).WriteLine(text);
		return exitCode;
	}

	/// <summary>Every file was processed successfully.</summary>
	internal const int ExitSuccess = 0;

	/// <summary>The supplied arguments did not validate.</summary>
	internal const int ExitInvalidArguments = 1;

	/// <summary>The batch ran to completion but at least one file could not be processed.</summary>
	internal const int ExitSomeFilesFailed = 2;

	/// <summary>
	/// Maps the outcome of a batch to a process exit code. A partial run is distinguished from bad
	/// arguments so a caller can tell "you asked for something impossible" from "some icons failed".
	/// </summary>
	internal static int ExitCodeFor(BatchResult result)
		=> result.Failed > 0 ? ExitSomeFilesFailed : ExitSuccess;

	/// <summary>
	/// Maps command line parse failures to an exit code. Asking for help or the version is a
	/// successful outcome, anything else means the arguments were unusable.
	/// </summary>
	internal static int ExitCodeForParseErrors(IEnumerable<ErrorType> errorTypes)
		=> errorTypes.All(t => t is ErrorType.HelpRequestedError or ErrorType.VersionRequestedError)
			? ExitSuccess
			: ExitInvalidArguments;

	/// <summary>
	/// Validates the arguments, runs the batch and reports it, returning the exit code rather than
	/// exiting so the outcome is testable without spawning a process.
	/// </summary>
	internal static int Execute(Arguments args)
	{
		Ensure.NotNull(args);

		if (!args.Validate(out System.Collections.ObjectModel.Collection<string>? errors))
		{
			Console.Error.WriteLine($"Argument validation failed:\n\t{string.Join("\n\t", errors)}");
			return ExitInvalidArguments;
		}

		// Validate already proved this parses, so the result is not worth re-checking.
		_ = ColorParser.TryParse(args.Color, out Color color);

		BatchResult result;
		try
		{
			result = ProcessDirectory(args, color);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Validate can only check that the paths are well formed. Whether the output folder can be
			// created and written to, or the input folder listed, is known only on trying, and both happen before the
			// per-file catch, so without this an unusable folder ended the run with a stack trace and
			// exit 134. Each file's own failures never reach here: ProcessDirectory catches those.
			Console.Error.WriteLine($"Argument validation failed:\n\t{exception.Message}");
			return ExitInvalidArguments;
		}

		if (result.Written == 0 && result.Failed == 0)
		{
			// Only the top level of the input folder is read. An --input one level too high, such as
			// icons/ above icons/ui/*.png, used to print "Done. 0 file(s) written." and exit 0, which
			// a build script reads as success.
			_ = args.TryResolveInput(out AbsoluteDirectoryPath? inputDirectory, out _);
			Console.Error.WriteLine(DescribeEmptyInput(inputDirectory!));
			return ExitInvalidArguments;
		}

		Console.WriteLine(result.Failed == 0
			? $"Done. {result.Written} file(s) written."
			: $"Done. {result.Written} file(s) written, {result.Failed} failed.");

		return ExitCodeFor(result);
	}

	/// <summary>
	/// Explains a run that found nothing to process, naming the subfolders it did not look in, since
	/// only the top level of the input folder is read.
	/// </summary>
	internal static string DescribeEmptyInput(string inputDirectory)
	{
		string[] subfolders = [.. Directory.GetDirectories(inputDirectory)
			.Select(Path.GetFileName)
			.OfType<string>()
			.Where(name => !name.StartsWith('.'))
			.Order(StringComparer.Ordinal)];

		string message = $"Warning: no files to process in {inputDirectory}. Only the top level of the input folder is read.";
		return subfolders.Length == 0
			? message
			: $"{message} Skipped subfolders: {string.Join(", ", subfolders)}.";
	}

	/// <summary>
	/// Processes every file in the input directory, writing recoloured PNGs to the output directory.
	/// A failure on one file is reported and skipped so that a single bad input cannot abort the
	/// batch, so callers should check <see cref="BatchResult.Failed"/> rather than assuming success.
	/// </summary>
	internal static BatchResult ProcessDirectory(Arguments args, Color color) =>
		ProcessDirectory(args, color, PrepareOutputDirectory);

	/// <inheritdoc cref="ProcessDirectory(Arguments, Color)"/>
	/// <param name="args">The validated command line arguments.</param>
	/// <param name="color">The colour every icon is painted.</param>
	/// <param name="prepareOutput">
	/// Makes sure the output folder can take new files, and reports whether it treats names that
	/// differ only in case as one file. Tests substitute it to stand in for a case-insensitive volume.
	/// </param>
	[SuppressMessage(
		"Design",
		"CA1031:Do not catch general exception types",
		Justification = "This is a batch tool. Any failure on one file must be reported and skipped rather than abandoning the remaining files, and the failure is surfaced to the console and in the returned BatchResult.")]
	internal static BatchResult ProcessDirectory(Arguments args, Color color, Func<AbsoluteDirectoryPath, bool> prepareOutput)
	{
		Ensure.NotNull(args);
		Ensure.NotNull(prepareOutput);

		// Validate resolves these too, so a failure here means the caller skipped validation.
		if (!args.TryResolveInput(out AbsoluteDirectoryPath? inputDirectory, out string? inputError))
		{
			throw new ArgumentException(inputError, nameof(args));
		}

		if (!args.TryResolveOutput(out AbsoluteDirectoryPath? outputDirectory, out string? outputError))
		{
			throw new ArgumentException(outputError, nameof(args));
		}

		Directory.CreateDirectory(outputDirectory);
		bool outputIgnoresCase = prepareOutput(outputDirectory);

		int processed = 0;
		int failed = 0;

		// Output name to the input that produced it. Every output is <base name>.png, so inputs that
		// share a base name (save.png, save.bmp) map to one file, and writing both would leave only
		// the last while counting two. On a case-insensitive output folder Save.png and save.PNG are
		// one file too. That is the folder's behaviour, not the OS's, so it is probed rather than
		// assumed: WSL's /mnt/c is case insensitive under Linux, and APFS can be case sensitive.
		Dictionary<string, string> written = new(outputIgnoresCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

		// Directory.GetFiles returns whatever order the file system keeps: alphabetical on NTFS, hash
		// order on ext4. "First" decides which of two colliding inputs is kept, so sort by ordinal
		// name to make the same folder produce the same icons on every machine.
		System.Collections.ObjectModel.Collection<string> files = Directory.GetFiles(inputDirectory, "*")
			.Order(StringComparer.Ordinal)
			.ToCollection();
		foreach (string? file in files)
		{
			// The name, not the path: Directory.GetFiles hands back full paths, and a directory
			// anywhere above the input must not decide what is skipped.
			string fileName = Path.GetFileName(file);
			if (IsFileManagerMetadata(fileName))
			{
				continue;
			}

			string outputName = $"{Path.GetFileNameWithoutExtension(file)}.png";
			if (written.TryGetValue(outputName, out string? earlierInput))
			{
				Console.Error.WriteLine($"Failed to process {file}: its output {outputName} was already written from {earlierInput}.");
				failed++;
				continue;
			}

			try
			{
				Console.WriteLine($"Processing {file}...");
				ImagePixels image = ProcessImage(ImageDecoder.Load(file), color, args.Size, args.Padding);

				// Always write a .png extension, since the encoder always writes PNG data. FileName
				// rejects anything carrying a directory separator, and the / operator composes the
				// two into an absolute file path.
				FileName outputFileName = FileName.Create<FileName>(outputName);
				AbsoluteFilePath outputFilePath = outputDirectory / outputFileName;

				WriteReplacing(outputFilePath, stream => PngEncoder.Encode(image, stream, EncoderOptions));
				written.Add(outputName, file);
				processed++;
			}
			catch (Exception e)
			{
				// Deliberately broad. Undecodable files throw InvalidImageDataException, but locked
				// files, permission problems and malformed images that trip a check deeper in the
				// decoder all surface as something else. Any of those should cost one
				// icon, not the whole run, so the type name is included to keep it diagnosable.
				Console.Error.WriteLine($"Failed to process {file}: {e.GetType().Name}: {e.Message}");
				failed++;
			}
		}

		return new BatchResult(processed, failed);
	}

	/// <summary>
	/// Throws the <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> that writing
	/// an icon would, if the output folder cannot take a new file. CreateDirectory is a no-op on a
	/// folder that already exists, so on its own it let a read-only one through, and every icon was
	/// then decoded and processed only to fail at the save, exiting 2 as if the inputs were bad. The
	/// probe is dot-named, so even a copy left behind by a crash is skipped as metadata.
	/// </summary>
	/// <returns>
	/// Whether the output folder treats names that differ only in case as one file, read from whether
	/// the probe can also be found under its upper-case name.
	/// </returns>
	private static bool PrepareOutputDirectory(AbsoluteDirectoryPath outputDirectory)
	{
		string probeName = $".iconhelper-write-probe-{Guid.NewGuid():N}";
		AbsoluteFilePath probePath = outputDirectory / FileName.Create<FileName>(probeName);
		using FileStream probe = new(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
		return File.Exists(Path.Join(outputDirectory, probeName.ToUpperInvariant()));
	}

	/// <summary>
	/// Writes <paramref name="outputFilePath"/> through a temporary file beside it, then moves that
	/// file over the destination. A save that fails part-way, for example on a full disk, leaves no
	/// partial file under the output name and keeps the output an earlier run wrote there.
	/// </summary>
	/// <remarks>
	/// The temporary file is not a .png, and Validate rejects an output folder that is the input
	/// folder, so a file left behind by a crash is never picked up as an input.
	/// </remarks>
	internal static void WriteReplacing(string outputFilePath, Action<Stream> write)
	{
		Ensure.NotNull(outputFilePath);
		Ensure.NotNull(write);

		string temporaryPath = $"{outputFilePath}.{Path.GetRandomFileName()}.tmp";
		try
		{
			using (FileStream stream = new(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				write(stream);
			}

			File.Move(temporaryPath, outputFilePath, overwrite: true);
		}
		catch
		{
			File.Delete(temporaryPath);
			throw;
		}
	}

	/// <summary>
	/// Names that Finder and Explorer drop into any folder they open: dot-files such as .DS_Store and
	/// ._ AppleDouble files, plus Thumbs.db, ehthumbs.db and desktop.ini, and the "Icon\r" file Finder
	/// writes when a folder is given a custom icon (its data fork is empty; the icon lives in the
	/// resource fork). They are not icons, so they count as neither written nor failed; counting them
	/// as failures made every batch on such a folder exit 2 and taught scripts to ignore the code that
	/// reports real decode failures.
	/// </summary>
	internal static bool IsFileManagerMetadata(string fileName)
		=> fileName.StartsWith('.')
		|| fileName.Equals("Icon\r", StringComparison.Ordinal)
		|| fileName.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)
		|| fileName.Equals("ehthumbs.db", StringComparison.OrdinalIgnoreCase)
		|| fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Reduces an icon to a coverage mask: every pixel carries the flat target colour and the shape
	/// lives entirely in the alpha channel. The result is trimmed of its transparent margins, centred
	/// on a square canvas and scaled down to at most <paramref name="size"/> pixels.
	/// The source pixels are overwritten, and the processed image is returned as a new buffer.
	/// </summary>
	internal static ImagePixels ProcessImage(ImagePixels image, Color color, int size, int padding)
	{
		Ensure.NotNull(image);

		// The semantic Color stores linear channels as doubles. Encode to sRGB bytes once here rather
		// than per pixel, both for speed and so the pass below stays plain byte arithmetic.
		(byte colorR, byte colorG, byte colorB, byte _) = color.ToBytes();

		// COVERAGE ALGORITHM
		//
		// Turns an arbitrary icon into a coverage mask painted in a single target colour:
		// flatten to greyscale, normalize the brightness, then fold that brightness into the
		// alpha channel while the colour channels are painted flat.
		//
		// The colour channels therefore carry no shape information at all. A pixel that used to
		// come out as a dark shade of the target colour now comes out as the target colour at a
		// proportionally lower alpha, so anti-aliased edges survive as partial coverage rather
		// than as darkening. That is what lets the output composite correctly over any background
		// instead of only over the black it was previously matted against.
		//
		// The greyscale step is the black-and-white colour matrix, see Tone, which collapses
		// every pixel to a single steep, near-binary tonal value. It is computed per pixel where
		// it is needed rather than written back, since only the alpha survives into the output.
		(byte maxValue, byte fullyOpaqueMax, bool anyFullyOpaque) = FindBrightestValues(image);

		// Handle the all-black glyph case: a solid silhouette carrying its shape entirely in the
		// alpha channel. The isBlack flag forces its pixels to full intensity in the pass below so
		// the glyph takes full coverage. Without it the normalization would resolve to intensity
		// 0, which collapses the alpha to 0 and the icon would come out fully transparent.
		//
		// The decision is taken from the fully opaque pixels when there are any. Translucent pixels
		// carry junk colour the way transparent ones do: resizing black-on-transparent art without
		// premultiplying leaves a grey, half-transparent edge, and a stray pixel at alpha 1 is
		// invisible. Letting either decide switched the branch off, so the glyph's own black body
		// normalized to zero coverage and the icon came out hollow, or cropped to that one pixel.
		bool isBlack = anyFullyOpaque ? fullyOpaqueMax == 0 : maxValue == 0;

		PixelBounds bounds = FlattenToCoverageAndMeasureBounds(image, maxValue, isBlack, colorR, colorG, colorB);

		if (bounds.IsEmpty)
		{
			// No artwork to crop around, so emit an empty square rather than trying to measure one.
			// The side comes from the source canvas so the downscale-only rule still applies.
			int blankSize = Math.Min(Math.Max(image.Width, image.Height), size);
			ImagePixels blank = new(blankSize, blankSize);
			blank.Fill(colorR, colorG, colorB, 0);
			return blank;
		}

		return CropSquareAndResize(image, bounds, size, padding, colorR, colorG, colorB);
	}

	/// <summary>
	/// The tonal value of a pixel after the black-and-white colour matrix the tool has always used
	/// (ImageSharp's <c>BlackWhite</c> filter, whose red, green and blue rows are all 1.5 with a -1
	/// offset row). In the normalized 0-1 space every output channel becomes
	/// <c>clamp01(1.5 * (R + G + B) - 1)</c>, so the image collapses to a single tone.
	/// </summary>
	/// <remarks>
	/// <para>
	/// For an already-grey pixel of value v this reduces to 4.5v - 1, a steep ramp that clamps to
	/// black at v &lt;= 2/9 (~0.222) and to white at v &gt;= 4/9 (~0.444). The output is therefore
	/// near-binary: most pixels land on pure black or pure white, with only a narrow band of true
	/// midtones along anti-aliased edges. Those midtones are exactly what the normalization turns
	/// into partial coverage, and they are the reason maxValue is already 255 for most real icons.
	/// </para>
	/// <para>
	/// Scaled to bytes the matrix is <c>1.5 * (R + G + B) - 255</c>, which is always a whole or half
	/// number, so it is computed exactly in integers: <c>(3S - 509) / 2</c> is the half-up rounding
	/// of <c>(3S - 510) / 2</c>. The alpha is not involved.
	/// </para>
	/// </remarks>
	internal static byte Tone(byte r, byte g, byte b)
		=> (byte)Math.Clamp(((3 * (r + g + b)) - 509) / 2, 0, 255);

	/// <summary>
	/// Finds the highest tonal value among the pixels that are not fully transparent, which the
	/// normalization lifts to full intensity, and the highest among the fully opaque pixels, which
	/// decides the all-black glyph case. Transparent pixels are excluded from both because their
	/// colour channels are meaningless. Many encoders leave arbitrary garbage in the RGB of a fully
	/// transparent pixel, which would otherwise skew the maximum.
	/// </summary>
	private static (byte MaxValue, byte FullyOpaqueMax, bool AnyFullyOpaque) FindBrightestValues(ImagePixels image)
	{
		byte maxValue = 0;
		byte fullyOpaqueMax = 0;
		bool anyFullyOpaque = false;
		ReadOnlySpan<byte> pixels = image.ReadOnlyPixels;

		for (int i = 0; i < pixels.Length; i += 4)
		{
			byte alpha = pixels[i + 3];
			if (alpha == 0)
			{
				continue;
			}

			byte tone = Tone(pixels[i], pixels[i + 1], pixels[i + 2]);
			maxValue = Math.Max(maxValue, tone);
			if (alpha == 255)
			{
				anyFullyOpaque = true;
				fullyOpaqueMax = Math.Max(fullyOpaqueMax, tone);
			}
		}

		return (maxValue, fullyOpaqueMax, anyFullyOpaque);
	}

	/// <summary>
	/// The normalized brightness of a single pixel, which is what the coverage is scaled by.
	/// </summary>
	private static byte NormalizedIntensity(byte tone, byte alpha, byte maxValue, bool isBlack)
	{
		if (alpha == 0)
		{
			// Transparent pixels are pinned to 0 rather than normalized. maxValue was sampled from
			// opaque pixels only, so a transparent pixel whose tone exceeds it would underflow the
			// subtraction below and wrap around to a bright value.
			return 0;
		}

		if (isBlack)
		{
			// Every fully opaque pixel is pure black, so the glyph's shape is in its alpha and every
			// visible pixel takes full intensity. See the isBlack comment in ProcessImage.
			return 255;
		}

		// Normalize by *offset*, not by scale: adding (255 - maxValue) to every pixel lifts the
		// brightest opaque pixel to exactly 255 while preserving the absolute differences between
		// tones, so anti-aliased edges keep their gradient instead of being stretched apart. A
		// source whose brightest pixel is already 255 passes through unchanged.
		//
		// True black is pinned to 0 before the offset is applied. A region that flattens to black is
		// unlit and must stay fully transparent, so it falls outside the crop. Without the pin, dim
		// artwork on an opaque black background (any JPEG, for instance) would lift that background to
		// 255 - maxValue and come out as a translucent square that is never trimmed. Near-black
		// anti-aliasing still carries the offset, so edge gradients are preserved.
		if (tone == 0)
		{
			return 0;
		}

		return (byte)(255 - (maxValue - tone));
	}

	/// <summary>
	/// Paints the flat target colour across every pixel and folds the normalized brightness into the
	/// alpha channel, returning the bounding box of the visible artwork. The two are done in one pass
	/// because it is already walking every pixel, and the crop needs those bounds to trim the
	/// transparent margins.
	/// </summary>
	private static PixelBounds FlattenToCoverageAndMeasureBounds(
		ImagePixels image,
		byte maxValue,
		bool isBlack,
		byte colorR,
		byte colorG,
		byte colorB)
	{
		// Seeded inverted, so an image with nothing visible in it leaves them that way and reports
		// itself as empty.
		int top = image.Height;
		int left = image.Width;
		int right = 0;
		int bottom = 0;

		for (int y = 0; y < image.Height; y++)
		{
			Span<byte> row = image.GetRow(y);

			for (int x = 0; x < image.Width; x++)
			{
				Span<byte> pixel = row.Slice(x * 4, 4);

				byte intensity = NormalizedIntensity(Tone(pixel[0], pixel[1], pixel[2]), pixel[3], maxValue, isBlack);

				// Merge the brightness into the alpha. Coverage is the product of the two, so a
				// half-lit pixel at full alpha and a fully lit pixel at half alpha both describe
				// half coverage. Integer arithmetic throughout, so a fully lit, fully opaque pixel
				// lands back on exactly 255 rather than a float rounding of it.
				byte coverage = (byte)(pixel[3] * intensity / 255);

				// Measure the bounds against the *merged* alpha, not the source alpha. An opaque
				// but unlit pixel now contributes nothing visible, so including it would pad the
				// crop out around artwork that is not there.
				if (coverage != 0)
				{
					left = Math.Min(left, x);
					top = Math.Min(top, y);
					right = Math.Max(right, x);
					bottom = Math.Max(bottom, y);
				}

				// Paint the target colour flat, transparent pixels included. A uniform colour field
				// gives the Resize below no other colour to blend inward at the edges, which is
				// what used to produce a dark or off-colour halo.
				pixel[0] = colorR;
				pixel[1] = colorG;
				pixel[2] = colorB;
				pixel[3] = coverage;
			}
		}

		return new PixelBounds(left, top, right, bottom);
	}

	/// <summary>
	/// Crops to the artwork, squares it off, and scales it down to at most
	/// <paramref name="size"/> pixels, insetting the content by <paramref name="padding"/> per side
	/// without changing the final canvas size. The padding is clamped to what the canvas can carry,
	/// see <see cref="EffectivePadding"/>.
	/// </summary>
	private static ImagePixels CropSquareAndResize(
		ImagePixels image,
		PixelBounds bounds,
		int size,
		int padding,
		byte colorR,
		byte colorG,
		byte colorB)
	{
		int newSize = Math.Max(bounds.Width, bounds.Height);

		// We intentionally only shrink the image and not grow it
		int finalSize = Math.Min(newSize, size);
		int finalContentSize = finalSize - (EffectivePadding(finalSize, padding) * 2);

		// Scale the cropped artwork first, keeping its aspect ratio, and only square it off once it
		// is at its final size. Squaring at source resolution allocated newSize² pixels, so a
		// 20000×40 banner peaked at 1.6 GB and a 60000×1 divider threw (#133).
		(int contentWidth, int contentHeight) = ScaledContentSize(bounds.Width, bounds.Height, finalContentSize);
		ImagePixels content = image.Crop(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
		if (contentWidth != bounds.Width || contentHeight != bounds.Height)
		{
			content = content.Resize(contentWidth, contentHeight);
		}

		// Resampling runs on premultiplied alpha, and unpremultiplying a faint edge pixel can round
		// its colour a step away from the target. The shape is entirely in the alpha, so the colour
		// is painted flat again rather than left to that rounding.
		Span<byte> pixels = content.Pixels;
		for (int i = 0; i < pixels.Length; i += 4)
		{
			pixels[i] = colorR;
			pixels[i + 1] = colorG;
			pixels[i + 2] = colorB;
		}

		// Padding is the target colour at zero alpha, so the canvas stays one uniform colour field.
		return content.Pad(finalSize, finalSize, colorR, colorG, colorB, 0);
	}

	/// <summary>
	/// The size the cropped artwork is scaled to: its longest side becomes
	/// <paramref name="contentSize"/>, the other keeps the aspect ratio, and neither drops below one
	/// pixel.
	/// </summary>
	/// <remarks>
	/// This is what keeps memory proportional to the input and the output rather than to the square
	/// of the artwork's longest side (#133). The intermediate image is never larger than the crop or
	/// the final canvas.
	/// </remarks>
	internal static (int Width, int Height) ScaledContentSize(int width, int height, int contentSize)
	{
		int longest = Math.Max(width, height);
		int Scale(int side) => side == longest
			? contentSize
			: (int)Math.Max(1, Math.Round((double)side * contentSize / longest, MidpointRounding.AwayFromZero));
		return (Scale(width), Scale(height));
	}

	/// <summary>
	/// The padding actually applied to a canvas of <paramref name="canvasSize"/> pixels, clamped so
	/// that at least one pixel of content survives.
	/// </summary>
	/// <remarks>
	/// <para>
	/// <see cref="Arguments.Validate"/> checks the requested padding against <c>--size</c>, but
	/// sizing is downscale-only, so the canvas is <c>min(trimmedSquareSize, size)</c>. Artwork that
	/// trims smaller than <c>--size</c> gets a canvas the validated padding need not fit on:
	/// <c>--size 100 --padding 45</c> validates, and then artwork trimming to 80 square asks for 90
	/// pixels of padding on an 80 pixel canvas. That drove the content size to zero or negative and
	/// <c>Resize</c> threw, costing that file in a batch the user had configured correctly.
	/// </para>
	/// <para>
	/// Clamping is preferred over reporting the file as failed because the requested padding is not
	/// wrong, it is only unsatisfiable on this particular input, and a batch of assorted icon sizes
	/// would otherwise fail exactly the small ones. Every padding that already fits is applied
	/// unchanged, so this only engages where the tool used to throw.
	/// </para>
	/// </remarks>
	private static int EffectivePadding(int canvasSize, int padding)
		=> Math.Min(padding, (canvasSize - 1) / 2);
}
