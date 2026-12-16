using System;
using System.Globalization;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Adapters
{
    /// <summary>Thin envelope adapter for core-owned convoy logistics.</summary>
    public sealed class LogisticsAdapter
    {
        public static string BuildRouteEdgeId(uint fromSite, uint toSite)
        {
            return string.Concat("p32.route.", fromSite.ToString(CultureInfo.InvariantCulture), ".", toSite.ToString(CultureInfo.InvariantCulture));
        }

        public CivisCommandEnvelope DispatchSupply(
            FactionDefinition owner, uint destSiteId, string goodId, int quantity,
            CivisWorldState world, long expectedRevision, long tick)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (world == null) throw new ArgumentNullException(nameof(world));
            CivisCommandEnvelope command = BuildEnvelope(owner, owner.PolityId, destSiteId,
                goodId, quantity, expectedRevision, tick, false);
            world.AdmitAndApply(command);
            ConvoyService.DispatchSupplyConvoy(world, command.SourcePolityId,
                command.SiteId, command.DestSiteId, command.GoodId, command.Quantity);
            return command;
        }

        public CivisCommandEnvelope DispatchTrade(
            FactionDefinition seller, uint buyerPolityId, uint destSiteId,
            string goodId, int quantity, CivisWorldState world,
            long expectedRevision, long tick)
        {
            if (seller == null) throw new ArgumentNullException(nameof(seller));
            if (world == null) throw new ArgumentNullException(nameof(world));
            CivisCommandEnvelope command = BuildEnvelope(seller, buyerPolityId, destSiteId,
                goodId, quantity, expectedRevision, tick, true);
            world.AdmitAndApply(command);
            ConvoyService.DispatchTradeConvoy(world, command.SourcePolityId,
                command.TargetPolityId, command.SiteId, command.DestSiteId,
                command.GoodId, command.Quantity);
            return command;
        }

        private static CivisCommandEnvelope BuildEnvelope(
            FactionDefinition owner, uint counterpartyPolityId, uint destSiteId,
            string goodId, int quantity, long expectedRevision, long tick, bool trade)
        {
            return new CivisCommandEnvelope
            {
                CommandId = string.Concat(trade ? "p32.trade." : "p32.supply.",
                    FactionAdapter.BuildCommandId(owner), ".", destSiteId.ToString(CultureInfo.InvariantCulture),
                    ".", goodId, ".", quantity.ToString(CultureInfo.InvariantCulture)),
                Type = "logistics.dispatch_convoy",
                ActorKind = CommandActorKind.Player,
                ExpectedRevision = expectedRevision,
                RequestedTick = tick,
                SourcePolityId = owner.PolityId,
                TargetPolityId = trade ? counterpartyPolityId : 0u,
                SiteId = owner.SiteId,
                DestSiteId = destSiteId,
                GoodId = goodId,
                Quantity = quantity,
                IsTradeConvoy = trade
            };
        }
    }
}
