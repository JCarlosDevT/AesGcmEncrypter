using System.CommandLine.Parsing;
using System.Text.Json;

namespace AesGcmEncrypter.Validation;

internal static class InputValidators {
    private static readonly string[] AllowedPlainExtensions = [".txt", ".json"];

    internal static void PlainFileExtension(ArgumentResult result) {
        string? path = result.Tokens.FirstOrDefault()?.Value;
        if (path is null) {
            return;
        }

        if (!AllowedPlainExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)) {
            result.AddError("The file must have a .txt or .json extension.");
            return;
        }

        if (!File.Exists(path)) {
            result.AddError("The file does not exist.");
        }
    }

    internal static void OutputExtension(OptionResult result) {
        string? path = result.Tokens.FirstOrDefault()?.Value;
        if (path is null) {
            return;
        }

        if (!AllowedPlainExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)) {
            result.AddError("The output file must have a .txt or .json extension.");
        }
    }

    internal static void Base64Key(OptionResult result) {
        string? key = result.Tokens.FirstOrDefault()?.Value;
        if (key is null) {
            return;
        }

        try {
            if (Convert.FromBase64String(key).Length != 32) {
                result.AddError("The key must be a valid base64 string of 32 bytes.");
            }
        }
        catch (FormatException) {
            result.AddError("The key must be a valid base64 string of 32 bytes.");
        }
    }

    internal static void EnsureValidJson(IEnumerable<string> lines) {
        using JsonDocument _ = JsonDocument.Parse(string.Join(Environment.NewLine, lines));
    }
}