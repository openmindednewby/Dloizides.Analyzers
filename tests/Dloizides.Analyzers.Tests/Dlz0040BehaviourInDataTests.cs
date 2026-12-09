namespace Dloizides.Analyzers.Tests;

public class Dlz0040BehaviourInDataTests
{
    private const string Dlz0040 = "DLZ0040";
    private const string Open = "using System; using System.Linq.Expressions; using System.Threading.Tasks; namespace Sample { public delegate int Pricer(int amount); ";
    private const string Close = " }";
    private const string PositionalFunc = "public sealed record Window(int Size, Func<int, Task<int>> Load);";

    [Theory]
    [InlineData(PositionalFunc)]
    [InlineData("public readonly record struct Window(int Size, Action<int> OnLoaded);")]
    [InlineData("public sealed record Window(int Size) { public Predicate<int> Accepts { get; init; } = _ => true; }")]
    [InlineData("public sealed record Window(int Size) { public Func<int>? Next { get; init; } }")]
    [InlineData("public sealed record Window(int Size) { private readonly Action _done = () => { }; }")]
    [InlineData("public record struct Window(int Size, Pricer Price);")]
    public async Task Analyze_WithDelegateMemberOnRecord_ReportsDlz0040(string type)
    {
        var ids = await HouseRuleRunner.IdsAsync(new BehaviourInDataAnalyzer(), Open + type + Close);

        Assert.Equal(new[] { Dlz0040 }, ids);
    }

    [Fact]
    public async Task Analyze_WithTwoDelegateMembers_ReportsEachMember()
    {
        var ids = await HouseRuleRunner.IdsAsync(new BehaviourInDataAnalyzer(), Open + "public sealed record Window(Func<int> Load, Action Done);" + Close);

        Assert.Equal(new[] { Dlz0040, Dlz0040 }, ids);
    }

    [Fact]
    public async Task Analyze_WithDelegateMember_NamesMemberAndInterface()
    {
        var diagnostics = await HouseRuleRunner.RunAsync(new BehaviourInDataAnalyzer(), Open + PositionalFunc + Close, HouseRuleRunner.SamplePath);

        var message = Assert.Single(diagnostics).GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains("'Load'", message, StringComparison.Ordinal);
        Assert.Contains("use an interface the owner implements", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public sealed class Window { public Func<int> Load { get; init; } = () => 1; public Window(Action done) { } }")]
    [InlineData("public interface IWindow { Func<int> Load { get; } }")]
    [InlineData("public sealed record Window(int Size, Expression<Func<int, bool>> Filter);")]
    [InlineData("public sealed record Window(int Size, string Name) { public int Twice() => Size * 2; }")]
    [InlineData("public sealed record Window(int Size) { public Func<int> Load() => () => Size; }")]
    [InlineData("public sealed record Window(int Size) { public Func<int> Next => () => Size; }")]
    public async Task Analyze_WithoutDelegateDataOnRecord_ReportsNothing(string type)
    {
        var ids = await HouseRuleRunner.IdsAsync(new BehaviourInDataAnalyzer(), Open + type + Close);

        Assert.Empty(ids);
    }

    [Fact]
    public async Task Analyze_WithGeneratedPath_ReportsNothing()
    {
        var ids = await HouseRuleRunner.IdsAsync(new BehaviourInDataAnalyzer(), Open + PositionalFunc + Close, "/repo/src/obj/Debug/Sample.cs");

        Assert.Empty(ids);
    }
}
