using Microsoft.CodeAnalysis;

namespace Dloizides.Analyzers.Rules;

/// <summary>Diagnostic descriptors for the house comment standard.</summary>
public static class Descriptors
{
    public static readonly DiagnosticDescriptor StaleBaseline = new(
        "DLZ0019",
        "Baseline entry above the actual count",
        "'{0}' has {1} {2} violations but {3} allows {4}: lower the entry to {1}, or remove it at 0 (shrink-only baseline)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor BaselineOverCount = new(
        "DLZ0027",
        "Baselined file above its count",
        "'{0}' has {1} {2} violations but {3} allows {4}: fix {5} of those reported, most likely the ones in your change",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor MutableStatic = new(
        "DLZ0025",
        "No writable static state",
        "Static {0} '{1}' is writable: make it const or static readonly, or take the value through DI or IOptions<T> (MUTABLE-STATIC-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor StaticPure = new(
        "DLZ0026",
        "A static class holds only pure stateless code",
        "Static class '{0}' {1} through '{2}': move it into an injected service, or pass the value in as a parameter (STATIC-PURE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor SealedRecord = new(
        "DLZ0029",
        "A record nothing derives from is sealed",
        "Record '{0}' is not sealed and no record of this compilation derives from it: add 'sealed' (SEALED-RECORD-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink,
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    public static readonly DiagnosticDescriptor InterfaceMemberSummary = new(
        "DLZ0030",
        "Document the contract on the interface",
        "Public interface member '{0}' has no <summary>: the interface member carries the contract (DOC-CONTRACT-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor ImplementationSummary = new(
        "DLZ0030",
        "Document the contract on the interface",
        "'{0}' repeats the summary of '{1}.{0}': remove it or use <inheritdoc/> (DOC-CONTRACT-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor CatchScope = new(
        "DLZ0031",
        "A skip-and-continue catch never wraps a shared dependency",
        "This catch skips and continues inside a loop while its try awaits '{0}', a shared dependency: let that failure stop the loop, or catch only the per-item work (CATCH-SCOPE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor PairByKey = new(
        "DLZ0032",
        "Pair results to their inputs by key, never by position",
        "Zip pairs two sequences by position: pair by key (ToDictionary, Join), or suppress with a justification when both come from one source (PAIR-BY-KEY-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor NarrowOptions = new(
        "DLZ0033",
        "Take IOptions of the smallest settings section",
        "'{0}' reads only '{1}' of {2}: bind {3} and take IOptions<{3}> instead (NARROW-OPTIONS-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor ReadOnlyParameter = new(
        "DLZ0034",
        "A parameter the method only reads is a read-only type",
        "'{0}' is a List that is only read: declare it IReadOnlyList<{1}> (READONLY-PARAM-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor NarrowSettingsParameter = new(
        "DLZ0033",
        "Take the one settings value a method reads",
        "'{0}' reads only '{1}' of {2}: take that value instead of the whole {2} (NARROW-OPTIONS-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor DictionaryByValue = new(
        "DLZ0035",
        "Never search a dictionary through its values",
        "'{0}' searches a dictionary through its values: build the reverse lookup once (DICT-BY-VALUE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor NullForgiving = new(
        "DLZ0036",
        "No null-forgiving operator in production code",
        "The '!' null-forgiving operator hides a possible null: check it, or make the type non-nullable (NO-NULL-FORGIVE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor OneLineReturn = new(
        "DLZ0037",
        "Write a guard that only returns on one line",
        "Write this guard on one line without braces: if (condition) return value; (ONE-LINE-RETURN-1)",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor ExceptionFlow = new(
        "DLZ0028",
        "Never try/catch to test a parse",
        "Catching '{0}' only to fall back to a constant tests a parse with an exception: use TryParse (NO-EXCEPTION-FLOW-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor ReturnWithoutAwait = new(
        "DLZ0038",
        "Await a Task returned inside try or using",
        "'{0}' returns a Task without await inside {1}: the {1} ends before the Task does; write return await (AWAIT-IN-SCOPE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor AdjustWithoutAssumeUniversal = new(
        "DLZ0039",
        "AdjustToUniversal needs AssumeUniversal",
        "DateTimeStyles.AdjustToUniversal without AssumeUniversal reads a text with no offset as local time: add DateTimeStyles.AssumeUniversal (UTC-PARSE-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor BehaviourInData = new(
        "DLZ0040",
        "A record carries data, not callbacks",
        "'{0}' on record '{1}' is a delegate ({2}): a record carries data created with new; use an interface the owner implements and inject it (BEHAVIOUR-IN-DATA-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    private const string Category = "Maintainability";
    private const string HelpLink = "https://github.com/openmindednewby/Dloizides.Analyzers#readme";

    /// <summary>A line or block comment that is not a tool directive.</summary>
    public static readonly DiagnosticDescriptor NoComments = new(
        "DLZ0001",
        "Code must not contain comments",
        "Remove the comment: put the intent in a name and the business rule in a test name",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    /// <summary>A doc comment on a member that is not visible outside the assembly.</summary>
    public static readonly DiagnosticDescriptor DocCommentPublicOnly = new(
        "DLZ0002",
        "Doc comments are allowed on public members only",
        "Remove the doc comment from '{0}': it is not visible outside the assembly",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    /// <summary>A doc comment over the line caps, describing a call chain, or using a banned element.</summary>
    public static readonly DiagnosticDescriptor DocCommentShape = new(
        "DLZ0003",
        "Doc comments must be short",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    /// <summary>A test method whose name is not Method_Scenario_Expected.</summary>
    public static readonly DiagnosticDescriptor TestNameShape = new(
        "DLZ0004",
        "Test names must be Method_Scenario_Expected",
        "Rename '{0}' to Method_Scenario_Expected: 3 PascalCase parts, the Scenario starting With, When, Without or Given",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    /// <summary>A type in a namespace named after a technical type instead of a feature.</summary>
    public static readonly DiagnosticDescriptor FeatureFolders = new(
        "DLZ0005",
        "Organize code by feature, not by technical type",
        "'{0}' sits in the '{1}' namespace segment: organize by feature/use case (ARCH-VSA-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor LinqMethodSyntax = new(
        "DLZ0016",
        "Use LINQ method syntax",
        "Rewrite the query expression in method syntax: .Where(...), .Select(...) (LINQ-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor MemberOrder = new(
        "DLZ0017",
        "Members in access order",
        "{1} {2} '{0}' is above the more accessible {3} {2} '{4}': order each kind public, internal, protected internal, protected, private protected, private (MEMBER-ORDER-1)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor FileSize = new(
        "DLZ0018",
        "File stays under 300 lines",
        "'{0}' has {1} lines; keep it at or under {2} (FILE-SIZE-1: a file listed in file-size-baseline.txt may only shrink)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor ValidationDrift = new(
        "DLZ0024",
        "Shared field kinds use the shared rule",
        "'{0}' repeats a shared field rule with '{1}': use .{2}() from DLoizides.Validation (FORM-VALID-1, validation-drift-baseline.txt may only shrink)",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);
}
