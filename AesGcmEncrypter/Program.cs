using System.CommandLine;
using AesGcmEncrypter;
using AesGcmEncrypter.Commands;
using AesGcmEncrypter.Interfaces;

IAesGcmEncrypt crypto = new AesGcmEncrypt();
RootCommand root = new("Tool to encrypt and decrypt files and texts.");
root.Subcommands.Add(GenerateKeyCommand.Create(crypto));
root.Subcommands.Add(EncryptFileCommand.Create(crypto));
root.Subcommands.Add(DecryptFileCommand.Create(crypto));
root.Subcommands.Add(TextCommand.Create(crypto));

return root.Parse(args).Invoke();
