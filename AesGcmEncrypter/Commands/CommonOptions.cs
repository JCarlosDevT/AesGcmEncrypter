using System.CommandLine;
using AesGcmEncrypter.Validation;

namespace AesGcmEncrypter.Commands;

internal static class CommonOptions {
    internal static Option<string> CreateKeyOption() {
        Option<string> option = new("--key", "-k") {
            Description = "Base64 encryption key.",
            Required = true
        };
        option.Validators.Add(InputValidators.Base64Key);

        return option;
    }

    internal static Option<string> CreateOutputOption() {
        Option<string> option = new("--output", "-o") {
            Description = "Output path (.txt or .json). If omitted, the result is printed to the terminal."
        };
        option.Validators.Add(InputValidators.OutputExtension);

        return option;
    }
}