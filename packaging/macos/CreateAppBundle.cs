// Turns the output of 'dotnet publish' into a macOS app bundle. This is run automatically when publishing for macOS (see DigitalLogicSimEvoMod.csproj).
// Usage: dotnet run CreateAppBundle.cs -- <publish folder> <version> <runtime identifier>

#:property Nullable=disable

using System.Buffers.Binary;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.CompilerServices;

const string AppName = "Digital-Logic-Sim-Evo-Mod";
const UnixFileMode ExecutableMode = (UnixFileMode)0b111_101_101; // rwxr-xr-x
const UnixFileMode RegularMode = (UnixFileMode)0b110_100_100; // rw-r--r--

if (args.Length != 3)
{
	Console.Error.WriteLine("Usage: CreateAppBundle <publish folder> <version> <runtime identifier>");
	return 1;
}

string publishPath = Path.GetFullPath(args[0]);
string version = args[1];
string archivePath = Path.Combine(publishPath, $"{AppName}-{version}-{args[2]}.tar.gz");
string bundlePath = Path.Combine(publishPath, AppName + ".app");
string contentsPath = Path.Combine(bundlePath, "Contents");
string executablePath = Path.Combine(contentsPath, "MacOS", AppName);
string resourcesPath = Path.Combine(contentsPath, "Resources");
string sourcePath = Path.GetDirectoryName(GetScriptPath());

if (Directory.Exists(bundlePath)) Directory.Delete(bundlePath, true);
Directory.CreateDirectory(Path.GetDirectoryName(executablePath));
Directory.CreateDirectory(resourcesPath);

// ---- Create bundle ----
File.Move(Path.Combine(publishPath, AppName), executablePath);

// MonoGame looks for these next to the executable
foreach (string library in Directory.GetFiles(publishPath, "*.dylib"))
{
	File.Move(library, Path.Combine(contentsPath, "MacOS", Path.GetFileName(library)));
}

Directory.Move(Path.Combine(publishPath, "Licenses"), Path.Combine(resourcesPath, "Licenses"));
File.Copy(Path.Combine(sourcePath, "..", "..", "LICENSE"), Path.Combine(resourcesPath, "Licenses", "LICENSE.txt"));
File.Copy(Path.Combine(sourcePath, "Icon.icns"), Path.Combine(resourcesPath, "Icon.icns"));
File.WriteAllText(Path.Combine(contentsPath, "Info.plist"), File.ReadAllText(Path.Combine(sourcePath, "Info.plist")).Replace("$(Version)", version));

// ---- Sign ----
// Apple Silicon only runs signed code. The .NET SDK has already signed the executable (ad-hoc), and the libraries come signed as well,
// so this isn't needed to be able to run the app. However, only a Mac can sign the bundle as a whole.
if (OperatingSystem.IsMacOS())
{
	File.SetUnixFileMode(executablePath, ExecutableMode);
	using Process codesign = Process.Start("codesign", ["--force", "--deep", "--sign", "-", bundlePath]);
	codesign.WaitForExit();
	if (codesign.ExitCode != 0) return codesign.ExitCode;
}

// ---- Create archive ----
// Windows can't store the permission to execute a file, so it would be lost if the .app folder were copied to a Mac directly.
using (FileStream file = File.Create(archivePath))
using (GZipStream gzip = new(file, CompressionLevel.Optimal))
using (TarWriter tar = new(gzip, TarEntryFormat.Pax))
{
	AddDirectory(tar, bundlePath);
}

Console.WriteLine("Created " + bundlePath);
Console.WriteLine("Created " + archivePath);
return 0;

void AddDirectory(TarWriter tar, string directory)
{
	tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, GetEntryName(directory) + "/") { Mode = ExecutableMode });

	foreach (string path in Directory.GetFiles(directory).Order(StringComparer.Ordinal))
	{
		using FileStream data = File.OpenRead(path);
		tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, GetEntryName(path))
		{
			Mode = IsMachO(data) ? ExecutableMode : RegularMode,
			ModificationTime = File.GetLastWriteTimeUtc(path),
			DataStream = data,
		});
	}

	foreach (string path in Directory.GetDirectories(directory).Order(StringComparer.Ordinal))
	{
		AddDirectory(tar, path);
	}
}

string GetEntryName(string path) => Path.GetRelativePath(publishPath, path).Replace('\\', '/');

// Check if file is an executable or library (for either a single, or multiple architectures)
static bool IsMachO(FileStream file)
{
	Span<byte> magic = stackalloc byte[4];
	int numRead = file.ReadAtLeast(magic, magic.Length, throwOnEndOfStream: false);
	file.Position = 0;
	return numRead == magic.Length && BinaryPrimitives.ReadUInt32BigEndian(magic) is 0xCFFAEDFE or 0xCAFEBABE;
}

static string GetScriptPath([CallerFilePath] string path = null) => path;
