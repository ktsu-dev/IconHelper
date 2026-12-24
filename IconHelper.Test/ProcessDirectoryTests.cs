// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper.Test;

using System.IO;

using CommandLine;

using ktsu.Imaging;

using ktsu.Semantics.Color;

using Color = ktsu.Semantics.Color.Color;

[TestClass]
public class ProcessDirectoryTests
{
	private static Arguments ArgumentsFor(string input, string output) => new()
	{
		InputPath = input,
		OutputPath = output,
		Size = 32,
		Padding = 0,
	};

	private static void WritePng(string path, int size)
	{
		ImagePixels image = TestImages.Blank(size, size);
		TestImages.FillRect(image, size / 4, size / 4, size / 2, size / 2, new Rgba(255, 255, 255, 255));
		TestImages.SavePng(image, path);
	}

	[TestMethod]
	public void CreatesTheOutputDirectoryWhenItDoesNotExist()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		WritePng(Path.Combine(input, "icon.png"), 64);

		string output = temp.UncreatedSubdirectory("does-not-exist-yet");
		Assert.IsFalse(Directory.Exists(output), "Precondition: the output directory must not exist.");

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.IsTrue(Directory.Exists(output), "The output directory should be created automatically.");
		Assert.AreEqual(1, result.Written);
	}

	[TestMethod]
	public void EveryWrittenPixelCarriesTheTargetColourIncludingTransparentOnes()
	{
		// The pipeline paints the target colour into every pixel, transparent ones and the padding included, so
		// straight-alpha bilinear sampling never blends a dark fringe into the edges. The encoder used to clear
		// alpha-0 pixels to black on save, undoing that work in the file (#161).
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		ImagePixels source = TestImages.Blank(96, 64);
		TestImages.FillRect(source, 20, 12, 40, 30, new Rgba(255, 255, 255, 255));
		TestImages.FillRect(source, 60, 12, 8, 30, new Rgba(255, 255, 255, 128));
		TestImages.SavePng(source, Path.Join(input, "icon.png"));

		Arguments args = ArgumentsFor(input, output);
		args.Color = "#3080FF";
		args.Padding = 4;
		Color colour = TestImages.ParseColor(args.Color);

		BatchResult result = IconHelper.ProcessDirectory(args, colour);
		Assert.AreEqual(1, result.Written);

		ImagePixels written = ImageDecoder.Load(Path.Join(output, "icon.png"));
		int transparent = 0;
		for (int y = 0; y < written.Height; y++)
		{
			for (int x = 0; x < written.Width; x++)
			{
				Rgba pixel = written.At(x, y);
				if (pixel.A == 0)
				{
					transparent++;
				}

				Assert.AreEqual(
					(0x30, 0x80, 0xFF),
					(pixel.R, pixel.G, pixel.B),
					$"Pixel ({x},{y}) at alpha {pixel.A} should carry the target colour.");
			}
		}

		Assert.IsGreaterThan(0, transparent, "Precondition: the output should have transparent padding to check.");
	}

	[TestMethod]
	public void RewritesTheOutputExtensionToPng()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		ImagePixels bitmap = TestImages.Blank(64, 64);
		TestImages.FillRect(bitmap, 16, 16, 32, 32, new Rgba(255, 255, 255, 255));
		TestImages.SaveBmp(bitmap, Path.Join(input, "photo.bmp"));

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(1, result.Written);
		Assert.IsTrue(File.Exists(Path.Join(output, "photo.png")), "A .bmp input should produce a .png output.");
		Assert.IsFalse(File.Exists(Path.Join(output, "photo.bmp")), "The original extension should not be reused.");
	}

	[TestMethod]
	public void InputsSharingABaseNameDoNotOverwriteEachOther()
	{
		// save.png and save.tga both map to save.png. Writing both left only the later file on disk while the summary
		// counted two, so the second is reported as failed instead and the first is kept.
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "save.png"), 64);

		ImagePixels bitmap = TestImages.Blank(64, 64);
		TestImages.FillRect(bitmap, 16, 16, 32, 32, new Rgba(255, 255, 255, 255));
		TestImages.SaveTga(bitmap, Path.Join(input, "save.tga"));

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(1, result.Written, "Only one output file can exist for the shared name.");
		Assert.AreEqual(1, result.Failed, "The colliding input must be reported, not silently overwritten.");
		Assert.HasCount(result.Written, Directory.GetFiles(output), "The written count must match the files on disk.");
		Assert.AreEqual(IconHelper.ExitSomeFilesFailed, IconHelper.ExitCodeFor(result));
	}

	[TestMethod]
	public void InputsDifferingOnlyInCaseCollideOnACaseInsensitiveOutput()
	{
		// Save.png and save.PNG are one file on WSL's /mnt/c or an exFAT drive, even under Linux, so
		// the second overwrote the first while both counted as written (#166). The collision check
		// follows what the output folder reports, which the substituted probe stands in for here.
		using TempDirectory temp = new();
		temp.RequireCaseSensitive();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "Save.png"), 64);
		WritePng(Path.Join(input, "save.PNG"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White, _ => true);

		Assert.AreEqual(1, result.Written, "A case-insensitive folder holds one file for both names.");
		Assert.AreEqual(1, result.Failed, "The colliding input must be reported, not silently overwritten.");
	}

	[TestMethod]
	public void InputsDifferingOnlyInCaseAreBothWrittenOnACaseSensitiveOutput()
	{
		// The reverse of the case above, through the real probe: on a case-sensitive folder, including
		// a case-sensitive APFS volume, Save.png and save.png are two files and neither is a collision.
		using TempDirectory temp = new();
		temp.RequireCaseSensitive();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "Save.png"), 64);
		WritePng(Path.Join(input, "save.PNG"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(2, result.Written);
		Assert.AreEqual(0, result.Failed);
		Assert.HasCount(2, Directory.GetFiles(output));
	}

	[TestMethod]
	public void InputsSharingABaseNameKeepTheOrdinallyFirstInput()
	{
		// Directory.GetFiles order is up to the file system (hash order on ext4, alphabetical on
		// NTFS), so the kept input changed from one base name to the next and from one OS to the
		// other. Ordinal order puts .bmp before .png, so the .bmp must win every collision. Several
		// names are used because a single pair can come back in ordinal order by luck.
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		string[] names = ["save", "home", "logo", "star", "gear", "user", "bell"];
		foreach (string name in names)
		{
			// The .png is a filled square, which trims to a canvas filled edge to edge. The .bmp is a
			// wide bar, which squares to a canvas with transparent rows above and below it.
			WritePng(Path.Join(input, $"{name}.png"), 64);
			ImagePixels bitmap = TestImages.Blank(64, 64);
			TestImages.FillRect(bitmap, 0, 28, 64, 8, new Rgba(255, 255, 255, 255));
			TestImages.SaveBmp(bitmap, Path.Join(input, $"{name}.bmp"));
		}

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(names.Length, result.Written);
		Assert.AreEqual(names.Length, result.Failed);
		foreach (string name in names)
		{
			ImagePixels written = ImageDecoder.Load(Path.Join(output, $"{name}.png"));
			Assert.AreEqual(0, written.At(written.Width / 2, 0).A, $"{name}.png should come from {name}.bmp, which sorts before {name}.png.");
		}
	}

	[TestMethod]
	public void ProcessesInputsWhoseNamesContainNewPng()
	{
		using TempDirectory temp = new();
		// The tool never writes a ".new.png" name, so skipping one protected nothing and silently
		// dropped real inputs: a folder of nothing else printed "0 file(s) written" and exited 0.
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Combine(input, "keep.png"), 64);
		WritePng(Path.Combine(input, "play.new.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(2, result.Written, "An input named '*.new.png' should be processed like any other.");
		Assert.AreEqual(0, result.Failed);
		Assert.IsTrue(File.Exists(Path.Combine(output, "keep.png")));
		Assert.IsTrue(File.Exists(Path.Combine(output, "play.new.png")));
	}

	[TestMethod]
	public void ContinuesAfterAFileThatCannotBeDecoded()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		File.WriteAllText(Path.Combine(input, "notes.txt"), "definitely not an image");
		WritePng(Path.Combine(input, "good.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(1, result.Written, "The undecodable file should be skipped but the valid one still processed.");
		Assert.AreEqual(1, result.Failed, "The undecodable file should be counted as a failure.");
		Assert.IsTrue(File.Exists(Path.Combine(output, "good.png")));
	}

	[TestMethod]
	public void SkipsFileManagerMetadataWithoutCountingItAsFailed()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		File.WriteAllBytes(Path.Join(input, ".DS_Store"), [0, 0, 0, 1, (byte)'B', (byte)'u', (byte)'d', (byte)'1']);
		File.WriteAllText(Path.Join(input, "._good.png"), "AppleDouble resource fork");
		File.WriteAllText(Path.Join(input, "desktop.ini"), "[.ShellClassInfo]\r\n");
		File.WriteAllText(Path.Join(input, "THUMBS.DB"), "not an image");
		File.WriteAllText(Path.Join(input, "ehthumbs.db"), "not an image");
		WritePng(Path.Join(input, "good.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(new BatchResult(1, 0), result, "File-manager metadata should be neither written nor failed.");
		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.ExitCodeFor(result));
		Assert.AreEqual(1, Directory.GetFiles(output).Length);
	}

	[TestMethod]
	public void TreatsFindersCustomFolderIconFileAsMetadata()
	{
		Assert.IsTrue(IconHelper.IsFileManagerMetadata("Icon\r"), "Finder's custom folder icon file is metadata, not an icon.");
		Assert.IsFalse(IconHelper.IsFileManagerMetadata("Icon"), "Only the CR-suffixed name is Finder's; a plain Icon file is still an input.");
		Assert.IsFalse(IconHelper.IsFileManagerMetadata("icon\r"), "Finder always writes the name with a capital I.");
	}

	[TestMethod]
	public void SkipsFindersCustomFolderIconFileWithoutCountingItAsFailed()
	{
		// Windows can't create a file name containing a carriage return, and a folder that held one
		// would not reach the tool there anyway, so the batch-level check runs on Linux and macOS.
		if (OperatingSystem.IsWindows())
		{
			Assert.Inconclusive("Windows cannot create a file named \"Icon\\r\".");
		}

		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		File.WriteAllBytes(Path.Join(input, "Icon\r"), []);
		WritePng(Path.Join(input, "star.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(new BatchResult(1, 0), result, "Finder's Icon\\r file should be neither written nor failed.");
		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.ExitCodeFor(result));
	}

	[TestMethod]
	public void ReportsAndSkipsAFileThatCannotBeOpened()
	{
		// A locked file fails with an IOException rather than the decoder's
		// InvalidImageDataException. It should cost one icon, not the whole batch.
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		// Named so that the locked file is enumerated before the valid one.
		string locked = Path.Combine(input, "a-locked.png");
		WritePng(locked, 64);
		WritePng(Path.Combine(input, "z-good.png"), 64);

		using (FileStream hold = new(locked, FileMode.Open, FileAccess.Read, FileShare.None))
		{
			BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

			Assert.AreEqual(1, result.Written, "The valid icon should still be written.");
			Assert.AreEqual(1, result.Failed, "The locked file should be counted as a failure.");
			Assert.IsTrue(File.Exists(Path.Combine(output, "z-good.png")));
			Assert.IsFalse(File.Exists(Path.Combine(output, "a-locked.png")));
		}
	}

	[TestMethod]
	public void AnOutputFolderUnderAFileExitsWithInvalidArgumentsInsteadOfThrowing()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "icon.png"), 64);

		// The parent of the output is a file, so the folder can never be created. Validate only
		// rejects an output that is itself an existing file, so this gets as far as the batch.
		string output = Path.Join(input, "icon.png", "sub");

		Assert.AreEqual(IconHelper.ExitInvalidArguments, IconHelper.Execute(ArgumentsFor(input, output)));
	}

	[TestMethod]
	public void ExecuteRejectsATransparentColorWithoutWritingIcons()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "icon.png"), 64);

		Arguments args = ArgumentsFor(input, output);
		args.Color = "transparent";

		Assert.AreEqual(IconHelper.ExitInvalidArguments, IconHelper.Execute(args));
		Assert.IsFalse(File.Exists(Path.Join(output, "icon.png")), "No solid black icon should be written.");
	}

	[TestMethod]
	public void AnExistingReadOnlyOutputFolderExitsWithInvalidArgumentsAndWritesNothing()
	{
		// Mode bits are POSIX; Windows read-only folders are an attribute Explorer itself ignores.
		if (OperatingSystem.IsWindows())
		{
			Assert.Inconclusive("Read-only folder modes are POSIX only.");
			return;
		}

		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		Directory.CreateDirectory(output);
		WritePng(Path.Join(input, "a.png"), 64);
		WritePng(Path.Join(input, "b.png"), 64);

		UnixFileMode original = File.GetUnixFileMode(output);
		File.SetUnixFileMode(output, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
		try
		{
			if (CanCreateAFileIn(output))
			{
				// Root, and some container file systems, ignore mode bits, so there is nothing to test.
				Assert.Inconclusive("This process can write to a mode 555 folder, so the folder is not read-only to it.");
			}

			Assert.AreEqual(IconHelper.ExitInvalidArguments, IconHelper.Execute(ArgumentsFor(input, output)));
			Assert.IsEmpty(Directory.GetFileSystemEntries(output), "Nothing should be written, the write probe included.");
		}
		finally
		{
			File.SetUnixFileMode(output, original);
		}
	}

	[TestMethod]
	public void LeavesNoWriteProbeBehindInAWritableOutputFolder()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "icon.png"), 64);

		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.Execute(ArgumentsFor(input, output)));
		CollectionAssert.AreEqual(new[] { Path.Join(output, "icon.png") }, Directory.GetFileSystemEntries(output));
	}

	private static bool CanCreateAFileIn(string directory)
	{
		string probe = Path.Join(directory, $"probe-{Guid.NewGuid():N}");
		try
		{
			File.WriteAllBytes(probe, []);
			File.Delete(probe);
			return true;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
		catch (IOException)
		{
			return false;
		}
	}

	[TestMethod]
	public void ExecuteReportsInvalidArgumentsForAMissingInput()
	{
		using TempDirectory temp = new();

		Assert.AreEqual(
			IconHelper.ExitInvalidArguments,
			IconHelper.Execute(ArgumentsFor(temp.UncreatedSubdirectory("missing"), temp.Combine("out"))));
	}

	[TestMethod]
	public void ExecuteReportsSuccessForAGoodRun()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		WritePng(Path.Join(input, "icon.png"), 64);

		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.Execute(ArgumentsFor(input, temp.Combine("out"))));
	}

	[TestMethod]
	public void AnInputWhoseImagesAllSitInSubfoldersExitsNonZeroAndNamesThem()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("icons");
		Directory.CreateDirectory(Path.Join(input, "ui"));
		Directory.CreateDirectory(Path.Join(input, "actions"));
		WritePng(Path.Join(input, "ui", "art64.png"), 64);
		WritePng(Path.Join(input, "actions", "save.png"), 64);

		string output = temp.Combine("out");

		Assert.AreEqual(
			IconHelper.ExitInvalidArguments,
			IconHelper.Execute(ArgumentsFor(input, output)),
			"A run that found nothing to process must not report success.");
		Assert.IsEmpty(Directory.GetFiles(output));

		// Console output is not captured here: tests run in parallel and share Console.Out.
		StringAssert.Contains(IconHelper.DescribeEmptyInput(input), "Skipped subfolders: actions, ui.");
	}

	[TestMethod]
	public void DescribeEmptyInputSaysOnlyTheTopLevelIsReadWhenThereAreNoSubfolders()
	{
		using TempDirectory temp = new();
		Directory.CreateDirectory(Path.Join(temp.FullPath, ".git"));

		string message = IconHelper.DescribeEmptyInput(temp.FullPath);

		StringAssert.Contains(message, "Only the top level of the input folder is read.");
		Assert.DoesNotContain("Skipped subfolders", message);
	}

	[TestMethod]
	public void ExitCodeIsSuccessWhenNothingFailed()
	{
		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.ExitCodeFor(new BatchResult(4, 0)));
	}

	[TestMethod]
	public void ExitCodeIsSuccessForAnEmptyRun()
	{
		// ExitCodeFor only maps a batch that ran. Execute reports an input with nothing to process
		// before it gets here, see AnInputWhoseImagesAllSitInSubfoldersExitsNonZeroAndNamesThem.
		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.ExitCodeFor(new BatchResult(0, 0)));
	}

	[TestMethod]
	public void ExitCodeReportsFailureWhenAnyFileFailed()
	{
		Assert.AreEqual(IconHelper.ExitSomeFilesFailed, IconHelper.ExitCodeFor(new BatchResult(9, 1)));
		Assert.AreEqual(IconHelper.ExitSomeFilesFailed, IconHelper.ExitCodeFor(new BatchResult(0, 3)));
	}

	[TestMethod]
	public void HelpAndVersionRequestsExitSuccessfully()
	{
		Assert.AreEqual(
			IconHelper.ExitSuccess,
			IconHelper.ExitCodeForParseErrors([ErrorType.HelpRequestedError]));
		Assert.AreEqual(
			IconHelper.ExitSuccess,
			IconHelper.ExitCodeForParseErrors([ErrorType.VersionRequestedError]));
	}

	[TestMethod]
	public void UnusableArgumentsExitWithTheInvalidArgumentsCode()
	{
		Assert.AreEqual(
			IconHelper.ExitInvalidArguments,
			IconHelper.ExitCodeForParseErrors([ErrorType.MissingRequiredOptionError]));
		Assert.AreEqual(
			IconHelper.ExitInvalidArguments,
			IconHelper.ExitCodeForParseErrors([ErrorType.UnknownOptionError]));
	}

	[TestMethod]
	public void ARealErrorAlongsideAHelpRequestStillFails()
	{
		Assert.AreEqual(
			IconHelper.ExitInvalidArguments,
			IconHelper.ExitCodeForParseErrors([ErrorType.HelpRequestedError, ErrorType.UnknownOptionError]));
	}

	[TestMethod]
	public void ReportsNoFailuresWhenEveryFileSucceeds()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Combine(input, "icon.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(1, result.Written);
		Assert.AreEqual(0, result.Failed);
	}

	[TestMethod]
	public void AFullyTransparentFileDoesNotStopTheBatch()
	{
		// Regression test. A blank image used to throw ArgumentOutOfRangeException, which is not one
		// of the decode exception types the per-file catch used to handle, so a single unusable
		// file took down the whole run and every icon queued behind it was lost.
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		// Named so that the blank file is enumerated first.
		TestImages.SavePng(TestImages.Blank(64, 64), Path.Join(input, "a-blank.png"));

		WritePng(Path.Combine(input, "z-good.png"), 64);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(2, result.Written, "Both the blank file and the valid icon should be written.");
		Assert.IsTrue(
			File.Exists(Path.Combine(output, "z-good.png")),
			"The valid icon queued behind the blank one should still be written.");

		ImagePixels blankOutput = ImageDecoder.Load(Path.Join(output, "a-blank.png"));
		Assert.AreEqual(32, blankOutput.Width, "The blank output is clamped to the requested size.");
		Assert.AreEqual(32, blankOutput.Height);
	}

	[TestMethod]
	public void ReturnsZeroForAnEmptyInputDirectory()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(0, result.Written);
	}

	[TestMethod]
	public void CountsEveryFileItWrites()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		for (int i = 0; i < 4; i++)
		{
			WritePng(Path.Combine(input, $"icon{i}.png"), 64);
		}

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(4, result.Written);
		Assert.AreEqual(4, Directory.GetFiles(output).Length);
	}

	[TestMethod]
	public void WritesEightBitRgbaPngFiles()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Combine(input, "icon.png"), 64);

		IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		// IHDR is always the first chunk: 8 signature bytes, 4 length, 4 type, then width (4) and
		// height (4), which puts the bit depth at offset 24 and the colour type at 25.
		byte[] written = File.ReadAllBytes(Path.Join(output, "icon.png"));

		Assert.AreEqual((byte)8, written[24], "The bit depth should be 8.");
		Assert.AreEqual((byte)6, written[25], "The colour type should be 6, RGB with alpha.");
	}

	[TestMethod]
	public void SmallArtworkWithValidatedPaddingDoesNotFailTheBatch()
	{
		// The whole failure scenario end to end, at the layer where it actually cost the user
		// something. `--size 100 --padding 45` passes Validate, but WritePng's artwork covers only
		// the middle half of its canvas, so a 160 pixel file trims to 80 and the padding did not fit
		// the effective canvas. Resize threw, the broad per-file catch swallowed it, and the file was
		// counted as failed, taking an otherwise correct run to exit code 2.
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		WritePng(Path.Combine(input, "small.png"), 160);

		Arguments args = ArgumentsFor(input, output);
		args.Size = 100;
		args.Padding = 45;

		Assert.IsTrue(args.Validate(out _), "Precondition: these are the documented, valid arguments.");

		BatchResult result = IconHelper.ProcessDirectory(args, NamedColors.White);

		Assert.AreEqual(0, result.Failed, "Arguments that validate must not fail a file.");
		Assert.AreEqual(1, result.Written);
		Assert.AreEqual(IconHelper.ExitSuccess, IconHelper.ExitCodeFor(result));
	}

	[TestMethod]
	public void ASaveThatFailsPartWayLeavesTheEarlierOutputUntouched()
	{
		using TempDirectory temp = new();
		string output = temp.Combine("icon.png");
		byte[] earlier = [1, 2, 3, 4, 5];
		File.WriteAllBytes(output, earlier);

		Assert.ThrowsExactly<IOException>(() => IconHelper.WriteReplacing(output, stream =>
		{
			stream.Write(new byte[4096]);
			stream.Flush();
			throw new IOException("No space left on device");
		}));

		CollectionAssert.AreEqual(earlier, File.ReadAllBytes(output), "A failed save must not truncate the earlier output.");
		CollectionAssert.AreEqual(new[] { output }, Directory.GetFiles(temp.FullPath), "A failed save must leave no partial or temporary file behind.");
	}

	[TestMethod]
	public void ASaveThatFailsPartWayLeavesNothingWhenThereWasNoEarlierOutput()
	{
		using TempDirectory temp = new();
		string output = temp.Combine("icon.png");

		Assert.ThrowsExactly<IOException>(() => IconHelper.WriteReplacing(output, stream =>
		{
			stream.Write(new byte[4096]);
			throw new IOException("No space left on device");
		}));

		Assert.IsEmpty(Directory.GetFiles(temp.FullPath), "A failed save must leave no partial file under the output name.");
	}

	[TestMethod]
	public void ARerunReplacesTheEarlierOutputAndLeavesNoTemporaryFiles()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		string output = temp.Combine("out");
		Directory.CreateDirectory(input);
		Directory.CreateDirectory(output);
		WritePng(Path.Join(input, "icon.png"), 64);
		File.WriteAllBytes(Path.Join(output, "icon.png"), [1, 2, 3]);

		BatchResult result = IconHelper.ProcessDirectory(ArgumentsFor(input, output), NamedColors.White);

		Assert.AreEqual(1, result.Written);
		CollectionAssert.AreEqual(new[] { Path.Join(output, "icon.png") }, Directory.GetFiles(output));
		ImagePixels written = ImageDecoder.Load(Path.Join(output, "icon.png"));
		Assert.AreEqual(32, written.Width);
	}
}
