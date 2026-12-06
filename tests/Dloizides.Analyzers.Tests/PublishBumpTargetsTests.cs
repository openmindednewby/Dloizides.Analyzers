using System.Diagnostics;

namespace Dloizides.Analyzers.Tests;

public class PublishBumpTargetsTests
{
    private const int PowerShellTimeoutMs = 60_000;
    private const string PropsFile = "Directory.Build.props";

    [Fact]
    public void DirectoryBuildProps_WhenShipped_EndsWithOneNewline()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot(), PropsFile));

        var ending = text[text.LastIndexOf("</Project>", StringComparison.Ordinal)..];

        Assert.Equal("</Project>\n", ending);
    }

    [Fact]
    public async Task SetVersionInPropsFile_WithBump_ChangesOnlyTheVersions()
    {
        var directory = Directory.CreateTempSubdirectory("publish-bump-").FullName;
        var props = Path.Combine(directory, PropsFile);
        File.WriteAllText(props, "<Project>\n  <PropertyGroup>\n    <Version>1.2.3</Version>\n    <AssemblyVersion>1.2.3.0</AssemblyVersion>\n    <FileVersion>1.2.3.0</FileVersion>\n  </PropertyGroup>\n</Project>\n");

        await RunSetVersion(props, "1.2.4");

        Assert.Equal("<Project>\n  <PropertyGroup>\n    <Version>1.2.4</Version>\n    <AssemblyVersion>1.2.4.0</AssemblyVersion>\n    <FileVersion>1.2.4.0</FileVersion>\n  </PropertyGroup>\n</Project>\n", File.ReadAllText(props));
    }

    private static async Task RunSetVersion(string props, string version)
    {
        var script = Path.Combine(RepoRoot(), "publish.ps1");
        var command = "$ast = [System.Management.Automation.Language.Parser]::ParseFile($env:BUMP_SCRIPT, [ref]$null, [ref]$null); "
            + "$fn = $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Set-VersionInPropsFile' }, $true) | Select-Object -First 1; "
            + ". ([scriptblock]::Create($fn.Extent.Text)); Set-VersionInPropsFile -PropsPath $env:BUMP_PROPS -Version $env:BUMP_VERSION";
        var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? "powershell" : "pwsh", ["-NoProfile", "-NonInteractive", "-Command", command])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["BUMP_SCRIPT"] = script;
        start.Environment["BUMP_PROPS"] = props;
        start.Environment["BUMP_VERSION"] = version;
        using var process = Process.Start(start) ?? throw new InvalidOperationException("powershell did not start");
        using var timeout = new CancellationTokenSource(PowerShellTimeoutMs);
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

        Assert.True(process.ExitCode == 0, await output + await error);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "publish.ps1")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("publish.ps1 not found above the test output");
    }
}
