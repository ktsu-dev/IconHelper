// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.IconHelper.Test;

using System;
using System.Globalization;
using System.IO;

using ktsu.Imaging;

using Color = ktsu.Semantics.Color.Color;

/// <summary>
/// A scratch directory that deletes itself when the test finishes.
/// </summary>
internal sealed class TempDirectory : IDisposable
{
	internal string FullPath { get; }

	internal TempDirectory()
	{
		FullPath = Path.Combine(Path.GetTempPath(), "ktsu.IconHelper.Test", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(FullPath);
	}

	internal string Combine(string relativePath) => Path.Combine(FullPath, relativePath);

	/// <summary>
	/// Skips the test unless this directory's file system tells names that differ only in case apart,
	/// for tests that need two such files side by side.
	/// </summary>
	internal void RequireCaseSensitive()
	{
		string probe = Combine("case-probe");
		File.WriteAllText(probe, string.Empty);
		bool insensitive = File.Exists(Combine("CASE-PROBE"));
		File.Delete(probe);
		if (insensitive)
		{
			Assert.Inconclusive("The temp directory is on a case-insensitive file system.");
		}
	}

	/// <summary>Returns a path inside this directory without creating the directory itself.</summary>
	internal string UncreatedSubdirectory(string name) => Path.Combine(FullPath, name);

	public void Dispose()
	{
		try
		{
			Directory.Delete(FullPath, recursive: true);
		}
		catch (IOException)
		{
			// A cleanup failure must never mask the assertion result of a test.
		}
		catch (UnauthorizedAccessException)
		{
			// As above.
		}
	}
}

/// <summary>One RGBA8 pixel, so tests can compare and describe pixels as values.</summary>
internal readonly record struct Rgba(byte R, byte G, byte B, byte A);

internal static class TestImages
{
	internal static readonly Rgba Transparent = new(0, 0, 0, 0);

	/// <summary>Creates a fully transparent canvas.</summary>
	internal static ImagePixels Blank(int width, int height) => new(width, height);

	/// <summary>Reads one pixel.</summary>
	internal static Rgba At(this ImagePixels image, int x, int y)
	{
		(byte r, byte g, byte b, byte a) = image.GetPixel(x, y);
		return new Rgba(r, g, b, a);
	}

	/// <summary>Draws an axis-aligned filled rectangle, overwriting whatever is underneath.</summary>
	internal static void FillRect(ImagePixels image, int x, int y, int width, int height, Rgba colour)
	{
		for (int row = y; row < y + height; row++)
		{
			for (int column = x; column < x + width; column++)
			{
				image.SetPixel(column, row, colour.R, colour.G, colour.B, colour.A);
			}
		}
	}

	/// <summary>Writes an image as a PNG.</summary>
	internal static void SavePng(ImagePixels image, string path) => PngEncoder.Save(image, path);

	/// <summary>
	/// Writes an image as a 32-bit bottom-up <c>BI_RGB</c> BMP. ktsu.Imaging decodes BMP but has no
	/// encoder for it, and the tests need a second input format that is not PNG.
	/// </summary>
	internal static void SaveBmp(ImagePixels image, string path)
	{
		const int headerSize = 14 + 40;
		int imageSize = image.Width * image.Height * 4;
		using FileStream stream = File.Create(path);
		using BinaryWriter writer = new(stream);
		writer.Write((byte)'B');
		writer.Write((byte)'M');
		writer.Write(headerSize + imageSize);
		writer.Write(0);
		writer.Write(headerSize);
		writer.Write(40);
		writer.Write(image.Width);
		writer.Write(image.Height);
		writer.Write((short)1);
		writer.Write((short)32);
		writer.Write(0);
		writer.Write(imageSize);
		writer.Write(2835);
		writer.Write(2835);
		writer.Write(0);
		writer.Write(0);
		for (int y = image.Height - 1; y >= 0; y--)
		{
			for (int x = 0; x < image.Width; x++)
			{
				Rgba pixel = image.At(x, y);
				writer.Write(pixel.B);
				writer.Write(pixel.G);
				writer.Write(pixel.R);
				writer.Write(pixel.A);
			}
		}
	}

	/// <summary>
	/// Writes an image as an uncompressed 32-bit top-down TGA, for the same reason as
	/// <see cref="SaveBmp"/>.
	/// </summary>
	internal static void SaveTga(ImagePixels image, string path)
	{
		using FileStream stream = File.Create(path);
		using BinaryWriter writer = new(stream);
		writer.Write((byte)0);
		writer.Write((byte)0);
		writer.Write((byte)2);
		writer.Write(new byte[5]);
		writer.Write((short)0);
		writer.Write((short)0);
		writer.Write((short)image.Width);
		writer.Write((short)image.Height);
		writer.Write((byte)32);
		writer.Write((byte)(0x20 | 8));
		for (int y = 0; y < image.Height; y++)
		{
			for (int x = 0; x < image.Width; x++)
			{
				Rgba pixel = image.At(x, y);
				writer.Write(pixel.B);
				writer.Write(pixel.G);
				writer.Write(pixel.R);
				writer.Write(pixel.A);
			}
		}
	}

	/// <summary>
	/// Parses a colour through the same parser the tool uses, so the gold master exercises the real
	/// path rather than a test-local reimplementation of it.
	/// </summary>
	internal static Color ParseColor(string value)
	{
		Assert.IsTrue(ColorParser.TryParse(value, out Color color), $"The test asked for an unparseable color: '{value}'.");
		return color;
	}

	/// <summary>Finds the brightest opaque pixel, measured by the sum of its colour channels.</summary>
	internal static Rgba BrightestOpaquePixel(ImagePixels image)
	{
		Rgba brightest = Transparent;
		int best = -1;
		for (int y = 0; y < image.Height; y++)
		{
			for (int x = 0; x < image.Width; x++)
			{
				Rgba pixel = image.At(x, y);
				if (pixel.A == 0)
				{
					continue;
				}

				int score = pixel.R + pixel.G + pixel.B;
				if (score > best)
				{
					best = score;
					brightest = pixel;
				}
			}
		}

		return brightest;
	}
}

internal static class ImageAssert
{
	/// <summary>
	/// Asserts two images are identical in size and in every RGBA channel of every pixel.
	/// Reports the first few differing pixels so a gold master failure is diagnosable.
	/// </summary>
	internal static void PixelsAreEqual(ImagePixels expected, ImagePixels actual, string context)
	{
		Assert.AreEqual(expected.Width, actual.Width, $"{context}: image width differs.");
		Assert.AreEqual(expected.Height, actual.Height, $"{context}: image height differs.");

		int differences = 0;
		System.Text.StringBuilder samples = new();
		for (int y = 0; y < expected.Height; y++)
		{
			for (int x = 0; x < expected.Width; x++)
			{
				Rgba want = expected.At(x, y);
				Rgba got = actual.At(x, y);
				if (want.Equals(got))
				{
					continue;
				}

				differences++;
				if (differences <= 5)
				{
					samples.Append(CultureInfo.InvariantCulture, $"\n\t({x},{y}) expected rgba({want.R},{want.G},{want.B},{want.A}) but was rgba({got.R},{got.G},{got.B},{got.A})");
				}
			}
		}

		Assert.AreEqual(0, differences, $"{context}: {differences} pixel(s) differ from the gold master.{samples}");
	}
}
