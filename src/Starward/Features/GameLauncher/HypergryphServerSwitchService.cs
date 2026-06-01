using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.Hypergryph;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

internal sealed class HypergryphServerSwitchService
{

    private readonly ILogger<HypergryphServerSwitchService> _logger;


    public HypergryphServerSwitchService(ILogger<HypergryphServerSwitchService> logger)
    {
        _logger = logger;
    }


    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateHardLink(string lpFileName, string lpExistingFileName, nint lpSecurityAttributes);


    public static bool IsSupported(GameBiz gameBiz)
    {
        return gameBiz.Value is
            GameBiz.arknights_cn or
            GameBiz.arknights_bilibili or
            GameBiz.endfield_cn or
            GameBiz.endfield_bilibili;
    }


    public LocalServerSwitchPlan? TryCreatePlan(GameBiz gameBiz, string? gameRootPath, string? payloadPath, string? expectedExecutablePath)
    {
        if (string.IsNullOrWhiteSpace(payloadPath))
        {
            return null;
        }
        return CreatePlan(gameBiz, gameRootPath, payloadPath, expectedExecutablePath);
    }


    public LocalServerSwitchPlan CreatePlan(GameBiz gameBiz, string? gameRootPath, string payloadPath, string? expectedExecutablePath)
    {
        if (!IsSupported(gameBiz))
        {
            throw new NotSupportedException($"{gameBiz} server switching is not supported.");
        }
        if (string.IsNullOrWhiteSpace(gameRootPath))
        {
            throw new DirectoryNotFoundException("Game root path is not configured.");
        }
        string gameRoot = NormalizeDirectoryPath(gameRootPath);
        string payloadRoot = NormalizeDirectoryPath(payloadPath);
        if (!Directory.Exists(gameRoot))
        {
            throw new DirectoryNotFoundException($"Game root path does not exist: {gameRoot}");
        }
        if (!Directory.Exists(payloadRoot))
        {
            throw new DirectoryNotFoundException($"Server switch payload path does not exist: {payloadRoot}");
        }
        if (IsSameOrSubPath(gameRoot, payloadRoot))
        {
            throw new InvalidOperationException("Server switch payload path must not be the game root or inside the game root.");
        }
        if (IsSameOrSubPath(payloadRoot, gameRoot))
        {
            throw new InvalidOperationException("Game root path must not be inside the server switch payload path.");
        }
        string? expectedExeName = null;
        if (!string.IsNullOrWhiteSpace(expectedExecutablePath))
        {
            string exePath = Path.GetFullPath(expectedExecutablePath);
            expectedExeName = Path.GetFileName(exePath);
            if (!File.Exists(exePath))
            {
                throw new FileNotFoundException("Expected game executable does not exist.", exePath);
            }
            if (!IsSameOrSubPath(gameRoot, exePath))
            {
                throw new InvalidOperationException("Expected game executable must be under the game root path.");
            }
        }

        List<LocalOverlayFile> files = [];
        foreach (string sourcePath in Directory.EnumerateFiles(payloadRoot, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(payloadRoot, sourcePath);
            if (Path.IsPathRooted(relativePath) || relativePath.StartsWith("..", StringComparison.Ordinal) || relativePath.Contains($"{Path.DirectorySeparatorChar}..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Invalid payload relative path: {relativePath}");
            }
            string targetPath = Path.GetFullPath(Path.Join(gameRoot, relativePath));
            if (!IsSameOrSubPath(gameRoot, targetPath))
            {
                throw new InvalidOperationException($"Payload file escapes game root: {relativePath}");
            }
            files.Add(new LocalOverlayFile
            {
                RelativePath = relativePath,
                SourcePath = Path.GetFullPath(sourcePath),
                TargetPath = targetPath,
                Size = new FileInfo(sourcePath).Length,
                TargetExists = File.Exists(targetPath),
            });
        }
        if (files.Count is 0)
        {
            throw new InvalidOperationException("Server switch payload path does not contain any files.");
        }

        return new LocalServerSwitchPlan
        {
            GameBiz = gameBiz,
            GameRootPath = gameRoot,
            PayloadPath = payloadRoot,
            ExpectedExecutableName = expectedExeName,
            Files = files,
            SameVolume = OnSameVolume(gameRoot, payloadRoot),
        };
    }


    public bool IsExpectedGameRunning(LocalServerSwitchPlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.ExpectedExecutableName))
        {
            return false;
        }
        string processName = Path.GetFileNameWithoutExtension(plan.ExpectedExecutableName);
        int currentSessionId = System.Diagnostics.Process.GetCurrentProcess().SessionId;
        return System.Diagnostics.Process.GetProcessesByName(processName).Any(x =>
        {
            try
            {
                return x.SessionId == currentSessionId && !x.HasExited;
            }
            catch
            {
                return false;
            }
            finally
            {
                x.Dispose();
            }
        });
    }


    public async Task<LocalServerSwitchResult> SwitchAsync(LocalServerSwitchPlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _logger.LogInformation(
            "Start Hypergryph local server switch for {GameBiz}: {FileCount} files, {TotalBytes} bytes, same volume: {SameVolume}",
            plan.GameBiz,
            plan.Files.Count,
            plan.TotalBytes,
            plan.SameVolume);

        bool usedCopyFallback = false;
        await Task.Run(() =>
        {
            foreach (LocalOverlayFile file in plan.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                bool copied = LinkOrCopyFile(file.SourcePath, file.TargetPath, plan.SameVolume);
                usedCopyFallback |= copied && plan.SameVolume;
            }
        }, cancellationToken);

        _logger.LogInformation(
            "Finished Hypergryph local server switch for {GameBiz}: {FileCount} files, copy fallback: {UsedCopyFallback}",
            plan.GameBiz,
            plan.Files.Count,
            usedCopyFallback);
        return new LocalServerSwitchResult
        {
            UsedCopyFallback = usedCopyFallback,
            FileCount = plan.Files.Count,
            TotalBytes = plan.TotalBytes,
        };
    }


    private static bool LinkOrCopyFile(string sourcePath, string targetPath, bool preferHardLink)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        string tempPath = Path.Join(Path.GetDirectoryName(targetPath), $".starward-switch-{Path.GetRandomFileName()}.tmp");
        try
        {
            if (preferHardLink && CreateHardLink(tempPath, sourcePath, 0))
            {
                File.Move(tempPath, targetPath, true);
                return false;
            }
            File.Copy(sourcePath, tempPath, true);
            File.Move(tempPath, targetPath, true);
            return true;
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch { }
        }
    }


    private static bool OnSameVolume(string pathA, string pathB)
    {
        string? rootA = Path.GetPathRoot(Path.GetFullPath(pathA));
        string? rootB = Path.GetPathRoot(Path.GetFullPath(pathB));
        return string.Equals(rootA, rootB, StringComparison.OrdinalIgnoreCase);
    }


    private static string NormalizeDirectoryPath(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }


    private static bool IsSameOrSubPath(string parentPath, string childPath)
    {
        string parent = Path.GetFullPath(parentPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string child = Path.GetFullPath(childPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return child.Equals(parent.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)
            || child.StartsWith(parent, StringComparison.OrdinalIgnoreCase);
    }

}


internal sealed record LocalServerSwitchPlan
{
    public required GameBiz GameBiz { get; init; }
    public required string GameRootPath { get; init; }
    public required string PayloadPath { get; init; }
    public string? ExpectedExecutableName { get; init; }
    public required IReadOnlyList<LocalOverlayFile> Files { get; init; }
    public required bool SameVolume { get; init; }
    public long TotalBytes => Files.Sum(x => x.Size);
    public int ExistingTargetFileCount => Files.Count(x => x.TargetExists);
}


internal sealed record LocalOverlayFile
{
    public required string RelativePath { get; init; }
    public required string SourcePath { get; init; }
    public required string TargetPath { get; init; }
    public long Size { get; init; }
    public bool TargetExists { get; init; }
}


internal sealed record LocalServerSwitchResult
{
    public bool UsedCopyFallback { get; init; }
    public int FileCount { get; init; }
    public long TotalBytes { get; init; }
}
