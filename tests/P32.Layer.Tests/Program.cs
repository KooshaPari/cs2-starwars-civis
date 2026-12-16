using System;
using System.Globalization;
using System.Text.Json;
using Cs2StarWarsCivis.Adapters;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.P32.Layer
{
    public static class Program
    {
        private static int _checks;

        public static int Main()
        {
            Assert(LogisticsAdapter.BuildRouteEdgeId(101, 201) == LogisticsAdapter.BuildRouteEdgeId(101, 201), "route edge id is stable");
            Assert(LogisticsAdapter.BuildRouteEdgeId(101, 201) != LogisticsAdapter.BuildRouteEdgeId(201, 101), "route edge id retains direction");
            TestSupplyLayer();
            TestArrivalSettlement();
            Assert(Snapshot(BuildSupplyWorld()) == Snapshot(BuildSupplyWorld()), "fresh identical runs serialize identical convoy snapshots");
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P32.Layer checks=" + _checks);
            return 0;
        }

        private static void TestSupplyLayer()
        {
            CivisWorldState world = BuildSupplyWorld();
            Assert(world.Convoys.Count == 1, "adapter dispatch creates exactly one convoy");
            var command = new LogisticsAdapter().DispatchSupply(Owner(), 201, "food", 10, world, world.Commands.Revision, world.CurrentTick);
            Assert(command.Type == "logistics.dispatch_convoy" && command.CommandId.StartsWith("p32.supply.", StringComparison.Ordinal), "dispatch envelope is admitted with supply identity");
            Assert(world.Convoys.Count == 2, "distinct command creates second convoy");
            var first = world.Convoys[FirstConvoyId(world)];
            Assert(first.OwnerPolityId == 1 && first.OriginSiteId == 101 && first.DestSiteId == 201, "convoy uses opaque ids from owner");
            Assert(first.EscrowMinor == ConvoyService.QuoteEscrowMinor(1, 2), "escrow equals core quote for route");
            Assert(world.Inventory.Available("food", "polity:1", "site:101") == 30, "FIFO origin stock moved into custody");
            var replay = world.AdmitAndApply(command);
            Assert(replay.Status == CommandAdmissionStatus.Replayed, "replaying command id is Replayed");
            Assert(world.Convoys.Count == 2, "replay creates no extra convoy");

            uint id = FirstConvoyId(world);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.InTransit && world.Convoys[id].RemainingEdgeTicks == 1, "advance tick moves convoy one edge tick");
            world.Routes.SetEdgeClosed(LogisticsAdapter.BuildRouteEdgeId(101, 201), true);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Held && world.Convoys[id].HoldTicks == 1, "closed edge holds convoy");
            world.AssertAllInvariants();
        }

        private static void TestArrivalSettlement()
        {
            CivisWorldState world = BuildSupplyWorld();
            uint id = FirstConvoyId(world);
            long escrow = world.Convoys[id].EscrowMinor;
            long ownerTotalBefore = world.Ledger.OwnerTotal("polity:1");
            ConvoyService.AdvanceTick(world);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Returning, "convoy settles on arrival");
            Assert(world.Ledger.Balance("polity:1", "escrow") == 0, "arrival clears escrow");
            Assert(world.Ledger.Balance("polity:1", "expense") >= escrow, "arrival books escrow settlement expense");
            Assert(ownerTotalBefore == 0 && world.Ledger.OwnerTotal("polity:1") == 0, "arrival ledger remains zero-sum");
            Assert(world.Inventory.Available("food", "polity:1", "site:201") == 10, "arrival transfers cargo to destination site");
            world.AssertAllInvariants();
        }

        private static CivisWorldState BuildSupplyWorld()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, "spawn-1", 0));
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 50, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 60000, "test_stock", 0);
            Admit(world, Site(1, 201, "site-201", 1));
            world.Routes.AddEdge(LogisticsAdapter.BuildRouteEdgeId(101, 201), 101, 201, 2);
            CivisCommandEnvelope cmd = Envelope(1, 101, 201, "food", 10, "fixture-dispatch", world.Commands.Revision, world.CurrentTick);
            Admit(world, cmd);
            ConvoyService.DispatchSupplyConvoy(world, cmd.SourcePolityId, cmd.SiteId, cmd.DestSiteId, cmd.GoodId, cmd.Quantity);
            return world;
        }

        private static string Snapshot(CivisWorldState world)
        {
            var options = new JsonSerializerOptions { IncludeFields = true };
            return JsonSerializer.Serialize(world.Convoys, options);
        }

        private static uint FirstConvoyId(CivisWorldState world)
        {
            uint result = uint.MaxValue;
            foreach (uint id in world.Convoys.Keys) if (id < result) result = id;
            return result;
        }

        private static FactionDefinition Owner() { return new FactionDefinition { PolityId = 1, SiteId = 101, Archetype = FactionArchetype.Lord, NameKey = "owner" }; }
        private static CivisCommandEnvelope Spawn(uint polity, uint site, string id, long revision)
        {
            return new CivisCommandEnvelope { CommandId = id, Type = "god.spawn_polity", ActorKind = CommandActorKind.God, ExpectedRevision = revision, RequestedTick = 0, SourcePolityId = polity, SiteId = site, TileX = (int)polity + 3, TileY = 5, Name = "P" + polity, PolityType = PolityType.Lord, PolityFlags = PolityFlags.AiEnabled | PolityFlags.TradeEnabled, PrefabId = "cs2:CityHall01" };
        }
        private static CivisCommandEnvelope Site(uint polity, uint site, string id, long revision)
        {
            return new CivisCommandEnvelope { CommandId = id, Type = "god.place_base_site", ActorKind = CommandActorKind.God, ExpectedRevision = revision, RequestedTick = 0, SourcePolityId = polity, SiteId = site, SiteType = SiteType.AuxBase, TileX = 9, TileY = 7, Name = "S" + site, PrefabId = "cs2:IndustrialManufacturing01" };
        }
        private static CivisCommandEnvelope Envelope(uint polity, uint origin, uint dest, string good, int quantity, string id, long revision, long tick)
        {
            return new CivisCommandEnvelope { CommandId = id, Type = "logistics.dispatch_convoy", ActorKind = CommandActorKind.Player, ExpectedRevision = revision, RequestedTick = tick, SourcePolityId = polity, SiteId = origin, DestSiteId = dest, GoodId = good, Quantity = quantity };
        }
        private static void Admit(CivisWorldState world, CivisCommandEnvelope cmd)
        {
            var result = world.AdmitAndApply(cmd);
            Assert(result.Status == CommandAdmissionStatus.Accepted, "admit " + cmd.CommandId + " (" + result.Status + ")");
        }
        private static void Assert(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException("ASSERTION FAILED: " + message);
        }
    }
}
