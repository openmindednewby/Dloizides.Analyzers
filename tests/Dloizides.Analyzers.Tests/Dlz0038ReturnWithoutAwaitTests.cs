namespace Dloizides.Analyzers.Tests;

public class Dlz0038ReturnWithoutAwaitTests
{
    private const string Dlz0038 = "DLZ0038";
    private const string Open = "using System; using System.IO; using System.Threading.Tasks; namespace Sample { public sealed class Reader { private Task<int> LoadAsync() => Task.FromResult(1); ";
    private const string Close = " } }";
    private const string ReturnInTry = "public Task<int> Read() { try { return LoadAsync(); } catch (InvalidOperationException) { throw; } }";

    [Theory]
    [InlineData(ReturnInTry)]
    [InlineData("public Task<int> Read() { using (var stream = new MemoryStream()) { return LoadAsync(); } }")]
    [InlineData("public Task<int> Read() { using var stream = new MemoryStream(); return LoadAsync(); }")]
    [InlineData("public Task<int> Read() { try { throw new InvalidOperationException(); } catch (InvalidOperationException) { return LoadAsync(); } finally { } }")]
    [InlineData("public Task Read() { try { return Task.Delay(1); } finally { } }")]
    [InlineData("public ValueTask<int> Read() { try { return new ValueTask<int>(LoadAsync()); } finally { } }")]
    public async Task Analyze_WithTaskReturnedInsideTryOrUsing_ReportsDlz0038(string member)
    {
        var ids = await HouseRuleRunner.IdsAsync(new ReturnWithoutAwaitAnalyzer(), Open + member + Close);

        Assert.Equal(new[] { Dlz0038 }, ids);
    }

    [Theory]
    [InlineData("public async Task<int> Read() { try { return await LoadAsync(); } catch (InvalidOperationException) { throw; } }")]
    [InlineData("public Task<int> Read() => LoadAsync();")]
    [InlineData("public Task<int> Read() { try { Console.WriteLine(); } finally { } return LoadAsync(); }")]
    [InlineData("public Task Read() { try { return Task.CompletedTask; } finally { } }")]
    [InlineData("public Task<int> Read() { try { return Task.FromResult(2); } finally { } }")]
    [InlineData("public Func<Task<int>> Read() { try { return () => LoadAsync(); } finally { } }")]
    [InlineData("public int Read() { try { return 1; } finally { } }")]
    [InlineData("public Task<int> Read() { try { Task<int> Local() { return LoadAsync(); } return Task.FromResult(0); } finally { } }")]
    [InlineData("public Task<int> Read() { try { Console.WriteLine(); } catch (InvalidOperationException) { return LoadAsync(); } return LoadAsync(); }")]
    public async Task Analyze_WithAwaitedOrUnscopedTask_ReportsNothing(string member)
    {
        var ids = await HouseRuleRunner.IdsAsync(new ReturnWithoutAwaitAnalyzer(), Open + member + Close);

        Assert.Empty(ids);
    }

    [Fact]
    public async Task Analyze_WithGeneratedPath_ReportsNothing()
    {
        var ids = await HouseRuleRunner.IdsAsync(new ReturnWithoutAwaitAnalyzer(), Open + ReturnInTry + Close, "/repo/src/obj/Debug/Sample.cs");

        Assert.Empty(ids);
    }
}
