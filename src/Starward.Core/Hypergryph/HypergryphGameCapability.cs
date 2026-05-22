// 文件说明：HypergryphGameCapability Hypergryph 游戏能力声明，区分已验证与未验证功能。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Hypergryph;

public sealed record HypergryphGameCapability
{

    public bool PackageMetadata { get; init; }

    public bool PackageInstall { get; init; }

    public bool LauncherFeed { get; init; }

    public bool Repair { get; init; }

    public bool Predownload { get; init; }

    public bool AnnouncementWindow { get; init; }

    public bool AnnouncementRedDot { get; init; }


    public bool Has(HypergryphGameCapabilityKind kind)
    {
        return kind switch
        {
            HypergryphGameCapabilityKind.PackageMetadata => PackageMetadata,
            HypergryphGameCapabilityKind.PackageInstall => PackageInstall,
            HypergryphGameCapabilityKind.LauncherFeed => LauncherFeed,
            HypergryphGameCapabilityKind.Repair => Repair,
            HypergryphGameCapabilityKind.Predownload => Predownload,
            HypergryphGameCapabilityKind.AnnouncementWindow => AnnouncementWindow,
            HypergryphGameCapabilityKind.AnnouncementRedDot => AnnouncementRedDot,
            _ => false,
        };
    }

}


public enum HypergryphGameCapabilityKind
{
    PackageMetadata,
    PackageInstall,
    LauncherFeed,
    Repair,
    Predownload,
    AnnouncementWindow,
    AnnouncementRedDot,
}
