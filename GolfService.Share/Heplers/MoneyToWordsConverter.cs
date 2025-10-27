using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Share.Heplers
{
    public static class MoneyToWordsConverter
    {
        private static readonly string[] Units = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
        private static readonly string[] Tens = { "lẻ", "mười", "hai mươi", "ba mươi", "bốn mươi", "năm mươi", "sáu mươi", "bảy mươi", "tám mươi", "chín mươi" };
        private static readonly string[] Hundreds = { "không trăm", "một trăm", "hai trăm", "ba trăm", "bốn trăm", "năm trăm", "sáu trăm", "bảy trăm", "tám trăm", "chín trăm" };
        private static readonly string[] ScaleNumbers = { "", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ", "tỷ tỷ" };

        public static string ConvertToVietnameseWords(decimal number, string currencyUnit = "đồng", string subUnit = "xu")
        {
            if (number == 0)
                return $"Không {currencyUnit}";

            long integerPart = (long)Math.Floor(number);
            int fractionalPart = (int)((number - integerPart) * 100);

            string result = ConvertIntegerPart(integerPart, currencyUnit);

            if (fractionalPart > 0)
            {
                result += $" và {ConvertFractionalPart(fractionalPart, subUnit)}";
            }

            result = result.Trim();
            return char.ToUpper(result[0]) + result.Substring(1) + ".";
        }

        private static string ConvertIntegerPart(long number, string currencyUnit)
        {
            if (number == 0)
                return $"Không {currencyUnit}";

            string text = "";
            int scaleIndex = 0;

            while (number > 0)
            {
                int chunk = (int)(number % 1000);
                if (chunk != 0)
                {
                    string chunkText = ConvertThreeDigits(chunk);
                    text = $"{chunkText} {ScaleNumbers[scaleIndex]} {text}".Trim();
                }
                number /= 1000;
                scaleIndex++;
            }

            return $"{text.Trim()} {currencyUnit}";
        }

        private static string ConvertFractionalPart(int number, string subUnit)
        {
            if (number == 0)
                return "";

            return $"{ConvertTwoDigits(number)} {subUnit}";
        }

        private static string ConvertThreeDigits(int number)
        {
            if (number < 10)
                return Units[number]; // "sáu" thay vì "không trăm sáu"

            if (number < 100)
                return ConvertTwoDigits(number); // "sáu mươi" thay vì "không trăm sáu mươi"

            int hundred = number / 100;
            int remainder = number % 100;
            string text = Hundreds[hundred];

            if (remainder > 0)
            {
                text += $" {ConvertTwoDigits(remainder)}";
            }

            return text;
        }

        private static string ConvertTwoDigits(int number)
        {
            if (number < 10)
                return Units[number];

            int ten = number / 10;
            int unit = number % 10;
            string text = Tens[ten];

            if (unit > 0)
            {
                if (ten == 1 && unit == 5)
                    text += " lăm"; // "mười lăm" thay vì "mười năm"
                else if (ten != 0 && unit == 1)
                    text += " mốt"; // "hai mươi mốt" thay vì "hai mươi một"
                else if (ten != 1 && unit == 5)
                    text += " lăm"; // "ba mươi lăm" thay vì "ba mươi năm"
                else
                    text += " " + Units[unit];
            }

            return text;
        }
    }
}
