using System.Collections.Immutable;
using System.Linq;
using Dloizides.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dloizides.Analyzers;

/// <summary>Reports DLZ0025 for a writable static field or a static property with a setter, test assemblies included.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MutableStaticAnalyzer : DiagnosticAnalyzer
{
    /// <summary>File name of the shrink-only baseline that allows existing DLZ0025 hits per file.</summary>
    public const string BaselineFileName = "mutable-static-baseline.txt";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Descriptors.MutableStatic, Descriptors.StaleBaseline, Descriptors.BaselineOverCount);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var baseline = ViolationBaseline.From(start.Options.AdditionalFiles, BaselineFileName, Descriptors.MutableStatic.Id, start.CancellationToken);
            start.RegisterSemanticModelAction(model => Analyze(model, baseline));
        });
    }

    private static void Analyze(SemanticModelAnalysisContext context, ViolationBaseline baseline)
    {
        var tree = context.SemanticModel.SyntaxTree;
        var violations = tree.GetRoot(context.CancellationToken)
            .DescendantNodes()
            .Where(node => node is VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } or PropertyDeclarationSyntax)
            .Select(node => ToDiagnostic(context.SemanticModel.GetDeclaredSymbol(node, context.CancellationToken)))
            .OfType<Diagnostic>()
            .ToList();
        baseline.Report(tree, context.ReportDiagnostic, violations);
    }

    private static Diagnostic? ToDiagnostic(ISymbol? symbol) => symbol switch
    {
        IFieldSymbol { IsStatic: true, IsConst: false, IsReadOnly: false, IsImplicitlyDeclared: false } field => Create("field", field),
        IPropertySymbol { IsStatic: true, SetMethod: not null, IsImplicitlyDeclared: false } property => Create("property", property),
        _ => null,
    };

    private static Diagnostic Create(string kind, ISymbol symbol) =>
        Diagnostic.Create(Descriptors.MutableStatic, symbol.Locations[0], kind, symbol.Name);
}
