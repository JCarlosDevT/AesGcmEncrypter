using AesGcmEncrypter.IO;

namespace AesGcmEncrypter.Tests;

public class SafeFileWriterTests {
    [Fact]
    public void WriteAllLines_CreatesFileAndOverwritesExistingContent() {
        using TempDirectory tempDirectory = new();
        string path = Path.Combine(tempDirectory.Root, "output.txt");

        SafeFileWriter.WriteAllLines(path, ["first", "second"]);
        Assert.Equal(new[] { "first", "second" }, File.ReadAllLines(path));

        SafeFileWriter.WriteAllLines(path, ["replacement"]);
        Assert.Equal(new[] { "replacement" }, File.ReadAllLines(path));
        Assert.Empty(Directory.GetFiles(tempDirectory.Root, "*.tmp"));
    }

    [Fact]
    public void WriteAllLines_WhenDirectoryIsMissing_ThrowsAndLeavesNoOutput() {
        using TempDirectory tempDirectory = new();
        string missingDirectory = Path.Combine(tempDirectory.Root, "missing");
        string path = Path.Combine(missingDirectory, "output.txt");

        Assert.Throws<DirectoryNotFoundException>(() => SafeFileWriter.WriteAllLines(path, ["content"]));

        Assert.False(Directory.Exists(missingDirectory));
    }
}