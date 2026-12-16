using Api.Features.Leaderboards;

namespace Api.Tests.Leaderboards;

public class TokenCountTests
{
    [Theory]
    [InlineData("84.6T tokens", 84.6e12)]
    [InlineData("11T", 11e12)]
    [InlineData("933B", 933e9)]
    [InlineData("1.5M", 1.5e6)]
    [InlineData("3.8K", 3800)]
    [InlineData("1,234", 1234)]
    [InlineData("0", 0)]
    public void TryParse_reads_suffixes(string input, double expected)
    {
        Assert.True(TokenCount.TryParse(input, out var v));
        Assert.Equal(expected, v, 6);
    }

    [Theory]
    [InlineData("")]
    [InlineData("n/a")]
    [InlineData("T")]
    [InlineData("Infinity")]
    [InlineData("NaN")]
    [InlineData("9e305T")]
    [InlineData("1e400")]
    public void TryParse_rejects_garbage(string input) => Assert.False(TokenCount.TryParse(input, out _));
}
