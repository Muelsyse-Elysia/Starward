using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using System;

namespace Starward.RPC.GameInstall;

internal static class GameInstallIdentityValidator
{
    public static void ValidatePackageTaskIdentity(GameId gameId)
    {
        _ = GetCanonicalPackageTaskIdentity(gameId);
    }


    public static GameId GetCanonicalPackageTaskIdentity(GameId gameId)
    {
        ArgumentNullException.ThrowIfNull(gameId);

        if (GameId.FromGameBiz(gameId.GameBiz) is not null)
        {
            if (GameId.IsSupportedHoYoPlayGameId(gameId))
            {
                return gameId;
            }

            throw new InvalidOperationException($"Package task identity for {gameId.GameBiz} does not match the verified HoYoPlay game id.");
        }

        if (HypergryphGameRegistry.IsKnown(gameId.GameBiz))
        {
            if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.PackageMetadata))
            {
                throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameId.GameBiz}.");
            }
            HypergryphGameId hypergryphGameId = HypergryphGameId.FromGameBiz(gameId.GameBiz)
                ?? throw new NotSupportedException($"Hypergryph package metadata is not verified for {gameId.GameBiz}.");
            GameId expectedGameId = HypergryphGamePackageConverter.CreateGameId(hypergryphGameId);
            if (IsSameGameId(gameId, expectedGameId))
            {
                return expectedGameId;
            }

            throw new InvalidOperationException($"Package task identity for {gameId.GameBiz} does not match the verified Hypergryph game id.");
        }
        throw new NotSupportedException($"Package management is not supported for {gameId.GameBiz}.");
    }


    private static bool IsSameGameId(GameId actual, GameId expected)
    {
        return string.Equals(actual.Id, expected.Id, StringComparison.Ordinal)
            && string.Equals(actual.GameBiz.Value, expected.GameBiz.Value, StringComparison.Ordinal);
    }
}
