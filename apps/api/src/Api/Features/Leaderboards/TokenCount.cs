using System.Globalization;

namespace Api.Features.Leaderboards;

public static class TokenCount
{
    /// <summary>Đọc "84.6T tokens", "933B", "3.8K", "1,234" thành số.</summary>
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim();
        if (s.EndsWith("tokens", StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^"tokens".Length].Trim();
        }

        s = s.Replace(",", string.Empty, StringComparison.Ordinal);
        var multiplier = 1.0;
        if (s.Length > 0)
        {
            multiplier = char.ToUpperInvariant(s[^1]) switch
            {
                'K' => 1e3,
                'M' => 1e6,
                'B' => 1e9,
                'T' => 1e12,
                _ => 1.0,
            };
            if (multiplier != 1.0)
            {
                s = s[..^1];
            }
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n))
        {
            return false;
        }

        var result = n * multiplier;
        if (!double.IsFinite(result))
        {
            return false;
        }

        value = result;
        return true;
    }
}
