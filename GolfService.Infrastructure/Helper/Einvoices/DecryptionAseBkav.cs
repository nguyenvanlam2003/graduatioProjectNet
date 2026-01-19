using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Helper.Einvoices;
public static class DecryptionAseBkav
{
    public static string Decrypt(string input, string token)
    {
        // 1. Split token thành key và iv
        string[] tokenSplits = token.Split(':');


        byte[] encryptedBytes = Convert.FromBase64String(input);

        // 🔓 AES Decryption
        byte[] key = Convert.FromBase64String(tokenSplits[0]);
        byte[] iv = Convert.FromBase64String(tokenSplits[1]);
        byte[] decryptedBytes;

        using (Aes aesAlg = Aes.Create())
        {
            aesAlg.Key = key;
            aesAlg.IV = iv;
            aesAlg.Mode = CipherMode.CBC;
            aesAlg.Padding = PaddingMode.PKCS7;

            ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

            using (MemoryStream msDecrypt = new MemoryStream(encryptedBytes))
            using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
            using (MemoryStream resultStream = new MemoryStream())
            {
                csDecrypt.CopyTo(resultStream);
                decryptedBytes = resultStream.ToArray();
            }
        }

        // 🗜️ GZIP Decompress
        string finalResult;
        using (var compressedStream = new MemoryStream(decryptedBytes))
        using (var zipStream = new GZipStream(compressedStream, CompressionMode.Decompress))
        using (var resultStream = new MemoryStream())
        {
            zipStream.CopyTo(resultStream);
            finalResult = Encoding.UTF8.GetString(resultStream.ToArray());
        }
        return finalResult;

    }
}
