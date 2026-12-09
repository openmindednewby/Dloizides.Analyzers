using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Dloizides.Analyzers.Tests;

public class NullableErrorPackTests
{
    private const string NullToNonNullable = "#nullable enable\nnamespace Sample { public sealed class Reader { public string Read(string? text) { string value = text; return value; } } }";

    [Fact]
    public void ShippedSeverities_WithEveryNullableWarningFrom8600To8625_IsError()
    {
        var ids = Enumerable.Range(0, 26).Select(number => $"CS86{number:00}").ToList();

        var severities = PackRuleFiles.ShippedSeverities();

        Assert.All(ids, id => Assert.Equal(ReportDiagnostic.Error, severities[id]));
    }

    [Fact]
    public void Compile_WithShippedConfigAndNullAssignedToNonNullable_ReportsCs8600AsError()
    {
        var tree = CSharpSyntaxTree.ParseText(NullToNonNullable, new CSharpParseOptions(LanguageVersion.Latest), "Sample.cs");
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithSpecificDiagnosticOptions(PackRuleFiles.ShippedSeverities());

        var diagnostics = CSharpCompilation.Create("Shop.Api", new[] { tree }, PatternRunner.References, options).GetDiagnostics();

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "CS8600" && diagnostic.Severity == DiagnosticSeverity.Error);
    }
}
