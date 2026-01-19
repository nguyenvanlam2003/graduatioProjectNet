using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Helper.Einvoices;
public static class EncryptionAseBkav
{
    public static string Encrypt(string input, string token)
    {
        // 1. Split token thành key và iv
        string[] tokenSplits = token.Split(':');

        // 2. GZIP compress

        byte[] compressedBytes;
        using (var uncompressedStream = new MemoryStream(Encoding.UTF8.GetBytes(input)))
        using (var compressedStream = new MemoryStream())
        {
            using (var zipStream = new GZipStream(compressedStream, CompressionMode.Compress))
            {
                uncompressedStream.CopyTo(zipStream);
            }
            compressedBytes = compressedStream.ToArray();
        }

        // 3. AES-256 encryption

        byte[] key = Convert.FromBase64String(tokenSplits[0]);
        byte[] iv = Convert.FromBase64String(tokenSplits[1]);


        // 5. AES Encrypt
        byte[] encryptedBytes;
        using (Aes aesAlg = Aes.Create())
        {
            aesAlg.Key = key;
            aesAlg.IV = iv;
            aesAlg.Mode = CipherMode.CBC;
            aesAlg.Padding = PaddingMode.PKCS7;

            ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);
            using (MemoryStream msEncrypt = new MemoryStream())
            using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
            {
                csEncrypt.Write(compressedBytes, 0, compressedBytes.Length);
                csEncrypt.FlushFinalBlock();
                encryptedBytes = msEncrypt.ToArray();
            }
        }

        // 4. Convert to Base64
        string finalBase64 = Convert.ToBase64String(encryptedBytes);
        return finalBase64;
    }
}
