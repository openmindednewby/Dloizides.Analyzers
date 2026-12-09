namespace Dloizides.Analyzers.Tests;

public class Dlz0039UtcParseTests
{
    private const string Dlz0039 = "DLZ0039";
    private const string Open = "using System; using System.Globalization; namespace Sample { public sealed class Reader { ";
    private const string Close = " } }";
    private const string AdjustOnly = "public DateTime Read(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);";

    [Theory]
    [InlineData(AdjustOnly)]
    [InlineData("public DateTime Read(string text) => DateTime.ParseExact(text, \"yyyy-MM-dd HH:mm\", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);")]
    [InlineData("public bool Read(string text) => DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AllowWhiteSpaces, out _);")]
    [InlineData("public bool Read(string text) => DateTime.TryParseExact(text, \"o\", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out _);")]
    [InlineData("public DateTimeOffset Read(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);")]
    public async Task Analyze_WithAdjustToUniversalWithoutAssume_ReportsDlz0039(string member)
    {
        var ids = await HouseRuleRunner.IdsAsync(new UtcParseAnalyzer(), Open + member + Close);

        Assert.Equal(new[] { Dlz0039 }, ids);
    }

    [Theory]
    [InlineData("public DateTime Read(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);")]
    [InlineData("public DateTime Read(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeLocal);")]
    [InlineData("public DateTime Read(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);")]
    [InlineData("public DateTime Read(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture);")]
    [InlineData("public DateTime Read(string text, DateTimeStyles styles) => DateTime.Parse(text, CultureInfo.InvariantCulture, styles);")]
    public async Task Analyze_WithAssumedOrNoAdjust_ReportsNothing(string member)
    {
        var ids = await HouseRuleRunner.IdsAsync(new UtcParseAnalyzer(), Open + member + Close);

        Assert.Empty(ids);
    }

    [Fact]
    public async Task Analyze_WithGeneratedPath_ReportsNothing()
    {
        var ids = await HouseRuleRunner.IdsAsync(new UtcParseAnalyzer(), Open + AdjustOnly + Close, "/repo/src/obj/Debug/Sample.cs");

        Assert.Empty(ids);
    }
}
