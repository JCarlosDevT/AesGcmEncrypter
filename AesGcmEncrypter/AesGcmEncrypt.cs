using System.Security.Cryptography;
using System.Text;
using AesGcmEncrypter.Interfaces;

namespace AesGcmEncrypter;

public class AesGcmEncrypt : IAesGcmEncrypt
{
    private const int KEY_SIZE = 32;
        private const int IV_LENGTH = 12;
        private const int TAG_LENGTH = 16;

        public string GenerateKey() {
            byte[] key = RandomNumberGenerator.GetBytes(KEY_SIZE);
            return Convert.ToBase64String(key);
        }
        
        private byte[] BuildKey(string base64Key) {
            byte[] key = Convert.FromBase64String(base64Key);
            if (key.Length != KEY_SIZE) {
                throw new ArgumentException("The key must be 32 bytes for AES-256-GCM.", nameof(base64Key));
            }

            return key;
        }

        public String Encrypt(string plainText, string base64Key) {
            byte[] key = BuildKey(base64Key);
            byte[] iv = RandomNumberGenerator.GetBytes(IV_LENGTH);

            byte[] plaintextBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] cipherText = new byte[plaintextBytes.Length];
            byte[] tag = new byte[TAG_LENGTH];

            using var aes = new AesGcm(key, TAG_LENGTH);
            aes.Encrypt(iv, plaintextBytes, cipherText, tag);
            byte[] result = new byte[IV_LENGTH + TAG_LENGTH + cipherText.Length];

            Buffer.BlockCopy(iv, 0, result, 0, IV_LENGTH);
            Buffer.BlockCopy(tag, 0, result, IV_LENGTH, TAG_LENGTH);
            Buffer.BlockCopy(cipherText, 0, result, IV_LENGTH + TAG_LENGTH, cipherText.Length);

            return Convert.ToBase64String(result);
        }

        public String Decrypt(string encryptedText, string base64Key)
        {
            byte[] key = BuildKey(base64Key);
            byte[] encryptedBytes = Convert.FromBase64String(encryptedText);

            byte[] iv = new byte[IV_LENGTH];
            byte[] tag = new byte[TAG_LENGTH];
            byte[] cipherText = new byte[encryptedBytes.Length - IV_LENGTH - TAG_LENGTH];

            Buffer.BlockCopy(encryptedBytes, 0, iv, 0, IV_LENGTH);
            Buffer.BlockCopy(encryptedBytes, IV_LENGTH, tag, 0, TAG_LENGTH);
            Buffer.BlockCopy(encryptedBytes, IV_LENGTH + TAG_LENGTH, cipherText, 0, cipherText.Length);

            byte[] plaintext = new byte[cipherText.Length];
            using var aes = new AesGcm(key, TAG_LENGTH);

            aes.Decrypt(iv, cipherText, tag, plaintext);

            return Encoding.UTF8.GetString(plaintext);
        }
}