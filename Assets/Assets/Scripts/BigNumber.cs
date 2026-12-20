// Turns big numbers into short text: 950 -> "950", 1234 -> "1.2K", 3400000 -> "3.4M".
public static class BigNumber
{
    static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi" };

    public static string Format(double value)
    {
        if (value < 1000) return System.Math.Floor(value).ToString("0");
        int i = 0;
        while (value >= 1000 && i < Suffixes.Length - 1)
        {
            value /= 1000;
            i++;
        }
        return value.ToString("0.0") + Suffixes[i];
    }
}
