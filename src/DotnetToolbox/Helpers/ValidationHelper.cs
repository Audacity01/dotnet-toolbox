using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetToolbox.Helpers
{
    public static class ValidationHelper
    {
        public static bool IsValidCreditCard(string number)
        {
            var digits = number.Replace(" ", "").Replace("-", "");
            if (!digits.All(char.IsDigit) || digits.Length < 13 || digits.Length > 19)
                return false;

            int sum = 0;
            bool alternate = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';
                if (alternate)
                {
                    n *= 2;
                    if (n > 9) n -= 9;
                }
                sum += n;
                alternate = !alternate;
            }
            return sum % 10 == 0;
        }
    }
}
