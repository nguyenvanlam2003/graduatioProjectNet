using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Helper.Common
{
    public static class CodeGenerator
    {
        private static readonly Random random = new Random();
        private const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public static string GenerateCode(int length = 3, string? code = "")
        {
            var result = new char[length];
            if (string.IsNullOrEmpty(code))
                for (int i = 0; i < length; i++)
                {
                    result[i] = chars[random.Next(chars.Length)];
                }
            return (code != "" ? code : new string(result)) + "-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        }
    }
}
