using System.Globalization;

namespace DotnetToolbox.Extensions;

public static class NumberExtensions
{
    public static string ToOrdinal(this int num)
    {
        if (num <= 0)
        {
            return num.ToString(CultureInfo.InvariantCulture);
        }

        int rem = num % 100;
        if (rem >= 11 && rem <= 13)
        {
            return num + "th";
        }

        switch (num % 10)
        {
            case 1:
                return num + "st";
            case 2:
                return num + "nd";
            case 3:
                return num + "rd";
            default:
                return num + "th";
        }
    }
}
