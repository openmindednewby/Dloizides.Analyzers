using System.Diagnostics;
using System.Reflection;

namespace Dloizides.Analyzers.Tests;

public sealed class DryCopiesTargetsTests : IDisposable
{
    private const int MsBuildTimeoutMs = 120_000;
    private const string StepLine = "duplicate check (DRY step)";

    private readonly string _root = Directory.CreateTempSubdirectory("dlz-dry-").FullName;

    [Fact]
    public async Task Build_WhenCheckFindsNewCopy_Fails()
    {
        WriteCheck("process.exit(1);");

        var run = await BuildAsync(string.Empty);

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains("COPY-ONCE-1: new copy found", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Build_WhenCheckCannotRun_WarnsAndPasses()
    {
        WriteCheck("process.exit(2);");

        var run = await BuildAsync(string.Empty);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("could not run (exit 2)", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Build_WithUnchangedInputsAfterPass_SkipsTheStep()
    {
        WriteCheck("process.exit(0);");
        var first = await BuildAsync(string.Empty);

        var second = await BuildAsync(string.Empty);

        Assert.Contains(StepLine, first.Output, StringComparison.Ordinal);
        Assert.True(second.ExitCode == 0, second.Output);
        Assert.DoesNotContain(StepLine, second.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Build_WithDryCheckSwitchedOff_LogsTheSkip()
    {
        WriteCheck("process.exit(1);");
        Directory.CreateDirectory(Path.Combine(_root, ".claude", "hooks"));

        var run = await BuildAsync("<DloizidesEnableDryCheck>false</DloizidesEnableDryCheck>");

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("skipped (DloizidesEnableDryCheck=false)", run.Output, StringComparison.Ordinal);
        Assert.Contains("DloizidesEnableDryCheck=false", File.ReadAllText(Path.Combine(_root, ".claude", "hooks", ".dry-skip.log")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Build_WithAbsoluteIntermediatePath_WritesTheStampThere()
    {
        WriteCheck("process.exit(0);");
        var intermediate = Directory.CreateDirectory(Path.Combine(_root, "abs-obj")).FullName;

        var run = await BuildAsync($"<BaseIntermediateOutputPath>{intermediate}/</BaseIntermediateOutputPath>");

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.True(File.Exists(Path.Combine(intermediate, "dloizides-dry.stamp")), run.Output);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string TargetsPath() =>
        Path.Combine(
            typeof(DryCopiesTargetsTests).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .First(attribute => string.Equals(attribute.Key, "BuildTransitivePath", StringComparison.Ordinal))
                .Value ?? string.Empty,
            "Dloizides.Analyzers.targets");

    private void WriteCheck(string body)
    {
        var scripts = Directory.CreateDirectory(Path.Combine(_root, "personalServerNotes", "scripts")).FullName;
        File.WriteAllText(Path.Combine(scripts, "check-duplication.mjs"), body + "\n");
    }

    private async Task<BuildRun> BuildAsync(string propertiesXml)
    {
        var app = Directory.CreateDirectory(Path.Combine(_root, "apps", "demo")).FullName;
        Directory.CreateDirectory(Path.Combine(app, "obj"));
        var project = Path.Combine(app, "probe.proj");
        var text = $"""
            <Project>
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <BaseIntermediateOutputPath>obj/</BaseIntermediateOutputPath>
                {propertiesXml}
              </PropertyGroup>
              <Import Project="{TargetsPath()}" />
              <Target Name="CoreCompile" />
              <Target Name="Build" />
            </Project>
            """;
        if (!File.Exists(project) || !string.Equals(File.ReadAllText(project), text, StringComparison.Ordinal))
        {
            File.WriteAllText(project, text);
        }

        var start = new ProcessStartInfo("dotnet", ["msbuild", project, "-t:Build", "-nologo", "-v:n"])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet msbuild did not start");
        using var timeout = new CancellationTokenSource(MsBuildTimeoutMs);
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return new BuildRun(process.ExitCode, await output + await error);
    }

    private sealed record BuildRun(int ExitCode, string Output);
}
