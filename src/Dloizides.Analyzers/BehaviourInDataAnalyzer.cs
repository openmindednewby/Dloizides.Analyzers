using System.Collections.Immutable;
using System.Linq;
using Dloizides.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dloizides.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BehaviourInDataAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Descriptors.BehaviourInData);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var record = (RecordDeclarationSyntax)context.Node;
        if (GeneratedPath.IsMatch(record.SyntaxTree.FilePath))
            return;
        foreach (var parameter in record.ParameterList?.Parameters ?? default)
            ReportIfDelegate(context, record, parameter.Type, parameter.Identifier);
        foreach (var property in record.Members.OfType<PropertyDeclarationSyntax>().Where(IsStored))
            ReportIfDelegate(context, record, property.Type, property.Identifier);
        foreach (var field in record.Members.OfType<FieldDeclarationSyntax>())
        {
            foreach (var variable in field.Declaration.Variables)
                ReportIfDelegate(context, record, field.Declaration.Type, variable.Identifier);
        }
    }

    private static void ReportIfDelegate(SyntaxNodeAnalysisContext context, RecordDeclarationSyntax record, TypeSyntax? typeSyntax, SyntaxToken name)
    {
        if (typeSyntax is null)
            return;
        var type = context.SemanticModel.GetTypeInfo(typeSyntax, context.CancellationToken).Type;
        if (type?.TypeKind == TypeKind.Delegate)
            context.ReportDiagnostic(Diagnostic.Create(Descriptors.BehaviourInData, name.GetLocation(), name.ValueText, record.Identifier.ValueText, type.ToDisplayString()));
    }

    private static bool IsStored(PropertyDeclarationSyntax property) =>
        property.ExpressionBody is null
        && property.AccessorList is not null
        && property.AccessorList.Accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null);
}
