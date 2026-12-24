// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper;

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using CommandLine;

using ktsu.Semantics.Paths;

#pragma warning disable CA1812 // Avoid uninstantiated internal classes - this class is instantiated by the CommandLineParser
internal sealed class Arguments
{
	[Option('i', "input", Required = true, HelpText = "The path to the directory containing the input files.")]
	public string InputPath { get; set; } = string.Empty;
	[Option('o', "output", Required = true, HelpText = "The path to the directory where you want the modified files to be written.")]
	public string OutputPath { get; set; } = string.Empty;

	[Option('c', "color", Required = false, HelpText = "The color to use for the icon, as a hex value or a known color name. Defaults to #FFFFFF.")]
	public string Color { get; set; } = "#FFFFFF";

	[Option('s', "size", Required = false, HelpText = "The maximum size of the icon. Defaults to 128.")]
	public int Size { get; set; } = 128;

	[Option('p', "padding", Required = false, HelpText = "The number of pixels per side to pad the output image. Must be less than half the size, leaving at least one pixel of content, and is clamped further on artwork that downscales to less than size. Will not change the output size. Defaults to 0.")]
	public int Padding { get; set; } = 0;

	/// <summary>
	/// Every token that no option binds. CommandLineParser drops such tokens without an error, so an
	/// unquoted path with a space (<c>-o my icons</c>) would write to <c>./my</c> and exit 0.
	/// Binding them here lets <see cref="Validate"/> reject them instead.
	/// </summary>
	[Value(0, Hidden = true)]
	public IEnumerable<string> Unbound { get; set; } = [];

	internal bool Validate(out Collection<string> errors)
	{
		errors = [];

		string[] unbound = [.. Unbound];
		if (unbound.Length > 0)
		{
			errors.Add($"Unexpected argument(s): {string.Join(' ', unbound)}. Quote paths that contain spaces.");
		}

		if (Size <= 0)
		{
			errors.Add("Size must be greater than zero.");
		}

		// The upper bound alone was not a bound. A negative padding sails past it -- -5 >= 64 is
		// false -- and then EffectivePadding hands it back unchanged, so the content is resized to
		// finalSize - padding * 2, which is larger than the canvas. ImageSharp's Pad never shrinks
		// an image, so the output comes out bigger than the documented min(squareSize, size),
		// quietly and with exit code 0. Reporting it here rather than clamping it downstream keeps
		// the documented invariant -- padding insets content, it never changes the canvas -- true
		// by construction.
		//
		// Reported on its own, because "less than half the size" is not the complaint about a
		// negative number, and half of an invalid size is not a bound worth quoting either.
		if (Padding < 0)
		{
			errors.Add("Padding must not be negative.");
		}
		// Doubled rather than halved: Size / 2 rounds an odd size down, which rejected padding the
		// pipeline handles (--size 3 --padding 1) and even the default 0 at --size 1. This is the
		// bound EffectivePadding clamps to, (size - 1) / 2, so at least one pixel of content is left.
		// Widened to long so a padding above int.MaxValue / 2 cannot wrap negative and pass.
		else if (Size > 0 && (long)Padding * 2 >= Size)
		{
			errors.Add("Padding must be less than half the size of the image.");
		}

		bool inputResolved = TryResolveInput(out AbsoluteDirectoryPath? input, out string? inputError);
		if (!inputResolved)
		{
			errors.Add(inputError!);
		}

		bool outputResolved = TryResolveOutput(out AbsoluteDirectoryPath? output, out string? outputError);
		if (!outputResolved)
		{
			errors.Add(outputError!);
		}

		// Every output is a .png named after its input, so writing into the input directory replaces
		// any .png source with its own recoloured mask, and the original artwork is gone.
		if (inputResolved && outputResolved && IsSameDirectory(input!, output!))
		{
			errors.Add($"--output must not be the --input directory, or the source icons are overwritten: {(string)output!}");
		}

		if (ColorParser.IsFullyTransparent(Color))
		{
			errors.Add($"'{Color}' is fully transparent. The output alpha is the icon's coverage, so the color's own alpha is ignored and a transparent color would paint the icon opaque in its RGB instead. Give an opaque color.");
		}
		else if (!ColorParser.TryParse(Color, out _))
		{
			errors.Add($"'{Color}' is not a color. Use a hex value such as #RRGGBB, #RGB or #RRGGBBAA, or one of: {ColorParser.KnownNames}.");
		}

		return errors.Count == 0;
	}

	/// <summary>
	/// How file and directory names usually compare on this platform: Windows and macOS file systems
	/// are case insensitive by default. This is only a guess, since case sensitivity belongs to the
	/// file system rather than the OS (WSL's <c>/mnt/c</c>, an exFAT USB drive, a case-sensitive APFS
	/// volume), so it is used only when the file system itself cannot be asked.
	/// </summary>
	internal static StringComparison PathComparison { get; } =
		OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

