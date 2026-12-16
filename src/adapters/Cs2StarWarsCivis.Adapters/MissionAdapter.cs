using System;
using System.Globalization;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Adapters
{
    /// <summary>Thin mission and IADS facade over the pinned Civis core.</summary>
    public sealed class MissionAdapter
    {
        public CivisCommandEnvelope BuildIssueOrder(uint unitId, UnitOrder order,
            long revision, long tick, string commandId)
        {
            if (string.IsNullOrWhiteSpace(commandId))
                throw new ArgumentException("commandId is required", nameof(commandId));
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "unit.issue_order",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = revision,
                RequestedTick = tick,
                UnitId = unitId,
                Order = order
            };
        }

        public bool LaunchMission(CivisWorldState world, uint unitId, UnitOrder mission)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!IsMission(mission)) return false;
            string reason;
            return AirCombatEngine.LaunchSortie(world, unitId, mission, out reason);
        }

        public CivisCommandEnvelope BuildAirspaceTreaty(uint granter, uint grantee,
            long revision, long tick, string commandId)
        {
            if (string.IsNullOrWhiteSpace(commandId))
                throw new ArgumentException("commandId is required", nameof(commandId));
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "diplomacy.propose_treaty",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = revision,
                RequestedTick = tick,
                SourcePolityId = granter,
                TargetPolityId = grantee,
                TreatyType = TreatyType.Airspace,
                AirspaceAccess = true
            };
        }

        public IadsEngagementResult EvaluateIads(CivisWorldState world, uint defender,
            uint batterySite, uint aircraft, int samDamageBp, int countermeasures)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            return AirCombatEngine.EvaluateIadsEngagement(world, defender, batterySite,
                aircraft, samDamageBp, countermeasures);
        }

        public static string BuildIssueOrderCommandId(uint unitId, UnitOrder order)
        {
            return string.Concat("p33.mission.", unitId.ToString(CultureInfo.InvariantCulture), ".",
                ((int)order).ToString(CultureInfo.InvariantCulture));
        }

        private static bool IsMission(UnitOrder order)
        {
            return order == UnitOrder.CAP || order == UnitOrder.CAS || order == UnitOrder.SEAD
                || order == UnitOrder.Strike || order == UnitOrder.Recon;
        }
    }
}
