using System.CommandLine;
using AesGcmEncrypter.Interfaces;

namespace AesGcmEncrypter.Commands;

internal static class GenerateKeyCommand {
    internal static Command Create(IAesGcmEncrypt crypto) {
        Command command = new("genkey", "Generates a base64 encryption key.");
        command.SetAction(_ => CommandRunner.Run(() => {
            Console.WriteLine(crypto.GenerateKey());
            return 0;
        }));

        return command;
    }
}