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
    /// The result is not representable, which only happens for <c>Gcd(T.MinValue, 0)</c> and <c>Gcd(T.MinValue, T.MinValue)</c>.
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

    /// <summary>Determines whether a number is prime, using trial division by 6k ± 1 up to √n.</summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="n">The number to test.</param>
    /// <returns><see langword="true"/> for primes; <see langword="false"/> for values below 2 and for composites.</returns>
    /// <remarks>Runs in O(√n) time, which is fine for <see cref="int"/> and acceptable for most <see cref="long"/> values.</remarks>
    public static bool IsPrime<T>(T n)
        where T : IBinaryInteger<T>
    {
        var two = T.CreateTruncating(2);
        var three = T.CreateTruncating(3);
        if (n < two)
        {
            return false;
        }

        if (n <= three)
        {
            return true;
        }

        if (T.IsZero(n % two) || T.IsZero(n % three))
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
