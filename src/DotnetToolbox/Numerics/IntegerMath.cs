using System.Numerics;

namespace DotnetToolbox.Numerics;

/// <summary>
/// Integer helpers that work for every <see cref="IBinaryInteger{TSelf}"/> type
/// (<see cref="int"/>, <see cref="long"/>, <see cref="Int128"/>, <see cref="BigInteger"/>, ...)
/// and throw <see cref="OverflowException"/> instead of returning a wrapped-around result.
/// </summary>
public static class IntegerMath
{
    /// <summary>Computes <paramref name="n"/>! in the integer type <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The result type, for example <see cref="long"/> or <see cref="BigInteger"/>.</typeparam>
    /// <param name="n">A non-negative number.</param>
    /// <returns>The factorial of <paramref name="n"/>; 0! is 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n"/> is negative.</exception>
    /// <exception cref="OverflowException">
    /// The result does not fit in <typeparamref name="T"/> (for <see cref="long"/>, any <paramref name="n"/> above 20).
    /// </exception>
    public static T Factorial<T>(int n)
        where T : IBinaryInteger<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        var result = T.One;
        for (var i = 2; i <= n; i++)
        {
            result = checked(result * T.CreateChecked(i));
        }

        return result;
    }

    /// <summary>Computes the greatest common divisor of two integers.</summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="a">The first value; may be negative.</param>
    /// <param name="b">The second value; may be negative.</param>
    /// <returns>The non-negative greatest common divisor; <c>Gcd(0, 0)</c> is 0.</returns>
    /// <exception cref="OverflowException">
    /// The result is not representable, which only happens when it would be |<c>T.MinValue</c>|: for
    /// <c>Gcd(T.MinValue, 0)</c>, <c>Gcd(0, T.MinValue)</c> and <c>Gcd(T.MinValue, T.MinValue)</c>.
    /// </exception>
    public static T Gcd<T>(T a, T b)
        where T : IBinaryInteger<T>
    {
        if (!T.IsNegative(a) && !T.IsNegative(b))
        {
            return EuclidNonNegative(a, b);
        }

        // At least one value is negative, so T is signed. Every positive value has a representable
        // negation but MinValue has no positive counterpart, so run Euclid on non-positive values
        // and negate once at the end.
        var minusOne = -T.One;
        if (a == T.One || a == minusOne || b == T.One || b == minusOne)
        {
            return T.One; // Also avoids MinValue % -1, which overflows.
        }

        a = T.IsPositive(a) ? -a : a;
        b = T.IsPositive(b) ? -b : b;
        while (b != T.Zero)
        {
            (a, b) = (b, a % b);
        }

        return checked(-a);
    }

    /// <summary>Computes the least common multiple of two integers.</summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="a">The first value; may be negative.</param>
    /// <param name="b">The second value; may be negative.</param>
    /// <returns>The non-negative least common multiple; 0 when either value is 0.</returns>
    /// <exception cref="OverflowException">The result does not fit in <typeparamref name="T"/>.</exception>
    public static T Lcm<T>(T a, T b)
        where T : IBinaryInteger<T>
    {
        if (a == T.Zero || b == T.Zero)
        {
            return T.Zero;
        }

        // Divide before multiplying so intermediate values never exceed the result.
        // T.Abs throws OverflowException for MinValue, whose magnitude is not representable.
        return T.Abs(checked(a / Gcd(a, b) * b));
    }

    /// <summary>Determines whether a number is prime.</summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="n">The number to test.</param>
    /// <returns><see langword="true"/> for primes; <see langword="false"/> for values below 2 and for composites.</returns>
    /// <remarks>
    /// Every value up to <see cref="ulong.MaxValue"/> is tested with a deterministic Miller-Rabin test (the first twelve
    /// primes as bases are known to be sufficient below 3.18 × 10²³), which takes microseconds and is never wrong. Larger
    /// values, which only <see cref="Int128"/>, <see cref="UInt128"/> and <see cref="BigInteger"/> can hold, fall back to
    /// trial division by 6k ± 1 up to √n: fast when the number has a small factor, impractically slow for large primes.
    /// </remarks>
    public static bool IsPrime<T>(T n)
        where T : IBinaryInteger<T>
    {
        if (n < T.CreateTruncating(2))
        {
            return false;
        }

        // CreateSaturating maps ulong.MaxValue to T.MaxValue for narrower types, so every int or long takes this path.
        return n <= T.CreateSaturating(ulong.MaxValue)
            ? IsPrime64(ulong.CreateTruncating(n))
            : IsPrimeByTrialDivision(n);
    }

    // With the first twelve primes as bases, Miller-Rabin has no false positive below 3.18 × 10²³ (Sorenson and
    // Webster), which covers every 64-bit value. The first eleven are not enough: 3825123056546413051 fools them all.
    private static bool IsPrime64(ulong n)
    {
        ReadOnlySpan<byte> bases = [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37];

        // Trial division by the bases settles small n and removes most composites cheaply.
        foreach (var p in bases)
        {
            if (n % p == 0)
            {
                return n == p;
            }
        }

        // n has no prime factor up to 37, so below 41² it has none at all.
        if (n < 41 * 41)
        {
            return true;
        }

        // Write n - 1 = d × 2^s with d odd.
        var s = BitOperations.TrailingZeroCount(n - 1);
        var d = (n - 1) >> s;
        foreach (var a in bases)
        {
            if (!IsStrongProbablePrime(n, a, d, s))
            {
                return false;
            }
        }

        return true;
    }

    // The Miller-Rabin round for one base a, where n - 1 = d × 2^s, d is odd and a < n.
    private static bool IsStrongProbablePrime(ulong n, ulong a, ulong d, int s)
    {
        var x = PowMod(a, d, n);
        if (x == 1 || x == n - 1)
        {
            return true;
        }

        for (var r = 1; r < s; r++)
        {
            x = MulMod(x, x, n);
            if (x == n - 1)
            {
                return true;
            }
        }

        return false;
    }

    private static ulong PowMod(ulong value, ulong exponent, ulong modulus)
    {
        var result = 1UL;
        while (exponent != 0)
        {
            if ((exponent & 1) == 1)
            {
                result = MulMod(result, value, modulus);
            }

            value = MulMod(value, value, modulus);
            exponent >>= 1;
        }

        return result;
    }

    // The 128-bit product cannot overflow, so the remainder is exact for any 64-bit operands.
    private static ulong MulMod(ulong a, ulong b, ulong modulus) => (ulong)((UInt128)a * b % modulus);

    private static bool IsPrimeByTrialDivision<T>(T n)
        where T : IBinaryInteger<T>
    {
        // Only reached for n > ulong.MaxValue, so n is far above every constant used here.
        var two = T.CreateTruncating(2);
        if (T.IsZero(n % two) || T.IsZero(n % T.CreateTruncating(3)))
        {
            return false;
        }

        // i <= n / i is the overflow-free form of i * i <= n.
        var six = T.CreateTruncating(6);
        for (var i = T.CreateTruncating(5); i <= n / i; i += six)
        {
            if (T.IsZero(n % i) || T.IsZero(n % (i + two)))
            {
                return false;
            }
        }

        return true;
    }

    private static T EuclidNonNegative<T>(T a, T b)
        where T : IBinaryInteger<T>
    {
        while (b != T.Zero)
        {
            (a, b) = (b, a % b);
        }

        return a;
    }
}
