namespace AesGcmEncrypter.IO;

internal static class SafeFileWriter {
    internal static void WriteAllLines(string path, IReadOnlyList<string> lines) {
        string fullPath = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(fullPath)!;
        string temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try {
            File.WriteAllLines(temporaryPath, lines);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally {
            if (File.Exists(temporaryPath)) {
                File.Delete(temporaryPath);
            }
        }
    }
}