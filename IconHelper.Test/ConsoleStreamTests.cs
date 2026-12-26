// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper.Test;

using System;
using System.IO;

using ktsu.Imaging;

/// <summary>
/// Diagnostics go to stderr and progress to stdout, so a script that discards the progress lines
/// still sees why a run exited non-zero. These swap the process-wide console writers, so they must
/// not run alongside other tests.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class ConsoleStreamTests
{
	private static Arguments ArgumentsFor(string input, string output) => new()
	{
		InputPath = input,
		OutputPath = output,
		Size = 32,
		Padding = 0,
	};

	private static (int ExitCode, string Out, string Error) Capture(Arguments args)
	{
		TextWriter originalOut = Console.Out;
		TextWriter originalError = Console.Error;
		using StringWriter output = new();
		using StringWriter error = new();
		try
		{
			Console.SetOut(output);
			Console.SetError(error);
			int exitCode = IconHelper.Execute(args);
			return (exitCode, output.ToString(), error.ToString());
		}
		finally
		{
			Console.SetOut(originalOut);
			Console.SetError(originalError);
		}
	}

	private static (int ExitCode, string Out, string Error) CaptureMain(params string[] args)
	{
		TextWriter originalOut = Console.Out;
		TextWriter originalError = Console.Error;
		using StringWriter output = new();
		using StringWriter error = new();
		try
		{
			Console.SetOut(output);
			Console.SetError(error);
			int exitCode = IconHelper.Run(args);
			return (exitCode, output.ToString(), error.ToString());
		}
		finally
		{
			Console.SetOut(originalOut);
			Console.SetError(originalError);
		}
	}

	[TestMethod]
	public void HelpIsWrittenToStandardOutput()
	{
		(int exitCode, string output, string error) = CaptureMain("--help");

		// `iconhelper --help | less` must have something to page through.
		Assert.AreEqual(IconHelper.ExitSuccess, exitCode);
		Assert.Contains("--output", output);
		Assert.Contains("--padding", output);
		Assert.AreEqual(string.Empty, error);
	}

	[TestMethod]
	public void VersionIsWrittenToStandardOutput()
	{
		(int exitCode, string output, string error) = CaptureMain("--version");

		// `$(iconhelper --version)` is how a CI step logs the installed tool version.
		Assert.AreEqual(IconHelper.ExitSuccess, exitCode);
		Assert.IsFalse(string.IsNullOrWhiteSpace(output), "--version printed nothing to stdout.");
		Assert.DoesNotContain("--output", output, "--version printed the help text.");
		Assert.AreEqual(string.Empty, error);
	}

	[TestMethod]
	public void AParseErrorAndItsHelpAreWrittenToStandardError()
	{
		using TempDirectory temp = new();

		// --output is required, so this is a usage error, not a request for help.
		(int exitCode, string output, string error) = CaptureMain("--input", temp.FullPath);

		Assert.AreEqual(IconHelper.ExitInvalidArguments, exitCode);
		Assert.Contains("output", error);
		Assert.Contains("--padding", error);
		Assert.AreEqual(string.Empty, output);
	}

	[TestMethod]
	public void InvalidInputIsReportedOnStandardError()
	{
		using TempDirectory temp = new();

		(int exitCode, string output, string error) = Capture(ArgumentsFor(temp.UncreatedSubdirectory("missing"), temp.Combine("out")));

		Assert.AreEqual(IconHelper.ExitInvalidArguments, exitCode);
		Assert.Contains("Argument validation failed", error);
		Assert.DoesNotContain("Argument validation failed", output);
	}

	[TestMethod]
	public void UnusableOutputFolderIsReportedOnStandardError()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		File.WriteAllText(Path.Join(input, "blocker"), "not a folder");

		// The output folder sits under a file, so it cannot be created once the batch starts.
		(int exitCode, string output, string error) = Capture(ArgumentsFor(input, Path.Join(input, "blocker", "out")));

		Assert.AreEqual(IconHelper.ExitInvalidArguments, exitCode);
		Assert.Contains("Argument validation failed", error);
		Assert.DoesNotContain("Argument validation failed", output);
	}

	[TestMethod]
	public void AnInputWithNothingToProcessIsReportedOnStandardError()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("icons");
		Directory.CreateDirectory(Path.Join(input, "ui"));
		ImagePixels image = TestImages.Blank(64, 64);
		TestImages.FillRect(image, 16, 16, 32, 32, new Rgba(255, 255, 255, 255));
		TestImages.SavePng(image, Path.Join(input, "ui", "save.png"));

		// The only image sits in a subfolder, which is not read, so the run exits 1. A script that
		// discards stdout must still see why.
		(int exitCode, string output, string error) = Capture(ArgumentsFor(input, temp.Combine("out")));

		Assert.AreEqual(IconHelper.ExitInvalidArguments, exitCode);
		Assert.Contains("no files to process", error);
		Assert.Contains("Skipped subfolders: ui.", error);
		Assert.AreEqual(string.Empty, output);
	}

	[TestMethod]
	public void FileFailuresAreReportedOnStandardErrorAndProgressOnStandardOutput()
	{
		using TempDirectory temp = new();
		string input = temp.Combine("in");
		Directory.CreateDirectory(input);
		File.WriteAllText(Path.Join(input, "broken.png"), "x");
		ImagePixels image = TestImages.Blank(64, 64);
		TestImages.FillRect(image, 16, 16, 32, 32, new Rgba(255, 255, 255, 255));
		TestImages.SavePng(image, Path.Join(input, "save.png"));
		TestImages.SaveBmp(image, Path.Join(input, "save.bmp"));

		(int exitCode, string output, string error) = Capture(ArgumentsFor(input, temp.Combine("out")));

		Assert.AreEqual(IconHelper.ExitSomeFilesFailed, exitCode);
		Assert.Contains("Failed to process", error);
		Assert.Contains("broken.png", error);
		Assert.Contains("was already written from", error);
		Assert.DoesNotContain("Failed to process", output);
		Assert.Contains("Processing", output);
		Assert.Contains("Done.", output);
		Assert.DoesNotContain("Processing", error);
		Assert.DoesNotContain("Done.", error);
	}
}
