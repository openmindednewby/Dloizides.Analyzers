using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dloizides.Analyzers.Tests;

internal sealed class TreeOptionsProvider : AnalyzerConfigOptionsProvider
{
    private static readonly AnalyzerConfigOptions Empty = new DictionaryConfigOptions(ImmutableDictionary<string, string>.Empty);
    private readonly AnalyzerConfigOptions _treeOptions;

    public TreeOptionsProvider(ImmutableDictionary<string, string> treeValues) =>
        _treeOptions = new DictionaryConfigOptions(treeValues.WithComparers(AnalyzerConfigOptions.KeyComparer));

    public override AnalyzerConfigOptions GlobalOptions => Empty;

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _treeOptions;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => Empty;
}
