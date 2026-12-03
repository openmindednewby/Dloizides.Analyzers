using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Dloizides.Analyzers.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(OneLineReturnCodeFixProvider))]
[Shared]
public sealed class OneLineReturnCodeFixProvider : CodeFixProvider
{
    public const string OneLineReturnId = "DLZ0037";
    private const string Title = "Write the guard on one line";

    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(OneLineReturnId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var guard = root?.FindToken(context.Span.Start).Parent as IfStatementSyntax;
        if (root is null || guard?.Statement is not BlockSyntax { Statements.Count: 1 } block)
            return;
        context.RegisterCodeFix(
            CodeAction.Create(Title, cancellationToken => FixAsync(context.Document, root, guard, block, cancellationToken), Title),
            context.Diagnostics);
    }

    private static Task<Document> FixAsync(Document document, SyntaxNode root, IfStatementSyntax guard, BlockSyntax block, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(guard, OneLine(guard, block))));
    }

    private static IfStatementSyntax OneLine(IfStatementSyntax guard, BlockSyntax block) =>
        guard
            .WithCloseParenToken(guard.CloseParenToken.WithTrailingTrivia(SyntaxFactory.Space))
            .WithStatement(block.Statements.Single().WithoutLeadingTrivia().WithTrailingTrivia(block.GetTrailingTrivia()));
}
