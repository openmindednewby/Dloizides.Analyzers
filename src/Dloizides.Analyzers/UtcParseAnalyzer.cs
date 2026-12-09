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
public sealed class UtcParseAnalyzer : DiagnosticAnalyzer
{
    private const int AdjustToUniversal = 16;
    private const int AssumeLocal = 32;
    private const int AssumeUniversal = 64;
    private const string StylesType = "System.Globalization.DateTimeStyles";

    private static readonly ImmutableHashSet<string> ParseMethods = ImmutableHashSet.Create(
        System.StringComparer.Ordinal,
        "Parse",
        "ParseExact",
        "TryParse",
        "TryParseExact");

    private static readonly ImmutableHashSet<string> DateTypes = ImmutableHashSet.Create(
        System.StringComparer.Ordinal,
        "System.DateTime",
        "System.DateTimeOffset");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Descriptors.AdjustWithoutAssumeUniversal);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.InvocationExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (GeneratedPath.IsMatch(invocation.SyntaxTree.FilePath) || !IsDateParse(context.SemanticModel, invocation, context.CancellationToken))
            return;
        var violation = invocation.ArgumentList.Arguments
            .FirstOrDefault(argument => AdjustsWithoutAssuming(context.SemanticModel, argument.Expression, context.CancellationToken));
        if (violation is not null)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.AdjustWithoutAssumeUniversal, violation.GetLocation()));
    }

    private static bool IsDateParse(SemanticModel model, InvocationExpressionSyntax invocation, CancellationToken cancellationToken) =>
        model.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
        && ParseMethods.Contains(method.Name)
        && DateTypes.Contains(method.ContainingType.ToDisplayString());

    private static bool AdjustsWithoutAssuming(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        if (model.GetTypeInfo(expression, cancellationToken).ConvertedType?.ToDisplayString() != StylesType)
            return false;
        var constant = model.GetConstantValue(expression, cancellationToken);
        if (!constant.HasValue || constant.Value is not int styles)
            return false;
        return (styles & AdjustToUniversal) != 0 && (styles & (AssumeUniversal | AssumeLocal)) == 0;
    }
}
