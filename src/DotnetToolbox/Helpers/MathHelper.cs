using System;
using System.Collections.Generic;
using System.Linq;

namespace DotnetToolbox.Helpers
{
    public static class MathHelper
    {
        public static long Factorial(int n)
        {
            if (n < 0) throw new ArgumentException("n must be non-negative");
            long result = 1;
            for (int i = 2; i <= n; i++)
                result *= i;
            return result;
        }

        public static int GCD(int a, int b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            while (b != 0)
            {
                int temp = b;
                b = a % b;
                a = temp;
            }
            return a;
        }

        public static int LCM(int a, int b)
        {
            return Math.Abs(a * b) / GCD(a, b);
        }

        public static bool IsPrime(int n)
        {
            if (n < 2) return false;
            if (n == 2 || n == 3) return true;
            if (n % 2 == 0 || n % 3 == 0) return false;
            for (int i = 5; i * i <= n; i += 6)
            {
                if (n % i == 0 || n % (i + 2) == 0) return false;
            }
            return true;
        }
    }
}
