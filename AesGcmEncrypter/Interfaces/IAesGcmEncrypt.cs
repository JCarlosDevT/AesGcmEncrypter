namespace AesGcmEncrypter.Interfaces;

public interface IAesGcmEncrypt
{
    public string GenerateKey();
    public string Encrypt(string plainText, string base64Key);
    public string Decrypt(string encryptedText, string base64Key);
}