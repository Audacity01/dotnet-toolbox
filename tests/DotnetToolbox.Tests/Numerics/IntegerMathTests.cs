using System.Numerics;
using DotnetToolbox.Numerics;
using FsCheck;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Numerics;

public class IntegerMathTests
{
    [Theory]
    [InlineData(0, 1L)]
    [InlineData(1, 1L)]
    [InlineData(5, 120L)]
    [InlineData(20, 2_432_902_008_176_640_000L)]
    public void Factorial_of_long_is_exact(int n, long expected) =>
        IntegerMath.Factorial<long>(n).ShouldBe(expected);

    [Fact]
    public void Factorial_throws_instead_of_wrapping_around() =>
        // Regression: the old MathHelper.Factorial(21) silently returned -4249290049419214848.
        Should.Throw<OverflowException>(() => IntegerMath.Factorial<long>(21));

    [Fact]
    public void Factorial_of_BigInteger_has_no_upper_bound() =>
        IntegerMath.Factorial<BigInteger>(25).ShouldBe(BigInteger.Parse("15511210043330985984000000", null));

    [Fact]
    public void Factorial_rejects_negative_input() =>
        Should.Throw<ArgumentOutOfRangeException>(() => IntegerMath.Factorial<int>(-1));

    [Theory]
    [InlineData(12, 18, 6)]
    [InlineData(-12, 18, 6)]
    [InlineData(12, -18, 6)]
    [InlineData(-12, -18, 6)]
    [InlineData(0, 7, 7)]
    [InlineData(7, 0, 7)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, int.MinValue, 1)]
    [InlineData(int.MinValue, 2, 2)]
    [InlineData(int.MinValue, int.MaxValue, 1)]
    public void Gcd_handles_signs_and_zero(int a, int b, int expected) =>
        IntegerMath.Gcd(a, b).ShouldBe(expected);

    [Theory]
    [InlineData(int.MinValue, 0)]
    [InlineData(0, int.MinValue)]
    [InlineData(int.MinValue, int.MinValue)]
    public void Gcd_throws_when_the_result_is_not_representable(int a, int b) =>
        Should.Throw<OverflowException>(() => IntegerMath.Gcd(a, b));

    [Property]
    public bool Gcd_matches_BigInteger(DoNotSize<int> x, DoNotSize<int> y)
    {
        var (a, b) = (x.Item, y.Item);
        var expected = BigInteger.GreatestCommonDivisor(a, b);
        if (expected > int.MaxValue)
        {
            return true; // Covered by Gcd_throws_when_the_result_is_not_representable.
        }

        return IntegerMath.Gcd(a, b) == expected;
    }

    [Property]
    public bool Gcd_of_unsigned_values_matches_BigInteger(DoNotSize<ulong> a, DoNotSize<ulong> b) =>
        IntegerMath.Gcd(a.Item, b.Item) == BigInteger.GreatestCommonDivisor(a.Item, b.Item);

    [Property]
    public bool Gcd_of_small_values_matches_BigInteger(int a, int b) =>
        IntegerMath.Gcd(a, b) == BigInteger.GreatestCommonDivisor(a, b);

    [Theory]
    [InlineData(4, 6, 12)]
    [InlineData(-4, 6, 12)]
    [InlineData(21, 6, 42)]
    [InlineData(0, 5, 0)]
    [InlineData(0, 0, 0)]
    [InlineData(50_000, 50_000, 50_000)]
    [InlineData(46_340, 46_341, 2_147_441_940)]
    public void Lcm_is_exact_without_intermediate_overflow(int a, int b, int expected) =>
        // Regression: the old LCM computed a * b first, so LCM(50000, 50000) overflowed
        // and LCM(0, 0) threw DivideByZeroException.
        IntegerMath.Lcm(a, b).ShouldBe(expected);

    [Theory]
    [InlineData(65_536, 65_537)]
    [InlineData(int.MinValue, 1)]
    [InlineData(int.MaxValue, 2)]
    public void Lcm_throws_when_the_result_does_not_fit(int a, int b) =>
        Should.Throw<OverflowException>(() => IntegerMath.Lcm(a, b));

    [Property]
    public bool Lcm_matches_BigInteger_whenever_it_fits(DoNotSize<int> x, DoNotSize<int> y)
    {
        var (a, b) = (x.Item, y.Item);
        BigInteger expected = a == 0 || b == 0
            ? 0
            : BigInteger.Abs((BigInteger)a * b) / BigInteger.GreatestCommonDivisor(a, b);
        if (expected > int.MaxValue)
        {
            return Throws<OverflowException>(() => IntegerMath.Lcm(a, b));
        }

        return IntegerMath.Lcm(a, b) == expected;
    }

    [Theory]
    [InlineData(-7, false)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(25, false)]
    [InlineData(97, true)]
    [InlineData(7_919, true)]
    [InlineData(46_337 * 46_337, false)]
    public void IsPrime_classifies_small_values(int n, bool expected) =>
        IntegerMath.IsPrime(n).ShouldBe(expected);

    [Fact]
    public void IsPrime_handles_int_MaxValue() =>
        // Regression: the old loop condition i * i <= n overflowed near int.MaxValue.
        IntegerMath.IsPrime(int.MaxValue).ShouldBeTrue();

    [Fact]
    public void IsPrime_works_for_other_integer_types()
    {
        IntegerMath.IsPrime((byte)251).ShouldBeTrue();
        IntegerMath.IsPrime(1_000_000_007L).ShouldBeTrue();
        IntegerMath.IsPrime(new BigInteger(1_000_000_007) * 3).ShouldBeFalse();
    }

    [Theory]
    [InlineData(1_693UL)] // the first prime above 41², where Miller-Rabin takes over from trial division
    [InlineData(4_294_967_291UL)] // largest prime below 2^32
    [InlineData(2_305_843_009_213_693_951UL)] // 2^61 - 1, a Mersenne prime
    [InlineData(9_223_372_036_854_775_783UL)] // largest prime below 2^63
    [InlineData(18_446_744_073_709_551_557UL)] // largest prime below 2^64
    public void IsPrime_recognises_large_64_bit_primes(ulong prime)
    {
        // Regression: trial division took about 8 seconds for a prime near long.MaxValue.
        IntegerMath.IsPrime(prime).ShouldBeTrue();
        if (prime <= long.MaxValue)
        {
            IntegerMath.IsPrime((long)prime).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(1_681UL)] // 41², the boundary of the trial-division shortcut
    [InlineData(1_763UL)] // 41 × 43
    [InlineData(1_152_271UL)] // Carmichael number 43 × 127 × 211
    [InlineData(1_373_653UL)] // strong pseudoprime to bases 2 and 3
    [InlineData(25_326_001UL)] // ... to bases 2, 3 and 5
    [InlineData(3_215_031_751UL)] // ... to bases 2 to 7
    [InlineData(2_152_302_898_747UL)] // ... to bases 2 to 11
    [InlineData(3_474_749_660_383UL)] // ... to bases 2 to 13
    [InlineData(341_550_071_728_321UL)] // ... to bases 2 to 17
    [InlineData(3_825_123_056_546_413_051UL)] // ... to bases 2 to 31; only base 37 exposes it
    [InlineData(4_294_967_297UL)] // 2^32 + 1 = 641 × 6700417
    [InlineData(18_446_744_030_759_878_681UL)] // (2^32 - 5)², the square of a prime
    [InlineData(ulong.MaxValue)]
    public void IsPrime_rejects_strong_pseudoprimes_and_large_composites(ulong composite) =>
        IntegerMath.IsPrime(composite).ShouldBeFalse();

    [Fact]
    public void IsPrime_uses_trial_division_above_ulong_MaxValue()
    {
        var twoTo64 = (BigInteger)ulong.MaxValue + 1;

        IntegerMath.IsPrime(twoTo64).ShouldBeFalse();
        IntegerMath.IsPrime(twoTo64 + 1).ShouldBeFalse(); // 274177 × 67280421310721
        IntegerMath.IsPrime(BigInteger.Pow(3, 41)).ShouldBeFalse();
        IntegerMath.IsPrime((UInt128)twoTo64 + 1).ShouldBeFalse();
        IntegerMath.IsPrime((Int128)1_000_000_007).ShouldBeTrue();
        IntegerMath.IsPrime(Int128.MinValue).ShouldBeFalse();
    }

    [Property]
    public bool IsPrime_matches_trial_division_below_10_to_the_12(DoNotSize<ulong> value)
    {
        var n = value.Item % 1_000_000_000_000UL;
        return IntegerMath.IsPrime(n) == IsPrimeByTrialDivision(n);
    }

    [Property]
    public bool IsPrime_rejects_products_of_two_32_bit_numbers(DoNotSize<uint> x, DoNotSize<uint> y)
    {
        var (a, b) = (Math.Max(x.Item, 2UL), Math.Max(y.Item, 2UL));
        return !IntegerMath.IsPrime(a * b);
    }

    [Fact]
    public void IsPrime_matches_a_sieve_up_to_100000()
    {
        const int Limit = 100_000;
        var composite = new bool[Limit + 1];
        for (var i = 2; i * i <= Limit; i++)
        {
            for (var j = i * i; j <= Limit; j += i)
            {
                composite[j] = true;
            }
        }

        for (var n = 0; n <= Limit; n++)
        {
            IntegerMath.IsPrime(n).ShouldBe(n >= 2 && !composite[n], $"n = {n}");
        }
    }

    // An independent reference: plain trial division, fast enough below 10^12.
    private static bool IsPrimeByTrialDivision(ulong n)
    {
        if (n < 2)
        {
            return false;
        }

        for (var i = 2UL; i * i <= n; i++)
        {
            if (n % i == 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }
}
