// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper.Test;

using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

using CommandLine;

using ktsu.Semantics.Paths;

[TestClass]
public class ArgumentsTests
{
	/// <summary>
	/// Builds arguments whose paths are valid, so that only the property under test can fail.
	/// </summary>
	private static Arguments ValidArguments(TempDirectory temp)
	{
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		return new Arguments
		{
			InputPath = input,
			OutputPath = temp.Combine("out"),
		};
	}

	[TestMethod]
	public void DefaultsAreWhiteAt128PixelsWithNoPadding()
	{
		Arguments args = new();

		Assert.AreEqual("#FFFFFF", args.Color);
		Assert.AreEqual(128, args.Size);
		Assert.AreEqual(0, args.Padding);
		Assert.AreEqual(string.Empty, args.InputPath);
		Assert.AreEqual(string.Empty, args.OutputPath);
	}

	[TestMethod]
	public void ValidateAcceptsWellFormedArguments()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsTrue(valid, $"Expected valid arguments but got: {string.Join(", ", errors)}");
		Assert.IsEmpty(errors);
	}

	[TestMethod]
	public void ValidateAcceptsPaddingBelowHalfTheSize()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 64;
		args.Padding = 31;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsTrue(valid, "Padding of 31 is below half of 64 and should be accepted.");
		Assert.IsEmpty(errors);
	}

	[TestMethod]
	public void ValidateRejectsPaddingEqualToHalfTheSize()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 64;
		args.Padding = 32;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "Padding equal to half the size leaves no content and should be rejected.");
		Assert.HasCount(1, errors);
		Assert.AreEqual("Padding must be less than half the size of the image.", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsNegativePadding()
	{
		// The upper bound never caught this: -5 >= 64 is false. The run then produced an output
		// larger than the documented min(squareSize, size) canvas and exited 0 to say it worked.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 128;
		args.Padding = -5;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "Negative padding grows the canvas instead of insetting content.");
		Assert.HasCount(1, errors);
		Assert.AreEqual("Padding must not be negative.", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsASizeThatIsNotPositive()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 0;
		args.Padding = 0;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "A size of zero leaves no canvas at all.");
		Assert.HasCount(1, errors, $"Expected only the size error but got: {string.Join(", ", errors)}");
		Assert.AreEqual("Size must be greater than zero.", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsANegativeSizeAndPaddingTogether()
	{
		// The combination the upper bound was least able to catch: -20 >= -10 / 2 is false, so
		// both values passed validation untouched and the pair reached the pipeline.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = -10;
		args.Padding = -20;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "Neither a negative size nor a negative padding is usable.");
		Assert.HasCount(2, errors, $"Expected a size and a padding error but got: {string.Join(", ", errors)}");
	}

	[TestMethod]
	public void ValidateAcceptsPaddingThatLeavesOnePixelOnAnOddSize()
	{
		// 16 pixels a side on a 33 pixel canvas leaves one pixel of content, which is what the
		// pipeline's own clamp, (size - 1) / 2, allows. Integer division (33 / 2 == 16) used to
		// reject it.
		using TempDirectory temp = new();
		Arguments rejected = ValidArguments(temp);
		rejected.Size = 33;
		rejected.Padding = 17;

		Arguments accepted = ValidArguments(temp);
		accepted.Size = 33;
		accepted.Padding = 16;

		Assert.IsFalse(rejected.Validate(out _), "Padding of 17 on 33 pixels leaves no content.");
		Assert.IsTrue(accepted.Validate(out _), "Padding of 16 on 33 pixels leaves one pixel of content.");
	}

	[TestMethod]
	[DataRow(1, 0)]
	[DataRow(3, 1)]
	public void ValidateAcceptsTheSmallestSizesThePipelineHandles(int size, int padding)
	{
		// Size / 2 rounded these down to a bound of 0 and 1, so --size 1 failed even at the
		// default padding of 0, and --size 3 --padding 1 was refused though it leaves a pixel.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = size;
		args.Padding = padding;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsTrue(valid, $"Expected --size {size} --padding {padding} to be valid but got: {string.Join(", ", errors)}");
	}

	[TestMethod]
	[DataRow((int.MaxValue / 2) + 1)]
	[DataRow(int.MaxValue)]
	public void ValidateRejectsPaddingWhoseDoubleOverflowsAnInt(int padding)
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 128;
		args.Padding = padding;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, $"Padding {padding} is far above half of 128 and should be rejected.");
		Assert.HasCount(1, errors);
		Assert.AreEqual("Padding must be less than half the size of the image.", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsPaddingThatLeavesNoContentOnASmallSize()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Size = 4;
		args.Padding = 2;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "Two pixels a side on a four pixel canvas leaves no content.");
		Assert.HasCount(1, errors);
		Assert.AreEqual("Padding must be less than half the size of the image.", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnInputDirectoryThatDoesNotExist()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.InputPath = temp.UncreatedSubdirectory("nowhere");

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "A missing input directory should be caught by validation, not at enumeration time.");
		Assert.HasCount(1, errors);
		Assert.Contains("--input directory does not exist", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnInputThatIsAFile()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		string file = temp.Combine("not-a-directory.png");
		File.WriteAllText(file, "x");
		args.InputPath = file;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("--input is a file, not a directory", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnOutputThatIsAFile()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		string file = temp.Combine("occupied.png");
		File.WriteAllText(file, "x");
		args.OutputPath = file;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("--output is a file, not a directory", errors[0]);
	}

	[TestMethod]
	public void ValidateAcceptsAnOutputDirectoryThatDoesNotExistYet()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.OutputPath = temp.UncreatedSubdirectory("created-later");

		Assert.IsTrue(args.Validate(out _), "The output directory is created on demand, so it need not exist yet.");
	}

	[TestMethod]
	public void ValidateRejectsAnOutputThatIsTheInputDirectory()
	{
		// Every output is <base name>.png, so writing into the input directory replaces the .png
		// sources with their own masks.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.OutputPath = args.InputPath + Path.DirectorySeparatorChar;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("--output must not be the --input directory", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnOutputThatIsASymlinkToTheInputDirectory()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.OutputPath = temp.Combine("link-to-in");
		CreateDirectoryLinkOrSkip(args.OutputPath, args.InputPath);

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid, "A symlink to --input is the same folder, so its icons would be overwritten.");
		Assert.HasCount(1, errors);
		Assert.Contains("--output must not be the --input directory", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnInputThatIsASymlinkToTheOutputDirectory()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		Directory.CreateDirectory(args.OutputPath);
		args.InputPath = temp.Combine("link-to-out");
		CreateDirectoryLinkOrSkip(args.InputPath, args.OutputPath);

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("--output must not be the --input directory", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsAnOutputReachedThroughASymlinkedParent()
	{
		// base/icons is the input; link-to-base/icons is the same folder through a linked ancestor.
		using TempDirectory temp = new();
		string baseDirectory = temp.Combine("base");
		string input = Path.Join(baseDirectory, "icons");
		Directory.CreateDirectory(input);
		string link = temp.Combine("link-to-base");
		CreateDirectoryLinkOrSkip(link, baseDirectory);
		Arguments args = new()
		{
			InputPath = input,
			OutputPath = Path.Join(link, "icons"),
		};

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("--output must not be the --input directory", errors[0]);
	}

	[TestMethod]
	public void ValidateAcceptsAnOutputThatIsASymlinkToAnotherDirectory()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		string elsewhere = temp.Combine("elsewhere");
		Directory.CreateDirectory(elsewhere);
		args.OutputPath = temp.Combine("link-to-elsewhere");
		CreateDirectoryLinkOrSkip(args.OutputPath, elsewhere);

		Assert.IsTrue(args.Validate(out Collection<string> errors), string.Join(", ", errors));
	}

	[TestMethod]
	public void ValidateFallsBackToTheTextComparisonForALinkLoop()
	{
		// loop-a -> loop-b -> loop-a can't be resolved. The paths differ as text, so validation
		// passes rather than throwing. The loop is an ancestor of --output because a loop link
		// itself reads as an existing file and is rejected before the paths are compared.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		string loopA = temp.Combine("loop-a");
		CreateDirectoryLinkOrSkip(loopA, temp.Combine("loop-b"));
		CreateDirectoryLinkOrSkip(temp.Combine("loop-b"), loopA);
		args.OutputPath = Path.Join(loopA, "out");

		Assert.IsTrue(args.Validate(out Collection<string> errors), string.Join(", ", errors));
	}

	[TestMethod]
	public void ValidateStopsFollowingALinkWhoseTargetRunsBackThroughIt()
	{
		// nest -> nest/inner: every resolution of nest leads back through nest, one level deeper.
		// Resolution must give up instead of recursing forever.
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		string nest = temp.Combine("nest");
		CreateDirectoryLinkOrSkip(nest, Path.Join(nest, "inner"));
		args.OutputPath = Path.Join(nest, "out");

		Assert.IsTrue(args.Validate(out Collection<string> errors), string.Join(", ", errors));
	}

	[TestMethod]
	public void SharesFilesWithIsTrueForTheSameFolderSpelledDifferently()
	{
		using TempDirectory temp = new();
		string folder = temp.Combine("icons");
		Directory.CreateDirectory(folder);
		string otherSpelling = Path.Join(temp.FullPath, ".", "icons", "..", "icons");

		Assert.IsTrue(Arguments.SharesFilesWith(folder, otherSpelling));
		Assert.IsEmpty(Directory.GetFiles(folder), "The probe file must not be left behind.");
	}

	[TestMethod]
	public void SharesFilesWithIsFalseForDifferentFolders()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		Directory.CreateDirectory(output);

		Assert.IsFalse(Arguments.SharesFilesWith(input, output));
		Assert.IsEmpty(Directory.GetFiles(output), "The probe file must not be left behind.");
	}

	[TestMethod]
	public void SharesFilesWithCannotTellForAnOutputThatDoesNotExistYet()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);

		Assert.IsNull(Arguments.SharesFilesWith(input, temp.UncreatedSubdirectory("out")));
	}

	[TestMethod]
	public void ValidateAcceptsFoldersDifferingOnlyInCaseOnACaseSensitiveVolume()
	{
		// Icons and icons are two folders on ext4 or a case-sensitive APFS volume. Guessing case
		// sensitivity from the OS rejected this pair on macOS whatever the volume was (#166).
		using TempDirectory temp = new();
		temp.RequireCaseSensitive();
		string input = temp.Combine("Icons");
		string output = temp.Combine("icons");
		Directory.CreateDirectory(input);
		Directory.CreateDirectory(output);
		Arguments args = new() { InputPath = input, OutputPath = output };

		Assert.IsTrue(args.Validate(out Collection<string> errors), string.Join(", ", errors));
	}

	private static void CreateDirectoryLinkOrSkip(string link, string target)
	{
		try
		{
			Directory.CreateSymbolicLink(link, target);
		}
		catch (IOException e)
		{
			Assert.Inconclusive($"Directory symlinks can't be created here: {e.Message}");
		}
		catch (UnauthorizedAccessException e)
		{
			Assert.Inconclusive($"Directory symlinks can't be created here: {e.Message}");
		}
	}

	[TestMethod]
	public void ValidateRejectsEmptyPaths()
	{
		Arguments args = new();

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(2, errors, $"Both paths should be reported: {string.Join(", ", errors)}");
	}

	[TestMethod]
	public void ValidateRejectsAnUnparseableColor()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Color = "not-a-color";

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("is not a color", errors[0]);
	}

	[TestMethod]
	[DataRow("transparent")]
	[DataRow("#FF880000")]
	public void ValidateRejectsAFullyTransparentColor(string color)
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.Color = color;

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(1, errors);
		Assert.Contains("is fully transparent", errors[0]);
	}

	[TestMethod]
	public void ValidateReportsEveryProblemAtOnce()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.InputPath = temp.UncreatedSubdirectory("nowhere");
		args.Size = 32;
		args.Padding = 99;
		args.Color = "nonsense";

		bool valid = args.Validate(out Collection<string> errors);

		Assert.IsFalse(valid);
		Assert.HasCount(3, errors, $"Expected padding, input and color errors but got: {string.Join(", ", errors)}");
	}

	[TestMethod]
	public void ResolvingInputTurnsARelativePathIntoAnAbsoluteOne()
	{
		using TempDirectory temp = new();
		Arguments args = ValidArguments(temp);
		args.InputPath = ".";

		Assert.IsTrue(args.TryResolveInput(out AbsoluteDirectoryPath? resolved, out string? error), error);
		Assert.AreEqual(Directory.GetCurrentDirectory(), (string)resolved);
	}

	/// <summary>
	/// Parses a command line the way <c>Main</c> does, so the tests see which tokens bind and which
	/// are left over.
	/// </summary>
	private static Arguments Parse(params string[] commandLine)
	{
		using Parser parser = new(settings => settings.HelpWriter = null);
		Arguments? parsed = null;
		parser.ParseArguments<Arguments>(commandLine)
			.WithParsed(a => parsed = a)
			.WithNotParsed(e => Assert.Fail($"Expected the command line to parse, but got: {string.Join(", ", e.Select(x => x.Tag))}"));
		return parsed!;
	}

	[TestMethod]
	public void ValidateRejectsTheSecondHalfOfAnUnquotedOutputPath()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		string output = temp.Combine("my");

		Arguments args = Parse("-i", input, "-o", output, "icons", "-c", "red");

		Assert.IsFalse(args.Validate(out Collection<string> errors));
		Assert.HasCount(1, errors, string.Join(", ", errors));
		Assert.Contains("icons", errors[0]);
		Assert.Contains("Quote paths that contain spaces", errors[0]);
	}

	[TestMethod]
	public void ValidateRejectsASecondSize()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);

		Arguments args = Parse("-i", input, "-o", temp.Combine("out"), "-s", "64", "32");

		Assert.IsFalse(args.Validate(out Collection<string> errors));
		Assert.HasCount(1, errors, string.Join(", ", errors));
		Assert.Contains("32", errors[0]);
	}

	[TestMethod]
	public void ValidateNamesEveryStrayArgument()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);

		Arguments args = Parse("-i", input, "-o", temp.Combine("out"), "extra", "more");

		Assert.IsFalse(args.Validate(out Collection<string> errors));
		Assert.HasCount(1, errors, string.Join(", ", errors));
		Assert.Contains("extra more", errors[0]);
	}

	[TestMethod]
	public void ExecuteExitsOneForAStrayArgumentWithoutCreatingTheOutputFolder()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		string output = temp.UncreatedSubdirectory("my");

		Arguments args = Parse("-i", input, "-o", output, "icons");

		Assert.AreEqual(IconHelper.ExitInvalidArguments, IconHelper.Execute(args));
		Assert.IsFalse(Directory.Exists(output));
	}

	[TestMethod]
	public void ParsedArgumentsWithNoStrayTokensStillValidate()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);

		Arguments args = Parse("-i", input, "-o", temp.Combine("out"), "-s", "64");

		Assert.IsTrue(args.Validate(out Collection<string> errors), string.Join(", ", errors));
		Assert.IsEmpty(args.Unbound);
	}
}
