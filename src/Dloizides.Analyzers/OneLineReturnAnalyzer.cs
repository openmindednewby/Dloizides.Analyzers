using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Dloizides.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Dloizides.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OneLineReturnAnalyzer : DiagnosticAnalyzer
{
    private const string MaxLineLengthKey = "max_line_length";
    private const int DefaultMaxLineLength = 120;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptors.OneLineReturn);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.IfStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var guard = (IfStatementSyntax)context.Node;
        var path = guard.SyntaxTree.FilePath;
        if (GeneratedPath.IsMatch(path) || CommentTrivia.IsExcludedPath(path))
            return;
        if (!IsStandalone(guard) || BracedReturn(guard) is not { } returned || HasCommentOrDirective(guard))
            return;
        var text = guard.SyntaxTree.GetText(context.CancellationToken);
        var condition = TextSpan.FromBounds(guard.SpanStart, guard.CloseParenToken.Span.End);
        if (!IsOnOneLine(text, condition) || !IsOnOneLine(text, returned.Span))
            return;
        if (OneLineLength(text, guard, condition, returned) > MaxLineLength(context))
            return;
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.OneLineReturn, guard.IfKeyword.GetLocation()));
    }

    private static bool IsStandalone(IfStatementSyntax guard) =>
        guard.Else is null && guard.Parent is BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax;

    private static ReturnStatementSyntax? BracedReturn(IfStatementSyntax guard) =>
        guard.Statement is BlockSyntax { Statements.Count: 1 } block ? block.Statements[0] as ReturnStatementSyntax : null;

    private static bool HasCommentOrDirective(IfStatementSyntax guard) =>
        guard.DescendantTrivia()
            .Where(trivia => guard.Span.Contains(trivia.Span))
            .Any(trivia => !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia));

    private static bool IsOnOneLine(SourceText text, TextSpan span)
    {
        var lines = text.Lines.GetLinePositionSpan(span);
        return lines.Start.Line == lines.End.Line;
    }

    private static int OneLineLength(SourceText text, IfStatementSyntax guard, TextSpan condition, ReturnStatementSyntax returned)
    {
        var before = guard.SpanStart - text.Lines.GetLineFromPosition(guard.SpanStart).Start;
        var after = text.ToString(TextSpan.FromBounds(guard.Span.End, text.Lines.GetLineFromPosition(guard.Span.End).End)).TrimEnd();
        return before + condition.Length + 1 + returned.Span.Length + after.Length;
    }

    private static int MaxLineLength(SyntaxNodeAnalysisContext context)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Node.SyntaxTree);
        return options.TryGetValue(MaxLineLengthKey, out var value)
            && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var limit)
                ? limit
                : DefaultMaxLineLength;
    }
}
