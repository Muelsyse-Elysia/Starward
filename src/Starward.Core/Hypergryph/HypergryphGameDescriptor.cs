// 文件说明：HypergryphGameDescriptor Hypergryph 游戏静态描述，集中记录平台身份与本地运行信息。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Hypergryph;

public sealed record HypergryphGameDescriptor
{

    public required GameBiz GameBiz { get; init; }

    public HypergryphLauncherIdentity? LauncherIdentity { get; init; }

    public HypergryphLocalGameIdentity? LocalIdentity { get; init; }

    public required HypergryphGameCapability Capability { get; init; }

}


public sealed record HypergryphLauncherIdentity
{

    public string LauncherApiBaseUrl { get; init; } = HypergryphClient.HypergryphLauncherApiBaseUrl;

    public required string AppCode { get; init; }

    public required int Channel { get; init; }

    public required int SubChannel { get; init; }

    public string? LauncherAppCode { get; init; }

    public int LauncherSubChannel { get; init; }

}


public sealed record HypergryphLocalGameIdentity
{

    public required string ExecutableName { get; init; }

    public string? DefaultInstallFolderName { get; init; }

}
