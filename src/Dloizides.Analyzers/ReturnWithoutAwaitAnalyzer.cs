using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Dloizides.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dloizides.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReturnWithoutAwaitAnalyzer : DiagnosticAnalyzer
{
    private const string TasksNamespace = "System.Threading.Tasks";

    private static readonly ImmutableHashSet<string> CompletedTaskMembers = ImmutableHashSet.Create(
        System.StringComparer.Ordinal,
        "CompletedTask",
        "FromResult",
        "FromException",
        "FromCanceled");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Descriptors.ReturnWithoutAwait);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ReturnStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var statement = (ReturnStatementSyntax)context.Node;
        if (statement.Expression is null || GeneratedPath.IsMatch(statement.SyntaxTree.FilePath))
            return;
        if (!IsPendingTask(context.SemanticModel, statement.Expression, context.CancellationToken))
            return;
        var scope = EnclosingScope(statement);
        if (scope is not null)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.ReturnWithoutAwait, statement.GetLocation(), statement.Expression.ToString(), scope));
    }

    private static bool IsPendingTask(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        var type = model.GetTypeInfo(expression, cancellationToken).Type;
        if (type is null || type.ContainingNamespace?.ToDisplayString() != TasksNamespace || type.Name is not ("Task" or "ValueTask"))
            return false;
        var symbol = model.GetSymbolInfo(expression, cancellationToken).Symbol;
        return expression is not DefaultExpressionSyntax
            && !expression.IsKind(SyntaxKind.DefaultLiteralExpression)
            && !(symbol is not null && CompletedTaskMembers.Contains(symbol.Name) && symbol.ContainingType?.ContainingNamespace?.ToDisplayString() == TasksNamespace);
    }

    private static string? EnclosingScope(SyntaxNode statement)
    {
        var child = statement;
        foreach (var ancestor in statement.Ancestors())
        {
            if (IsFunctionBoundary(ancestor))
                return null;
            var scope = ScopeOf(ancestor, child);
            if (scope is not null)
                return scope;
            child = ancestor;
        }

        return null;
    }

    private static string? ScopeOf(SyntaxNode ancestor, SyntaxNode child) =>
        ancestor switch
        {
            TryStatementSyntax tryStatement when child == tryStatement.Block => "try",
            TryStatementSyntax tryStatement when child is CatchClauseSyntax && tryStatement.Finally is not null => "try/finally",
            UsingStatementSyntax usingStatement when child == usingStatement.Statement => "using",
            BlockSyntax block when HasUsingDeclarationBefore(block, child) => "using",
            _ => null,
        };

    private static bool HasUsingDeclarationBefore(BlockSyntax block, SyntaxNode child) =>
        block.Statements
            .TakeWhile(statement => statement != child)
            .OfType<LocalDeclarationStatementSyntax>()
            .Any(declaration => declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword));

    private static bool IsFunctionBoundary(SyntaxNode node) =>
        node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or BaseMethodDeclarationSyntax or AccessorDeclarationSyntax;
}