	/// <summary>
	/// Whether the two paths name the same directory. Where it can, the file system decides: a file
	/// created in <paramref name="output"/> is looked for in <paramref name="input"/>, which sees
	/// through every second spelling of one folder at once, whether a symlink, a junction, a bind
	/// mount or a case alias on a case-insensitive volume. When that cannot run, for example because
	/// the output folder does not exist or is read-only, the paths are compared as text, with every
	/// link along them followed to its final target.
	/// </summary>
	private static bool IsSameDirectory(AbsoluteDirectoryPath input, AbsoluteDirectoryPath output) =>
		SharesFilesWith(input, output) ?? (
			string.Equals(
				Path.TrimEndingDirectorySeparator((string)input),
				Path.TrimEndingDirectorySeparator((string)output),
				PathComparison)
			|| string.Equals(ResolveLinks(input), ResolveLinks(output), PathComparison));

	/// <summary>
	/// Creates a dot-named file in <paramref name="output"/> and reports whether it appears under the
	/// same name in <paramref name="input"/>. Returns <see langword="null"/> when the probe cannot be
	/// made: the output folder does not exist yet or does not take a new file.
	/// </summary>
	internal static bool? SharesFilesWith(string input, string output)
	{
		if (!Directory.Exists(output))
		{
			return null;
		}

		string probeName = $".iconhelper-same-folder-probe-{Guid.NewGuid():N}";
		try
		{
			using FileStream probe = new(Path.Join(output, probeName), FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
			return File.Exists(Path.Join(input, probeName));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>
	/// The deepest the link chain is followed before giving up, matching Linux's limit on nested links.
	/// </summary>
	private const int MaxLinkDepth = 40;

	/// <summary>
	/// Rebuilds <paramref name="path"/> one segment at a time, replacing each segment that is a link
	/// with the final target of that link. Segments that do not exist yet are kept as written, since
	/// they cannot be links. A path that cannot be resolved, such as one with a link loop or an
	/// unreadable segment, is returned as written, which leaves only the text comparison to rely on.
	/// </summary>
	private static string ResolveLinks(string path, int depth = 0)
	{
		string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
		if (depth >= MaxLinkDepth)
		{
			return full;
		}

		try
		{
			string root = Path.GetPathRoot(full) ?? string.Empty;
			string resolved = root;
			string[] segments = full[root.Length..].Split(
				[Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
				StringSplitOptions.RemoveEmptyEntries);

			foreach (string segment in segments)
			{
				resolved = Path.Join(resolved, segment);
				DirectoryInfo info = new(resolved);
				if (info.LinkTarget is not null && info.ResolveLinkTarget(returnFinalTarget: true) is FileSystemInfo target)
				{
					// The target's own ancestors may be links too, so resolve it in turn.
					resolved = ResolveLinks(target.FullName, depth + 1);
				}
			}

			return Path.TrimEndingDirectorySeparator(resolved);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return full;
		}
	}

	/// <summary>
	/// Resolves <see cref="InputPath"/> to an absolute directory that must already exist.
	/// </summary>
	internal bool TryResolveInput(
		[NotNullWhen(true)] out AbsoluteDirectoryPath? directory,
		[NotNullWhen(false)] out string? error)
	{
		if (!TryResolveDirectory(InputPath, "--input", out directory, out error))
		{
			return false;
		}

		string raw = directory;
		if (File.Exists(raw))
		{
			error = $"--input is a file, not a directory: {raw}";
			directory = null;
			return false;
		}

		if (!Directory.Exists(raw))
		{
			error = $"--input directory does not exist: {raw}";
			directory = null;
			return false;
		}

		return true;
	}

	/// <summary>
	/// Resolves <see cref="OutputPath"/> to an absolute directory. It need not exist yet, because it
	/// is created on demand, but it must not already be a file.
	/// </summary>
	internal bool TryResolveOutput(
		[NotNullWhen(true)] out AbsoluteDirectoryPath? directory,
		[NotNullWhen(false)] out string? error)
	{
		if (!TryResolveDirectory(OutputPath, "--output", out directory, out error))
		{
			return false;
		}

		string raw = directory;
		if (File.Exists(raw))
		{
			error = $"--output is a file, not a directory: {raw}";
			directory = null;
			return false;
		}

		return true;
	}

	/// <summary>
	/// Turns a raw command line value into an <see cref="AbsoluteDirectoryPath"/>. Relative values are
	/// resolved against the working directory first, because the semantic type only accepts absolute
	/// paths, and it is the semantic type that rejects the malformed ones.
	/// </summary>
	private static bool TryResolveDirectory(
		string value,
		string option,
		[NotNullWhen(true)] out AbsoluteDirectoryPath? directory,
		[NotNullWhen(false)] out string? error)
	{
		directory = null;
		error = null;

		if (string.IsNullOrWhiteSpace(value))
		{
			error = $"{option} is required.";
			return false;
		}

		try
		{
			directory = AbsoluteDirectoryPath.Create<AbsoluteDirectoryPath>(Path.GetFullPath(value));
			return true;
		}
		catch (ArgumentException e)
		{
			error = $"{option} is not a usable directory path: {e.Message}";
			return false;
		}
		catch (NotSupportedException e)
		{
			error = $"{option} is not a usable directory path: {e.Message}";
			return false;
		}
		catch (IOException e)
		{
			// Path.GetFullPath throws PathTooLongException, which derives from IOException.
			error = $"{option} is not a usable directory path: {e.Message}";
			return false;
		}
	}
}
