using Microsoft.CodeAnalysis;

namespace Dloizides.Analyzers.Tests;

public class Dlz0037OneLineReturnTests
{
    private const string Dlz0037 = "DLZ0037";
    private const string Indent = "            ";
    private const string Slot = "COMMENT";
    private const string AfterCondition = "if (a == 1) COMMENT\n{\n    return b;\n}";
    private const string BeforeReturn = "if (a == 1)\n{\n    COMMENT\n    return b;\n}";
    private const string AfterReturn = "if (a == 1)\n{\n    return b; COMMENT\n}";
    private const string BelowReturn = "if (a == 1)\n{\n    return b;\n    COMMENT\n}";
    private const string AfterBlock = "if (a == 1)\n{\n    return b;\n} COMMENT";
    private const int DefaultLimit = 120;

    [Theory]
    [InlineData("if (a == 1)\n{\n    return b;\n}")]
    [InlineData("if (a == 1) { return b; }")]
    [InlineData("if (a == 1) {\n    return b;\n}")]
    [InlineData("if (a > 0)\n{\n    if (b == 1)\n    {\n        return b;\n    }\n    a++;\n}\nelse\n{\n    b++;\n}")]
    [InlineData("switch (a)\n{\n    case 1:\n        if (b == 1)\n        {\n            return b;\n        }\n        break;\n}")]
    public async Task Analyze_WithBracedSingleReturn_ReportsDlz0037AsSuggestion(string body)
    {
        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(Dlz0037, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
    }

    [Fact]
    public async Task Analyze_WithReturnWithoutValue_ReportsDlz0037()
    {
        const string source = "public sealed class Job { public void Run(bool done) { if (done) { return; } System.GC.Collect(); } }";

        var diagnostics = await OneLineReturnRunner.RunAsync(source);

        Assert.Equal(Dlz0037, Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("if (a == 1) return b;")]
    [InlineData("if (a == 1)\n    return b;")]
    [InlineData("if (a == 1)\n{\n    return b;\n}\nelse\n{\n    a++;\n}")]
    [InlineData("if (a == 1)\n{\n    a++;\n}\nelse if (a == 2)\n{\n    return b;\n}")]
    [InlineData("if (a == 1)\n{\n    a++;\n    return b;\n}")]
    [InlineData("if (a == 1)\n{\n    a++;\n}")]
    [InlineData("if (a == 1)\n{\n}")]
    [InlineData("if (a == 1)\n{\n    throw new System.InvalidOperationException();\n}")]
    [InlineData("while (a > 0)\n{\n    return b;\n}")]
    [InlineData("while (a > 0)\n{\n    if (b == 1)\n    {\n        break;\n    }\n    if (b == 2)\n    {\n        continue;\n    }\n    a--;\n}")]
    public async Task Analyze_WithOtherShape_ReportsNothing(string body)
    {
        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("if (a == 1)\n    if (b == 1)\n    {\n        return b;\n    }")]
    [InlineData("if (a == 1)\n    if (b == 1)\n    {\n        return b;\n    }\n    else\n        a++;")]
    public async Task Analyze_WithGuardNestedWithoutBraces_ReportsNothing(string body)
    {
        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData(AfterCondition, "// why")]
    [InlineData(AfterCondition, "/* why */")]
    [InlineData(BeforeReturn, "// why")]
    [InlineData(BeforeReturn, "/* why */")]
    [InlineData(AfterReturn, "// why")]
    [InlineData(AfterReturn, "/* why */")]
    [InlineData(BelowReturn, "// why")]
    [InlineData(BelowReturn, "/* why */")]
    public async Task Analyze_WithCommentInsideTheGuard_ReportsNothing(string sample, string comment)
    {
        var body = sample.Replace(Slot, comment, StringComparison.Ordinal);

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("// why")]
    [InlineData("/* why */")]
    public async Task Analyze_WithCommentAfterTheBlock_ReportsDlz0037(string comment)
    {
        var body = AfterBlock.Replace(Slot, comment, StringComparison.Ordinal);

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Equal(Dlz0037, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task Analyze_WithDirectiveInsideTheBlock_ReportsNothing()
    {
        const string body = "if (a == 1)\n{\n#if DEBUG\n    a++;\n#endif\n    return b;\n}";

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("if (a == 1\n    && b == 2)\n{\n    return b;\n}")]
    [InlineData("if (a == 1)\n{\n    return a\n        + b;\n}")]
    public async Task Analyze_WithConditionOrValueOverSeveralLines_ReportsNothing(string body)
    {
        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData(DefaultLimit, null, 1)]
    [InlineData(DefaultLimit + 1, null, 0)]
    [InlineData(DefaultLimit + 1, "off", 0)]
    [InlineData(DefaultLimit + 1, "150", 1)]
    [InlineData(DefaultLimit, "100", 0)]
    public async Task Analyze_WithOneLineFormOfGivenLength_ReportsOnlyWhenItFits(int oneLineLength, string? maxLineLength, int expectedCount)
    {
        var filler = new string('x', oneLineLength - (Indent + "if (a == 1) return \"\".Length;").Length);
        var body = Indent + "if (a == 1)\n" + Indent + "{\n" + Indent + "    return \"" + filler + "\".Length;\n" + Indent + "}";

        var editorConfig = new Dictionary<string, string?> { ["max_line_length"] = maxLineLength };

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body), editorConfig: editorConfig);

        Assert.Equal(expectedCount, diagnostics.Count);
    }

    [Theory]
    [InlineData(DefaultLimit - 12, null, null, 1)]
    [InlineData(DefaultLimit - 11, null, null, 0)]
    [InlineData(DefaultLimit - 12, "8", null, 0)]
    [InlineData(DefaultLimit - 12, null, "8", 0)]
    [InlineData(DefaultLimit - 6, "2", "8", 1)]
    [InlineData(DefaultLimit - 12, "0", "tab", 1)]
    public async Task Analyze_WithThreeTabsBeforeTheGuard_CountsEachTabAtItsWidth(int statementLength, string? tabWidth, string? indentSize, int expectedCount)
    {
        var filler = new string('x', statementLength - "if (a == 1) return \"\".Length;".Length);
        var body = "\t\t\tif (a == 1)\n\t\t\t{\n\t\t\t\treturn \"" + filler + "\".Length;\n\t\t\t}";
        var editorConfig = new Dictionary<string, string?> { ["tab_width"] = tabWidth, ["indent_size"] = indentSize };

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body), editorConfig: editorConfig);

        Assert.Equal(expectedCount, diagnostics.Count);
    }

    [Theory]
    [InlineData("/repo/src/Migrations/20261203_Init.cs")]
    [InlineData("/repo/src/obj/Debug/Sample.cs")]
    [InlineData("/repo/src/Sample.Designer.cs")]
    public async Task Analyze_WithGeneratedOrMigrationPath_ReportsNothing(string path)
    {
        var source = OneLineReturnRunner.InMethod("if (a == 1)\n{\n    return b;\n}");

        var diagnostics = await OneLineReturnRunner.RunAsync(source, path);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Analyze_WithGuardInTopLevelCode_ReportsDlz0037()
    {
        const string source = "if (args.Length == 1)\n{\n    return;\n}\nSystem.GC.Collect();\n";

        var diagnostics = await OneLineReturnRunner.RunAsync(source, outputKind: OutputKind.ConsoleApplication);

        Assert.Equal(Dlz0037, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task Analyze_WithTextAfterTheBlockPastTheLimit_ReportsNothing()
    {
        var body = "if (a == 1)\n{\n    return b;\n} b = \"" + new string('x', DefaultLimit) + "\".Length;";

        var diagnostics = await OneLineReturnRunner.RunAsync(OneLineReturnRunner.InMethod(body));

        Assert.Empty(diagnostics);
    }
}
