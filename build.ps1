param(
    [string] $Architecture = "x64",
    [string] $Version = "1.0.0",
    [string] $Output = "build/Starward"
)

$ErrorActionPreference = "Stop";

function Test-IsPathUnder {
    param(
        [string] $Path,
        [string] $Parent
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path).TrimEnd([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar)
    $fullParent = [System.IO.Path]::GetFullPath($Parent).TrimEnd([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar)
    return ($fullPath + [System.IO.Path]::DirectorySeparatorChar).StartsWith($fullParent + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)
}

function Clear-StarwardRuntimeData {
    param([string] $OutputRoot)

    $buildRoot = Join-Path $PSScriptRoot "build"
    if (-not (Test-IsPathUnder -Path $OutputRoot -Parent $buildRoot)) {
        Write-Warning "Skip runtime data cleanup because output path is outside repository build folder: $OutputRoot"
        return
    }

    $runtimeFiles = @(
        "config.ini",
        "StarwardDatabase.db",
        "StarwardDatabase.db-shm",
        "StarwardDatabase.db-wal"
    )
    foreach ($file in $runtimeFiles) {
        Remove-Item (Join-Path $OutputRoot $file) -Force -ErrorAction SilentlyContinue
    }

    $runtimeDirectories = @(
        ".cache",
        "DatabaseBackup",
        "Screenshots"
    )
    foreach ($directory in $runtimeDirectories) {
        Remove-Item (Join-Path $OutputRoot $directory) -Recurse -Force -ErrorAction SilentlyContinue
    }
}

$OutputFullPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
Clear-StarwardRuntimeData -OutputRoot $OutputFullPath

function Get-MSBuildPath {
    $msbuild = Get-Command "msbuild" -ErrorAction SilentlyContinue
    if ($msbuild) {
        return $msbuild.Source
    }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio/Installer/vswhere.exe"
    if (Test-Path $vswhere) {
        $path = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($path) {
            return $path
        }
    }

    throw "MSBuild was not found. Please install Visual Studio Build Tools with MSBuild and C++ workload."
}

dotnet publish src/Starward -c Release -r "win-$Architecture" -o (Join-Path $OutputFullPath "app-$Version") -p:Platform=$Architecture -p:Version=$Version;

$MSBuildPath = Get-MSBuildPath
& $MSBuildPath src/Starward.Launcher "-property:Configuration=Release;Platform=$Architecture;OutDir=$OutputFullPath\";

Set-Content (Join-Path $OutputFullPath "version.ini") -Value "exe_path=app-$Version\Starward.exe";

Remove-Item (Join-Path $OutputFullPath "Starward.pdb") -Force -ErrorAction SilentlyContinue;
