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

    [Fact]
    public void IsPrime_matches_a_sieve_up_to_10000()
    {
        const int Limit = 10_000;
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
