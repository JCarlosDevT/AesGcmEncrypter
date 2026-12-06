using System.CommandLine;
using System.Security.Cryptography;
using AesGcmEncrypter.Interfaces;

namespace AesGcmEncrypter.Commands;

internal static class TextCommand {
    internal static Command Create(IAesGcmEncrypt crypto) {
        Command command = new("text", "Encrypts or decrypts one or more texts passed as arguments.");
        command.Subcommands.Add(CreateEncrypt(crypto));
        command.Subcommands.Add(CreateDecrypt(crypto));

        return command;
    }

    private static Command CreateEncrypt(IAesGcmEncrypt crypto) {
        Argument<string[]> textsArgument = new("texts") {
            Description = "One or more texts to encrypt.",
            Arity = ArgumentArity.OneOrMore
        };

        Option<string> keyOption = CommonOptions.CreateKeyOption();
        Command command = new("encrypt", "Encrypts one or more texts.");
        command.Arguments.Add(textsArgument);
        command.Options.Add(keyOption);
        command.SetAction(parseResult => CommandRunner.Run(() => {
            string[] texts = parseResult.GetValue(textsArgument)!;
            string key = parseResult.GetValue(keyOption)!;
            List<string> encryptedTexts = new(texts.Length);

            foreach (string text in texts) {
                encryptedTexts.Add(crypto.Encrypt(text, key));
            }

            PrintLines(encryptedTexts);
            return 0;
        }));

        return command;
    }

    private static Command CreateDecrypt(IAesGcmEncrypt crypto) {
        Argument<string[]> textsArgument = new("texts") {
            Description = "One or more base64 encrypted texts to decrypt.",
            Arity = ArgumentArity.OneOrMore
        };

        Option<string> keyOption = CommonOptions.CreateKeyOption();
        Command command = new("decrypt", "Decrypts one or more encrypted texts.");
        command.Arguments.Add(textsArgument);
        command.Options.Add(keyOption);
        command.SetAction(parseResult => CommandRunner.Run(() => {
            string[] texts = parseResult.GetValue(textsArgument)!;
            string key = parseResult.GetValue(keyOption)!;
            List<string> decryptedTexts = new(texts.Length);

            for (int index = 0; index < texts.Length; index++) {
                try {
                    decryptedTexts.Add(crypto.Decrypt(texts[index], key));
                } 
                catch (Exception exception) when (exception is FormatException or CryptographicException or ArgumentException or OverflowException) {
                    throw new CommandErrorException($"Could not decrypt text {index + 1}. Check the key and the integrity of the text.", exception);
                }
            }

            PrintLines(decryptedTexts);
            return 0;
        }));

        return command;
    }

    private static void PrintLines(IEnumerable<string> lines) {
        foreach (string line in lines) {
            Console.WriteLine(line);
        }
    }
}
