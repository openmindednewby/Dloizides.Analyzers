namespace Dloizides.Analyzers.Tests;

public class Dlz0037OneLineReturnCodeFixTests
{
    private const string Slot = "COMMENT";

    [Theory]
    [InlineData("    if (a == 1)\n    {\n        return b;\n    }", "    if (a == 1) return b;")]
    [InlineData("    if (a == 1) { return b; }", "    if (a == 1) return b;")]
    [InlineData("    if (a == 1)\r\n    {\r\n        return b;\r\n    }\r\n", "    if (a == 1) return b;\r\n")]
    [InlineData("    a++;\n\n    if (a == 1)\n    {\n        return b;\n    }\n\n    b++;", "    a++;\n\n    if (a == 1) return b;\n\n    b++;")]
    public async Task RegisterCodeFixes_WithBracedSingleReturn_WritesOneLine(string body, string expected)
    {
        var fixedSource = await OneLineReturnRunner.FixAsync(OneLineReturnRunner.InMethod(body));

        Assert.Equal(OneLineReturnRunner.InMethod(expected), fixedSource);
    }

    [Theory]
    [InlineData("// why")]
    [InlineData("/* why */")]
    public async Task RegisterCodeFixes_WithCommentsAroundTheGuard_KeepsThem(string comment)
    {
        var body = "    COMMENT\n    if (a == 1)\n    {\n        return b;\n    } COMMENT".Replace(Slot, comment, StringComparison.Ordinal);
        var expected = "    COMMENT\n    if (a == 1) return b; COMMENT".Replace(Slot, comment, StringComparison.Ordinal);

        var fixedSource = await OneLineReturnRunner.FixAsync(OneLineReturnRunner.InMethod(body));

        Assert.Equal(OneLineReturnRunner.InMethod(expected), fixedSource);
    }

    [Fact]
    public async Task RegisterCodeFixes_WhenApplied_LeavesNothingToReport()
    {
        var source = OneLineReturnRunner.InMethod("    if (a == 1)\n    {\n        return b;\n    }");

        var fixedSource = await OneLineReturnRunner.FixAsync(source);

        Assert.Empty(await OneLineReturnRunner.RunAsync(fixedSource));
    }
}
