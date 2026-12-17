using System;
using System.Collections.Generic;
using Cs2StarWarsCivis.Adapters;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.P3.Integration
{
    /// <summary>
    /// Cross-layer integration fixture: one world exercised through all three
    /// repo-owned adapters. P3.1 spawns themed factions, P3.2 dispatches convoy
    /// custody through a deterministic route, and P3.3 launches a mission and
    /// evaluates IADS. All state creation goes through envelopes admitted by
    /// the pinned core; custody/escrow/settlement and mission ROE stay core-owned.
    /// No game launch, no live evidence, no fourth domain or off-map shortcut.
    /// </summary>
    public static class Program
    {
        private const string CoreCommit = "86d59faf42308eed4c2e2cdfd28d262f6a5fd407";
        private static int _checks;

        public static int Main()
        {
            Console.WriteLine("core-reference=" + CoreCommit);
            TestCrossLayerWorld();
            TestNamingProfileIsPresentationOnly();
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P3.Integration checks=" + _checks);
            return 0;
        }

        private static void Assert(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException("ASSERTION FAILED: " + message);
        }

        private static void Admit(CivisWorldState world, CivisCommandEnvelope cmd, string label)
        {
            var r = world.AdmitAndApply(cmd);
            Assert(r.Status == CommandAdmissionStatus.Accepted,
                label + " admitted (reason=" + r.Reason + ")");
        }

        private static void TestCrossLayerWorld()
        {
            var world = new CivisWorldState { CurrentTick = 100 };
            var profile = new NamingProfile(NamingProfile.FindRepoRoot());
            var factions = new FactionAdapter(profile);
            var logistics = new LogisticsAdapter();
            var missions = new MissionAdapter();

            // P3.1: spawn two themed factions through the adapter; no units/weapons.
            var republic = new FactionDefinition
            {
                PolityId = 1, SiteId = 101, Archetype = FactionArchetype.Lord,
                NameKey = "polity", TileX = 3, TileY = 5
            };
            var separatist = new FactionDefinition
            {
                PolityId = 2, SiteId = 102, Archetype = FactionArchetype.Raider,
                NameKey = "polity", TileX = 4, TileY = 5
            };
            Admit(world, factions.BuildSpawnEnvelope(republic, world.Commands.Revision, world.CurrentTick), "spawn republic");
            Admit(world, factions.BuildSpawnEnvelope(separatist, world.Commands.Revision, world.CurrentTick), "spawn separatist");
            Assert(world.Polities.ContainsKey(1) && world.Polities.ContainsKey(2),
                "both faction polities created via P3.1 adapter envelopes");
            Assert(world.Units.Count == 0,
                "P3.1 spawns factions only: no units or weapons at this stage");

            // P3.2: destination site + route, then a supply dispatch into convoy custody.
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 50, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 60000, "integration_stock", 0);
            Admit(world, new CivisCommandEnvelope
            {
                CommandId = "int.dest", Type = "god.place_base_site", ActorKind = CommandActorKind.God,
                ExpectedRevision = world.Commands.Revision, RequestedTick = world.CurrentTick,
                SourcePolityId = 1, SiteId = 201, SiteType = SiteType.AuxBase,
                TileX = 9, TileY = 7, Name = "Site-201", PrefabId = "cs2:IndustrialManufacturing01"
            }, "destination site");
            world.Routes.AddEdge(LogisticsAdapter.BuildRouteEdgeId(101, 201), 101, 201, 1);
            var dispatch = logistics.DispatchSupply(republic, 201, "food", 10, world, world.Commands.Revision, world.CurrentTick);
            Assert(dispatch.Type == "logistics.dispatch_convoy" && world.Convoys.Count == 1,
                "P3.2 dispatch creates exactly one convoy in the shared world");
            uint convoyId = 0;
            foreach (uint id in world.Convoys.Keys) convoyId = id;
            var convoy = world.Convoys[convoyId];
            Assert(convoy.OwnerPolityId == 1 && convoy.OriginSiteId == 101 && convoy.DestSiteId == 201
                   && convoy.EscrowMinor == ConvoyService.QuoteEscrowMinor(1, 1),
                "convoy custody and escrow come from the pinned core");

            // P3.3: airfield + aircraft for the second polity, then sortie and IADS.
            Admit(world, new CivisCommandEnvelope
            {
                CommandId = "int.af2", Type = "god.place_base_site", ActorKind = CommandActorKind.God,
                ExpectedRevision = world.Commands.Revision, RequestedTick = world.CurrentTick,
                SourcePolityId = 2, SiteId = 140, SiteType = SiteType.Airfield,
                TileX = 12, TileY = 8, Name = "Airfield-140", PrefabId = "civis:Airfield01"
            }, "separatist airfield");
            Admit(world, new CivisCommandEnvelope
            {
                CommandId = "int.ac2", Type = "god.spawn_unit", ActorKind = CommandActorKind.God,
                ExpectedRevision = world.Commands.Revision, RequestedTick = world.CurrentTick,
                SourcePolityId = 2, UnitId = 5300, SiteId = 140,
                UnitClass = UnitClass.Fighter, TileX = 13, TileY = 9
            }, "separatist aircraft");
            Assert(missions.LaunchMission(world, 5300, UnitOrder.CAP),
                "P3.3 CAP sortie launches through the shared world");
            Assert(world.Units[5300].Order == UnitOrder.CAP,
                "sortie order applied to core unit state");
            Admit(world, new CivisCommandEnvelope
            {
                CommandId = "int.battery1", Type = "god.place_base_site", ActorKind = CommandActorKind.God,
                ExpectedRevision = world.Commands.Revision, RequestedTick = world.CurrentTick,
                SourcePolityId = 1, SiteId = 130, SiteType = SiteType.AuxBase,
                TileX = 11, TileY = 8, Name = "Battery-130", PrefabId = "civis:Airfield01"
            }, "republic battery site");
            // Explicit airspace authorization guarantees IADS holds fire (no shots).
            Admit(world, missions.BuildAirspaceTreaty(1, 2, world.Commands.Revision,
                world.CurrentTick, "int.airspace"), "airspace treaty 1 -> 2");
            var hold = missions.EvaluateIads(world, 1, 130, 5300, 2800, 0);
            Assert(!hold.Fired && hold.Reason == "roe-hold-fire",
                "IADS holds fire under airspace authorization (no shots), reason=" + hold.Reason);

            // Advance convoy through delivery; mission and convoy coexist in one world.
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[convoyId].Status == ConvoyStatus.Returning,
                "convoy settles on arrival while the sortie remains in the same world");
            Assert(world.Inventory.Available("food", "polity:1", "site:201") == 10,
                "cargo delivered at destination through core settlement");
            world.AssertAllInvariants();
        }

        private static void TestNamingProfileIsPresentationOnly()
        {
            var root = NamingProfile.FindRepoRoot();
            var starwars = new NamingProfile(root, "starwars");
            var generic = new NamingProfile(root, "generic");
            var def = new FactionDefinition
            {
                PolityId = 7, SiteId = 71, Archetype = FactionArchetype.Lord,
                NameKey = "polity", TileX = 3, TileY = 5
            };
            var a = new FactionAdapter(starwars).BuildSpawnEnvelope(def, 0, 100);
            var b = new FactionAdapter(generic).BuildSpawnEnvelope(def, 0, 100);
            Assert(a.CommandId == b.CommandId && a.PolityType == b.PolityType
                   && a.SiteId == b.SiteId && a.SourcePolityId == b.SourcePolityId,
                "naming profile changes labels only: identity and state fields are identical");
            Assert(a.Name != b.Name, "the two naming profiles resolve different display labels");
        }
    }
}
