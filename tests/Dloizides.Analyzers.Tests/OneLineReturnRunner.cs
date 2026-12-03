using System.Collections.Immutable;
using Dloizides.Analyzers.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Dloizides.Analyzers.Tests;

internal static class OneLineReturnRunner
{
    public static string InMethod(string body) =>
        "namespace Sample\n{\n    public sealed class Job\n    {\n        public int Run(int a, int b)\n        {\n"
        + body
        + "\n            return 0;\n        }\n    }\n}\n";

    public static async Task<IReadOnlyList<Diagnostic>> RunAsync(
        string source,
        string path = HouseRuleRunner.SamplePath,
        OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary,
        IReadOnlyDictionary<string, string?>? editorConfig = null)
    {
        using var workspace = new AdhocWorkspace();
        return await DiagnosticsAsync(Document(workspace, source, path, outputKind), editorConfig);
    }

    public static async Task<string> FixAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = Document(workspace, source, HouseRuleRunner.SamplePath, OutputKind.DynamicallyLinkedLibrary);
        var diagnostic = Assert.Single(await DiagnosticsAsync(document, editorConfig: null));
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None);
        await new OneLineReturnCodeFixProvider().RegisterCodeFixesAsync(context);
        var operation = Assert.Single(await Assert.Single(actions).GetOperationsAsync(CancellationToken.None));
        var changed = ((ApplyChangesOperation)operation).ChangedSolution.GetDocument(document.Id)!;
        return (await changed.GetTextAsync(CancellationToken.None)).ToString();
    }

    private static Document Document(AdhocWorkspace workspace, string source, string path, OutputKind outputKind) =>
        workspace.CurrentSolution
            .AddProject("Sample", "Sample", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(outputKind))
            .AddMetadataReferences(PatternRunner.References)
            .AddDocument("Sample.cs", SourceText.From(source), filePath: path);

    private static async Task<IReadOnlyList<Diagnostic>> DiagnosticsAsync(Document document, IReadOnlyDictionary<string, string?>? editorConfig)
    {
        var compilation = (await document.Project.GetCompilationAsync(CancellationToken.None))!;
        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var values = (editorConfig ?? ImmutableDictionary<string, string?>.Empty)
            .Where(entry => entry.Value is not null)
            .ToImmutableDictionary(entry => entry.Key, entry => entry.Value!);
        var options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty, new TreeOptionsProvider(values));
        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new OneLineReturnAnalyzer()), options)
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None);
    }
}
