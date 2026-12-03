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
    private const string TabWidthKey = "tab_width";
    private const string IndentSizeKey = "indent_size";
    private const int DefaultMaxLineLength = 120;
    private const int DefaultTabWidth = 4;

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
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(guard.SyntaxTree);
        var tabWidth = PositiveNumber(options, TabWidthKey) ?? PositiveNumber(options, IndentSizeKey) ?? DefaultTabWidth;
        var maxLineLength = PositiveNumber(options, MaxLineLengthKey) ?? DefaultMaxLineLength;
        if (Width(OneLineForm(text, guard, returned), tabWidth) > maxLineLength)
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
            .Any(trivia => !CommentTrivia.IsLayout(trivia));

    private static bool IsOnOneLine(SourceText text, TextSpan span)
    {
        var lines = text.Lines.GetLinePositionSpan(span);
        return lines.Start.Line == lines.End.Line;
    }

    private static string OneLineForm(SourceText text, IfStatementSyntax guard, ReturnStatementSyntax returned)
    {
        var lineStart = text.Lines.GetLineFromPosition(guard.SpanStart).Start;
        var lineEnd = text.Lines.GetLineFromPosition(guard.Span.End).End;
        var upToCondition = text.ToString(TextSpan.FromBounds(lineStart, guard.CloseParenToken.Span.End));
        var afterBlock = text.ToString(TextSpan.FromBounds(guard.Span.End, lineEnd)).TrimEnd();
        return upToCondition + " " + text.ToString(returned.Span) + afterBlock;
    }

    private static int Width(string line, int tabWidth) =>
        line.Aggregate(0, (column, character) => column + (character == '\t' ? tabWidth - (column % tabWidth) : 1));

    private static int? PositiveNumber(AnalyzerConfigOptions options, string key) =>
        options.TryGetValue(key, out var value)
        && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && number > 0
            ? number
            : null;
}
