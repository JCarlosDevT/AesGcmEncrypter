namespace AesGcmEncrypter.Tests;

internal sealed class TempDirectory : IDisposable {
    internal string Root { get; }

    internal TempDirectory() {
        Root = Path.Combine(Path.GetTempPath(), $"AesGcmEncrypter.Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Root);
    }

    public void Dispose() {
        if (Directory.Exists(Root)) {
            Directory.Delete(Root, recursive: true);
        }
    }
}