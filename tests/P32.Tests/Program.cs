using System;
using System.Collections.Generic;
using System.IO;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.P32
{
    /// <summary>
    /// Standalone net8.0 checks for P3.2 convoy custody, escrow and FIFO behavior.
    /// The pinned Wsii.Civis.Core is the only state owner: polity and site state is
    /// created only through CivisCommandEnvelope + AdmitAndApply; convoys are
    /// dispatched only through envelope commands. No game launch or themed naming.
    /// </summary>
    public static class Program
    {
        private const string CoreCommit = "86d59faf42308eed4c2e2cdfd28d262f6a5fd407";
        private static int _checks;

        public static int Main()
        {
            Console.WriteLine("core-reference=" + CoreCommit);
            TestRouteNetworkAndQuote();
            TestSupplyEnvelopeDispatchAndEscrow();
            TestAdvanceTickMovementAndClosedEdgeHold();
            TestRerouteEscrowTopUp();
            TestInterdictionCustodyAndEscrowLoss();
            TestArrivalLedgerPostingsAndFifo();
            TestTradeDispatchAndArrival();
            TestMidTransitSaveLoadAndStrictTagMismatch();
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P32 checks=" + _checks);
            return 0;
        }

        private static void Assert(bool condition, string message)
        {
            _checks++;
            if (!condition)
            {
                throw new InvalidOperationException("ASSERTION FAILED: " + message);
            }
        }

        private static CivisCommandEnvelope Spawn(
            uint polityId, uint siteId, PolityType type, string commandId, long revision)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "god.spawn_polity",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = revision,
                RequestedTick = 0,
                SourcePolityId = polityId,
                SiteId = siteId,
                TileX = 3 + (int)polityId,
                TileY = 5,
                Name = "Polity-" + polityId,
                PolityType = type,
                PolityFlags = PolityFlags.AiEnabled | PolityFlags.TradeEnabled,
                PrefabId = "cs2:CityHall01"
            };
        }

        private static CivisCommandEnvelope Site(
            uint polityId, uint siteId, string commandId, long revision, int tileX)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "god.place_base_site",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = revision,
                RequestedTick = 0,
                SourcePolityId = polityId,
                SiteId = siteId,
                SiteType = SiteType.AuxBase,
                TileX = tileX,
                TileY = 7,
                Name = "Site-" + siteId,
                PrefabId = "cs2:IndustrialManufacturing01"
            };
        }

        private static CivisCommandEnvelope Dispatch(
            uint polityId, uint destSiteId, bool trade, string commandId, long revision, long tick)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "logistics.dispatch_convoy",
                ActorKind = CommandActorKind.Player,
                ExpectedRevision = revision,
                RequestedTick = tick,
                SourcePolityId = trade ? 1u : polityId,
                TargetPolityId = trade ? polityId : 0u,
                SiteId = polityId == 1 ? 101u : 102u,
                DestSiteId = destSiteId,
                GoodId = "food",
                Quantity = 10,
                IsTradeConvoy = trade
            };
        }

        // The pinned core admits logistics.dispatch_convoy as a protocol command but
        // does not apply it in AdmitAndApply. Dispatch through the real service using
        // only fields from the admitted envelope, so no state is mutated outside the
        // command boundary.
        private static void DispatchSupply(CivisWorldState world, CivisCommandEnvelope cmd)
        {
            Admit(world, cmd, "supply dispatch envelope");
            ConvoyService.DispatchSupplyConvoy(world, cmd.SourcePolityId, cmd.SiteId,
                cmd.DestSiteId, cmd.GoodId, cmd.Quantity);
        }

        private static void DispatchTrade(CivisWorldState world, CivisCommandEnvelope cmd)
        {
            Admit(world, cmd, "trade dispatch envelope");
            ConvoyService.DispatchTradeConvoy(world, cmd.SourcePolityId, cmd.TargetPolityId,
                cmd.SiteId, cmd.DestSiteId, cmd.GoodId, cmd.Quantity);
        }

        private static void Admit(CivisWorldState world, CivisCommandEnvelope cmd, string label)
        {
            var result = world.AdmitAndApply(cmd);
            Assert(result.Status == CommandAdmissionStatus.Accepted,
                label + " admitted (status=" + result.Status + ", reason=" + result.Reason + ")");
        }

        private static uint ConvoyId(CivisWorldState world, string label)
        {
            uint found = 0u;
            foreach (uint id in world.Convoys.Keys)
            {
                if (found != 0u) throw new InvalidOperationException(label + ": more than one convoy");
                found = id;
            }
            Assert(found != 0u, label + ": exactly one convoy");
            return found;
        }

        private static void TestRouteNetworkAndQuote()
        {
            var routes = new RouteNetwork();
            routes.AddEdge("edge-a", 100, 101, 2);
            routes.AddEdge("edge-b", 101, 102, 3);
            routes.AddEdge("edge-slow", 100, 101, 9);

            List<string> path;
            int ticks;
            Assert(routes.FindShortestPath(100, 101, out path, out ticks), "route between sites is found");
            Assert(path.Count == 1 && path[0] == "edge-a" && ticks == 2, "shortest path is the fast edge");
            Assert(!routes.FindShortestPath(101, 101, out _, out _), "same-site path is not a route");

            routes.SetEdgeClosed("edge-a", true);
            Assert(routes.Edges["edge-a"].IsClosed && routes.Edges["edge-a#rev"].IsClosed,
                "closing an edge closes its reverse edge too");
            Assert(routes.FindShortestPath(100, 101, out path, out ticks)
                   && ticks == 9 && path[0] == "edge-slow",
                "closed edge is excluded from routing");
            routes.SetEdgeClosed("edge-a", false);
            Assert(!routes.Edges["edge-a"].IsClosed && routes.FindShortestPath(100, 101, out path, out ticks)
                   && ticks == 2, "reopened edge is used again");

            Assert(ConvoyService.QuoteEscrowMinor(1, 2) == 1000 + 2 * 200 + 2 * 2 * 100,
                "escrow quote is handling + fuel + driver wages");
            Assert(ConvoyService.QuoteEscrowMinor(2, 5) == 1000 + 2 * 2 * 200 + 2 * 5 * 100,
                "escrow quote scales with edges and ticks");
        }

        private static void TestSupplyEnvelopeDispatchAndEscrow()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-supply-spawn", 0), "supply spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Site(1, 201, "p32-supply-site", 1, 9), "supply destination site");
            world.Routes.AddEdge("edge-supply", 101, 201, 1);
            DispatchSupply(world, Dispatch(1, 201, false, "p32-supply-dispatch", 2, world.CurrentTick));

            uint id = ConvoyId(world, "supply dispatch");
            var convoy = world.Convoys[id];
            Assert(convoy.Kind == SliceConvoyKind.Supply, "supply dispatch kind comes from the envelope");
            Assert(convoy.OwnerPolityId == 1 && convoy.OriginSiteId == 101 && convoy.DestSiteId == 201,
                "convoy custody is keyed by opaque numeric ids");
            Assert(convoy.Status == ConvoyStatus.InTransit, "dispatch starts in transit");
            Assert(convoy.EscrowMinor == ConvoyService.QuoteEscrowMinor(1, 1), "escrow equals the real quote");
            Assert(world.Ledger.Balance("polity:1", "escrow") == convoy.EscrowMinor,
                "escrow balance is posted to the owner account");
            Assert(world.Ledger.Balance("polity:1", "cash")
                   == world.Polities[1].TreasuryMinor, "treasury mirrors the cash ledger balance");
            Assert(world.Ledger.OwnerTotal("polity:1") == 0, "dispatch keeps the owner ledger zero-sum");
            Assert(world.Inventory.Available("food", "polity:1", "site:101") == 90,
                "custody leaves FIFO origin stock at 90 available");
            Assert(world.Inventory.Total("food") == 200, "dispatch conserves physical total");
            world.AssertAllInvariants();

            var replay = Dispatch(1, 201, false, "p32-supply-dispatch", world.Commands.Revision, world.CurrentTick);
            var replayResult = world.AdmitAndApply(replay);
            Assert(replayResult.Status == CommandAdmissionStatus.Replayed
                   && replayResult.Reason == "duplicate-id", "stable command id replays");
            Assert(world.Convoys.Count == 1, "replay does not create a second convoy");

            var stale = Dispatch(1, 201, false, "p32-supply-dispatch", 0, world.CurrentTick);
            stale.IsTradeConvoy = true;
            var staleResult = world.AdmitAndApply(stale);
            Assert(staleResult.Status == CommandAdmissionStatus.Rejected
                   && staleResult.Reason.StartsWith("payload-conflict:", StringComparison.Ordinal),
                "same command id with changed payload is rejected");
        }

        private static void TestAdvanceTickMovementAndClosedEdgeHold()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-move-spawn", 0), "movement spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Site(1, 201, "p32-move-site", 1, 9), "movement destination site");
            world.Routes.AddEdge("edge-move", 101, 201, 2);
            DispatchSupply(world, Dispatch(1, 201, false, "p32-move-dispatch", 2, world.CurrentTick));
            uint id = ConvoyId(world, "movement dispatch");

            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.InTransit
                   && world.Convoys[id].RemainingEdgeTicks == 1,
                "first tick consumes one edge tick, convoy stays in transit");

            world.Routes.SetEdgeClosed("edge-move", true);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Held
                   && world.Convoys[id].HoldTicks == 1
                   && world.Convoys[id].RemainingEdgeTicks == 1,
                "closed edge holds the convoy without burning remaining ticks");
            Assert(world.Inventory.Available("food", "polity:1", "site:201") == 0,
                "held convoy cargo has not arrived");

            world.Routes.SetEdgeClosed("edge-move", false);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Returning
                   && world.Convoys[id].CurrentEdgeIndex == 0,
                "reopened edge allows arrival and the return leg");
            Assert(world.Inventory.Available("food", "polity:1", "site:201") == 10,
                "arrived cargo is available at destination");
            world.AssertAllInvariants();
        }

        private static void TestRerouteEscrowTopUp()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-reroute-spawn", 0), "reroute spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Site(1, 201, "p32-reroute-hub", 1, 9), "reroute hub site");
            Admit(world, Site(1, 202, "p32-reroute-dest", 2, 10), "reroute destination site");
            world.Routes.AddEdge("edge-short", 101, 201, 1);
            world.Routes.AddEdge("edge-detour-a", 101, 202, 4);
            world.Routes.AddEdge("edge-detour-b", 202, 201, 4);
            DispatchSupply(world, Dispatch(1, 201, false, "p32-reroute-dispatch", 3, world.CurrentTick));
            uint id = ConvoyId(world, "reroute dispatch");
            long originalEscrow = world.Convoys[id].EscrowMinor;
            long cashBefore = world.Ledger.Balance("polity:1", "cash");
            world.CurrentTick = 1;

            world.Routes.SetEdgeClosed("edge-short", true);
            bool rerouted = ConvoyService.RerouteConvoy(world, id);
            Assert(rerouted, "closed direct edge is rerouted through the open detour");
            var convoy = world.Convoys[id];
            Assert(convoy.RouteEdgeIds.Count == 2, "new route uses two edges");
            Assert(convoy.EscrowMinor == ConvoyService.QuoteEscrowMinor(2, 8),
                "rerouted escrow matches the new quote");
            Assert(convoy.EscrowMinor > originalEscrow, "longer detour costs more escrow");
            Assert(world.Ledger.Balance("polity:1", "cash") == cashBefore - (convoy.EscrowMinor - originalEscrow),
                "escrow top-up is debited from cash exactly once");
            Assert(world.Ledger.Balance("polity:1", "escrow") == convoy.EscrowMinor,
                "escrow account holds the top-up");
            Assert(convoy.Status == ConvoyStatus.InTransit && convoy.CurrentEdgeIndex == 0,
                "reroute restarts transit at the new first edge");
            world.AssertAllInvariants();
        }

        private static void TestInterdictionCustodyAndEscrowLoss()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-interdict-spawn", 0), "interdiction spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Spawn(2, 102, PolityType.Lord, "p32-interdict-attacker", 1), "interdictor spawn");
            Admit(world, Site(1, 202, "p32-interdict-dest", 2, 9), "interdiction destination site");
            world.Routes.AddEdge("edge-interdict", 101, 202, 3);
            DispatchSupply(world, Dispatch(1, 202, false, "p32-interdict-dispatch", 3, world.CurrentTick));
            uint id = ConvoyId(world, "interdiction dispatch");
            long escrowBefore = world.Ledger.Balance("polity:1", "escrow");
            Assert(world.Inventory.Total("food") == 200, "cargo exists before interdiction");

            bool interdicted = ConvoyService.InterdictConvoy(world, id, 2);
            Assert(interdicted, "in-transit convoy is interdicted");
            var convoy = world.Convoys[id];
            Assert(convoy.Status == ConvoyStatus.Interdicted, "interdicted status is recorded");
            Assert(convoy.EscrowMinor == 0, "convoy escrow is cleared on loss");
            Assert(world.Ledger.Balance("polity:1", "escrow") == 0
                   && escrowBefore > 0, "owner escrow balance is posted away");
            Assert(world.Inventory.Available("food", "polity:1", "site:101") == 90,
                "origin stock remains depleted");
            Assert(world.Inventory.Total("food") == 190, "lost custody cargo is removed from inventory");
            bool foundEvent = false;
            foreach (string e in world.Events)
            {
                if (e.StartsWith("logistics.convoy.interdicted.v1:" + id + ":by:2", StringComparison.Ordinal))
                {
                    foundEvent = true;
                }
            }
            Assert(foundEvent, "interdiction is recorded in the world event log");
            Assert(!ConvoyService.InterdictConvoy(world, id, 2), "interdiction is not repeatable");
            world.AssertAllInvariants();
        }

        private static void TestArrivalLedgerPostingsAndFifo()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-arrival-spawn", 0), "arrival spawn");
            Admit(world, Site(1, 201, "p32-arrival-site", 1, 9), "arrival destination site");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 50, 1200, 0);
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 30, 900, 1);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 50 * 1200 + 30 * 900, "test_stock", 0);
            long bookBefore = world.Ledger.Balance("polity:1", "inventory");
            long valueBefore = world.Inventory.ValueMinor("polity:1");
            Assert(bookBefore == valueBefore, "FIFO lot value matches the inventory book before dispatch");
            Assert(world.Inventory.FifoOrder("food", "polity:1", "site:101")[0].ReceiptTick == 0,
                "earlier receipt tick is first in FIFO order");

            world.Routes.AddEdge("edge-arrival", 101, 201, 1);
            DispatchSupply(world, Dispatch(1, 201, false, "p32-arrival-dispatch", 2, world.CurrentTick));
            uint id = ConvoyId(world, "arrival dispatch");
            long escrow = world.Convoys[id].EscrowMinor;
            Assert(world.Inventory.Available("food", "polity:1", "site:101") == 70,
                "origin stock after two FIFO lots is 70 available");
            Assert(world.Inventory.FifoOrder("food", "polity:1", "site:101")[0].UnitCostMinor == 1200,
                "older cheaper lot is consumed first");

            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Returning, "cargo arrives after the final edge tick");
            Assert(world.Ledger.Balance("polity:1", "escrow") == 0, "escrow is cleared at settlement");
            Assert(world.Ledger.Balance("polity:1", "expense") >= escrow,
                "settlement posts an expense for the escrow amount");
            Assert(world.Ledger.OwnerTotal("polity:1") == 0, "arrival keeps the owner ledger zero-sum");
            Assert(world.Inventory.Total("food", "site:201") == 10, "ten units arrive at destination");
            Assert(world.Inventory.ValueMinor("polity:1") == valueBefore,
                "book-to-lot inventory value is conserved through transit");
            Assert(world.Ledger.Balance("polity:1", "inventory") == valueBefore,
                "inventory book matches conserved lot value after arrival");
            bool settled = false;
            foreach (var post in world.Ledger.Postings)
            {
                if (post.Memo == "supply_settled:" + id && post.AmountMinor == escrow)
                {
                    settled = true;
                }
            }
            Assert(settled, "supply settlement posting names the convoy id");
            world.AssertAllInvariants();
        }

        private static void TestTradeDispatchAndArrival()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-trade-seller", 0), "trade seller spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Spawn(2, 102, PolityType.Lord, "p32-trade-buyer", 1), "trade buyer spawn");
            var treaty = new CivisCommandEnvelope
            {
                CommandId = "p32-trade-treaty",
                Type = "diplomacy.propose_treaty",
                ExpectedRevision = world.Commands.Revision,
                RequestedTick = world.CurrentTick,
                SourcePolityId = 1,
                TargetPolityId = 2,
                TreatyType = TreatyType.Trade
            };
            Admit(world, treaty, "trade treaty");
            world.Routes.AddEdge("edge-trade", 101, 102, 2);
            var tradeCmd = Dispatch(2, 102, true, "p32-trade-dispatch", world.Commands.Revision, world.CurrentTick);
            tradeCmd.SourcePolityId = 1;
            tradeCmd.TargetPolityId = 2;
            tradeCmd.SiteId = 101;
            DispatchTrade(world, tradeCmd);
            uint id = ConvoyId(world, "trade dispatch");
            var convoy = world.Convoys[id];
            Assert(convoy.Kind == SliceConvoyKind.Trade && convoy.CounterpartyPolityId == 2,
                "trade convoy records seller and buyer from the envelope");
            Assert(world.Ledger.Balance("polity:2", "escrow") == convoy.EscrowMinor,
                "buyer funds trade escrow");
            Assert(world.Inventory.Available("food", "polity:1", "site:101") == 90,
                "seller stock moves to convoy custody");

            ConvoyService.AdvanceTick(world);
            ConvoyService.AdvanceTick(world);
            Assert(world.Convoys[id].Status == ConvoyStatus.Returning, "trade convoy arrives after two ticks");
            Assert(world.Ledger.Balance("polity:2", "escrow") == 0, "buyer escrow clears at trade arrival");
            Assert(world.Inventory.Available("food", "polity:2", "site:102") == 10,
                "buyer receives the trade cargo at destination");
            Assert(world.Ledger.OwnerTotal("polity:1") == 0 && world.Ledger.OwnerTotal("polity:2") == 0,
                "both trade owners remain zero-sum");
            bool exported = false;
            foreach (var post in world.Ledger.Postings)
            {
                if (post.Memo == "trade_export:" + id)
                {
                    exported = true;
                }
            }
            Assert(exported, "trade export posting names the convoy id");
            world.AssertAllInvariants();
        }

        private static void TestMidTransitSaveLoadAndStrictTagMismatch()
        {
            var world = new CivisWorldState();
            Admit(world, Spawn(1, 101, PolityType.Lord, "p32-save-spawn", 0), "save spawn");
            world.Inventory.Add("polity:1", "site:101", "site:101", "food", 100, 1200, 0);
            world.Ledger.Post("polity:1", "inventory", "opening_equity", 100 * 1200, "test_stock", 0);
            Admit(world, Site(1, 201, "p32-save-site", 1, 9), "save destination site");
            world.Routes.AddEdge("edge-save", 101, 201, 3);
            DispatchSupply(world, Dispatch(1, 201, false, "p32-save-dispatch", 2, world.CurrentTick));
            uint id = ConvoyId(world, "save dispatch");
            ConvoyService.AdvanceTick(world);
            world.CurrentTick = 1;

            using (var stream = new MemoryKeyedStream())
            {
                world.Save(stream);
                stream.ResetForRead();
                var restored = CivisWorldState.Load(stream);
                Assert(restored.CurrentTick == world.CurrentTick, "save/load preserves current tick");
                Assert(restored.Convoys.ContainsKey(id), "mid-transit convoy survives save/load");
                var original = world.Convoys[id];
                var copy = restored.Convoys[id];
                Assert(copy.Status == original.Status
                       && copy.CurrentEdgeIndex == original.CurrentEdgeIndex
                       && copy.RemainingEdgeTicks == original.RemainingEdgeTicks
                       && copy.EscrowMinor == original.EscrowMinor
                       && copy.RouteEdgeIds.Count == original.RouteEdgeIds.Count,
                    "convoy custody, escrow and route state survive the roundtrip");
                Assert(restored.Ledger.Balance("polity:1", "escrow") == original.EscrowMinor,
                    "escrow ledger balance survives the roundtrip");
                Assert(restored.Inventory.Total("food") == world.Inventory.Total("food"),
                    "physical FIFO total survives the roundtrip");
                Assert(restored.Routes.Edges.Count == world.Routes.Edges.Count,
                    "route network survives the roundtrip");
                restored.AssertAllInvariants();
            }

            KeyedCodec.StrictTagMismatch = false;
            try
            {
                using (var stream = new MemoryKeyedStream())
                {
                    var root = new KeyedBlockWriter();
                    root.WriteInt32("field", 7);
                    root.FlushTo(stream);
                    stream.ResetForRead();
                    var block = KeyedBlockReader.ReadFrom(stream);
                    string unused;
                    Assert(block.TryGetString("field", out unused) == false,
                        "relaxed mode skips a key whose stored tag differs");
                }
            }
            finally
            {
                KeyedCodec.StrictTagMismatch = true;
            }

            using (var stream = new MemoryKeyedStream())
            {
                var root = new KeyedBlockWriter();
                root.WriteInt32("field", 7);
                root.FlushTo(stream);
                stream.ResetForRead();
                var block = KeyedBlockReader.ReadFrom(stream);
                bool threw = false;
                try
                {
                    string unused;
                    block.TryGetString("field", out unused);
                }
                catch (InvalidDataException)
                {
                    threw = true;
                }
                Assert(threw, "strict tag mismatch rejects a wrong-typed keyed field");
            }
            world.AssertAllInvariants();
        }
    }
}
