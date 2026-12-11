using System;
using System.Collections.Generic;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.P33
{
    /// <summary>
    /// Standalone net8.0 checks for P3.3 missions/IADS behavior. The pinned
    /// Wsii.Civis.Core commit is the only state owner: polity/site/unit state
    /// is created only through CivisCommandEnvelope + AdmitAndApply, and all
    /// mission/IADS mutations go through the real AirCombatEngine calls.
    /// No game launch, no themed naming, no off-map or shortcut tokens.
    /// </summary>
    public static class Program
    {
        private const string CoreCommit = "86d59faf42308eed4c2e2cdfd28d262f6a5fd407";
        private static int _checks;

        public static int Main()
        {
            Console.WriteLine("core-reference=" + CoreCommit);
            TestIssueOrderEnvelope();
            TestLaunchSortieAcceptedOrders();
            TestLaunchSortieRejectsInvalidOrder();
            TestHasAirspaceAuthorizationTreatyGate();
            TestIadsEngagementReasons();
            TestIadsDeterministicHitAndCountermeasure();
            TestResolveAirMissionDeterministic();
            TestRoeHoldFireViaDiplomaticStateRules();
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P33 checks=" + _checks);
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

        // ---------------------------------------------------------------
        // Envelope helpers. All state creation uses AdmitAndApply only.
        // ---------------------------------------------------------------
        private static CivisCommandEnvelope Envelope(
            string type, string commandId, long revision, long tick)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                ActorKind = CommandActorKind.God,
                Type = type,
                ExpectedRevision = revision,
                RequestedTick = tick
            };
        }

        private static long Admit(CivisWorldState world, CivisCommandEnvelope cmd, string label)
        {
            var result = world.AdmitAndApply(cmd);
            Assert(result.Status == CommandAdmissionStatus.Accepted,
                label + " admitted (reason=" + result.Reason + ")");
            return world.Commands.Revision;
        }

        private static uint SpawnPolity(CivisWorldState world, string commandId, long tick,
            uint polityId, uint siteId, PolityFlags flags)
        {
            var cmd = Envelope("god.spawn_polity", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = polityId;
            cmd.SiteId = siteId;
            cmd.TileX = 4 + (int)polityId;
            cmd.TileY = 6;
            cmd.Name = "Polity-" + polityId;
            cmd.PolityType = PolityType.Lord;
            cmd.PolityFlags = flags;
            cmd.PrefabId = "cs2:CityHall01";
            Admit(world, cmd, "spawn polity " + polityId);
            Assert(world.Polities.ContainsKey(polityId), "polity " + polityId + " created via AdmitAndApply");
            return polityId;
        }

        private static uint PlaceAirfield(CivisWorldState world, string commandId, long tick,
            uint polityId, uint siteId)
        {
            var cmd = Envelope("god.place_base_site", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = polityId;
            cmd.SiteId = siteId;
            cmd.SiteType = SiteType.Airfield;
            cmd.TileX = 6 + (int)(siteId % 50);
            cmd.TileY = 8;
            cmd.Name = "Airfield-" + siteId;
            cmd.PrefabId = "civis:Airfield01";
            Admit(world, cmd, "place airfield " + siteId);
            Assert(world.Sites.ContainsKey(siteId)
                   && world.Sites[siteId].Type == SiteType.Airfield
                   && world.Sites[siteId].OwnerPolityId == polityId,
                "airfield " + siteId + " created via AdmitAndApply");
            return siteId;
        }

        private static uint SpawnAircraft(CivisWorldState world, string commandId, long tick,
            uint polityId, uint unitId, uint homeSiteId, UnitClass cls)
        {
            var cmd = Envelope("god.spawn_unit", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = polityId;
            cmd.UnitId = unitId;
            cmd.SiteId = homeSiteId;
            cmd.UnitClass = cls;
            cmd.TileX = 10 + (int)(unitId % 50);
            cmd.TileY = 9;
            Admit(world, cmd, "spawn aircraft " + unitId);
            Assert(world.Units.ContainsKey(unitId)
                   && world.Units[unitId].Domain == Domain.Air
                   && world.Units[unitId].Class == cls,
                "aircraft " + unitId + " created via AdmitAndApply");
            return unitId;
        }

        private static uint SpawnGroundUnit(CivisWorldState world, string commandId, long tick,
            uint polityId, uint unitId)
        {
            var cmd = Envelope("god.spawn_unit", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = polityId;
            cmd.UnitId = unitId;
            cmd.UnitClass = UnitClass.Infantry;
            cmd.TileX = 12 + (int)(unitId % 50);
            cmd.TileY = 9;
            Admit(world, cmd, "spawn ground unit " + unitId);
            Assert(world.Units.ContainsKey(unitId) && world.Units[unitId].Domain == Domain.Land,
                "ground unit " + unitId + " created via AdmitAndApply");
            return unitId;
        }

        private static void IssueOrder(CivisWorldState world, string commandId, long tick,
            uint unitId, UnitOrder order)
        {
            var cmd = Envelope("unit.issue_order", commandId, world.Commands.Revision, tick);
            cmd.UnitId = unitId;
            cmd.Order = order;
            var result = world.AdmitAndApply(cmd);
            Assert(result.Status == CommandAdmissionStatus.Accepted,
                "unit.issue_order admitted for unit " + unitId + " (reason=" + result.Reason + ")");
        }

        private static void DeclareWar(CivisWorldState world, string commandId, long tick,
            uint attacker, uint defender)
        {
            var cmd = Envelope("diplomacy.declare_war", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = attacker;
            cmd.TargetPolityId = defender;
            Admit(world, cmd, "declare war " + attacker + " -> " + defender);
        }

        private static void ProposeAirspaceTreaty(CivisWorldState world, string commandId, long tick,
            uint granter, uint grantee)
        {
            var cmd = Envelope("diplomacy.propose_treaty", commandId, world.Commands.Revision, tick);
            cmd.SourcePolityId = granter;
            cmd.TargetPolityId = grantee;
            cmd.TreatyType = TreatyType.Airspace;
            cmd.AirspaceAccess = true;
            Admit(world, cmd, "airspace treaty " + granter + " -> " + grantee);
        }

        private static CivisWorldState NewWorld()
        {
            var world = new CivisWorldState();
            world.CurrentTick = 100;
            return world;
        }

        // ---------------------------------------------------------------
        // P3.3 missions: envelope order + sortie lifecycle
        // ---------------------------------------------------------------
        private static void TestIssueOrderEnvelope()
        {
            var world = NewWorld();
            uint owner = 1u, airfield = 120u, aircraft = 5200u;
            SpawnPolity(world, "p33-order-polity", 100, owner, 110, PolityFlags.InfiniteSupply);
            PlaceAirfield(world, "p33-order-airfield", 100, owner, airfield);
            SpawnAircraft(world, "p33-order-aircraft", 100, owner, aircraft, airfield, UnitClass.Fighter);

            Assert(world.Units[aircraft].Order == UnitOrder.Hold,
                "spawned aircraft starts on the real default Hold order");
            IssueOrder(world, "p33-order-cap", 100, aircraft, UnitOrder.CAP);
            Assert(world.Units[aircraft].Order == UnitOrder.CAP,
                "unit.issue_order via AdmitAndApply sets CAP order");

            var replay = Envelope("unit.issue_order", "p33-order-cap",
                world.Commands.Revision, 100);
            replay.UnitId = aircraft;
            replay.Order = UnitOrder.CAP;
            var replayResult = world.AdmitAndApply(replay);
            Assert(replayResult.Status == CommandAdmissionStatus.Replayed
                   && replayResult.Reason == "duplicate-id",
                "replaying stable CommandId returns Replayed/duplicate-id");

            var conflict = Envelope("unit.issue_order", "p33-order-cap",
                world.Commands.Revision, 100);
            conflict.UnitId = aircraft;
            conflict.Order = UnitOrder.Recon;
            var conflictResult = world.AdmitAndApply(conflict);
            Assert(conflictResult.Status == CommandAdmissionStatus.Rejected
                   && conflictResult.Reason.StartsWith("payload-conflict:", StringComparison.Ordinal),
                "same CommandId with changed payload is rejected as payload-conflict");

            IssueOrder(world, "p33-order-recon", 100, aircraft, UnitOrder.Recon);
            Assert(world.Units[aircraft].Order == UnitOrder.Recon,
                "a fresh stable CommandId applies the Recon order");
            world.AssertAllInvariants();
        }

        private static void TestLaunchSortieAcceptedOrders()
        {
            UnitOrder[] accepted = { UnitOrder.CAP, UnitOrder.CAS, UnitOrder.SEAD,
                                     UnitOrder.Strike, UnitOrder.Recon };
            int index = 0;
            foreach (UnitOrder mission in accepted)
            {
                var world = NewWorld();
                uint owner = 1u, airfield = 140u, aircraft = 5400u;
                SpawnPolity(world, "p33-launch-polity-" + index, 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                PlaceAirfield(world, "p33-launch-airfield-" + index, 100, owner, airfield);
                SpawnAircraft(world, "p33-launch-aircraft-" + index, 100, owner, aircraft,
                    airfield, UnitClass.Fighter);

                string reason;
                bool ok = AirCombatEngine.LaunchSortie(world, aircraft, mission, out reason);
                Assert(ok && reason == "ok", "LaunchSortie accepts " + mission + " with reason ok");
                Assert(world.Units[aircraft].Order == mission,
                    "LaunchSortie sets the " + mission + " order on the real unit");
                Assert(world.Units[aircraft].SupplyBp == 8500,
                    "LaunchSortie consumes exactly 1500 supplyBp for " + mission);
                Assert(world.Events.Contains("air.sortie.launched.v1:" + aircraft + ":" + mission),
                    "LaunchSortie emits the real launch event for " + mission);
                index++;
            }
        }

        private static void TestLaunchSortieRejectsInvalidOrder()
        {
            var world = NewWorld();
            uint owner = 1u, airfield = 160u, aircraft = 5500u;
            SpawnPolity(world, "p33-invalid-polity", 100, owner, 110, PolityFlags.InfiniteSupply);
            PlaceAirfield(world, "p33-invalid-airfield", 100, owner, airfield);
            SpawnAircraft(world, "p33-invalid-aircraft", 100, owner, aircraft, airfield,
                UnitClass.Fighter);

            UnitOrder before = world.Units[aircraft].Order;
            int supplyBefore = world.Units[aircraft].SupplyBp;
            string reason;
            bool ok = AirCombatEngine.LaunchSortie(world, aircraft, UnitOrder.Bombard, out reason);
            Assert(!ok && reason == "invalid-air-order",
                "LaunchSortie rejects a non-mission order with invalid-air-order");
            Assert(world.Units[aircraft].Order == before
                   && world.Units[aircraft].SupplyBp == supplyBefore,
                "invalid-air-order leaves order and supply untouched");
            Assert(world.Events.Count == 0, "invalid-air-order emits no launch event");

            ok = AirCombatEngine.LaunchSortie(world, 999999u, UnitOrder.CAP, out reason);
            Assert(!ok && reason == "missing-unit",
                "LaunchSortie rejects a missing aircraft with missing-unit");
            Assert(!AirCombatEngine.CanLaunchSortie(world, aircraft, out reason) == false
                   && reason == "ok",
                "CanLaunchSortie reports ok for a supplied owned airfield");
        }

        private static void TestHasAirspaceAuthorizationTreatyGate()
        {
            var world = NewWorld();
            uint defender = 1u, aircraftPolity = 2u;
            SpawnPolity(world, "p33-airspace-defender", 100, defender, 110, PolityFlags.None);
            SpawnPolity(world, "p33-airspace-aircraft", 100, aircraftPolity, 111, PolityFlags.None);

            Assert(AirCombatEngine.HasAirspaceAuthorization(world, defender, defender),
                "same polity is authorized by identity");
            Assert(!AirCombatEngine.HasAirspaceAuthorization(world, aircraftPolity, defender),
                "different polities have no airspace authorization by default");

            ProposeAirspaceTreaty(world, "p33-airspace-treaty", 100, defender, aircraftPolity);
            Assert(AirCombatEngine.HasAirspaceAuthorization(world, aircraftPolity, defender),
                "active Airspace treaty grants airspace authorization");
            Assert(AirCombatEngine.HasAirspaceAuthorization(world, defender, aircraftPolity),
                "the treaty relation is symmetric");
            Assert(!AirCombatEngine.HasAirspaceAuthorization(world, aircraftPolity, 9999u),
                "unrelated polity remains unauthorized");
        }

        // ---------------------------------------------------------------
        // P3.4 IADS: treaty gate, ROE and deterministic outcomes
        // ---------------------------------------------------------------
        private static void TestIadsEngagementReasons()
        {
            // battery-disabled: missing site with an explicit id.
            {
                var world = NewWorld();
                uint batteryOwner = 1u, attacker = 2u, airfield = 120u, aircraft = 5200u;
                SpawnPolity(world, "p33-iads-dis-polity", 100, batteryOwner, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-iads-dis-foe", 100, attacker, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-iads-dis-airfield", 100, attacker, airfield);
                SpawnAircraft(world, "p33-iads-dis-aircraft", 100, attacker, aircraft, airfield,
                    UnitClass.Fighter);
                var result = AirCombatEngine.EvaluateIadsEngagement(world, batteryOwner, 7777u,
                    aircraft);
                Assert(!result.Tracked && !result.Fired && result.Reason == "battery-disabled",
                    "missing battery site yields battery-disabled");
            }

            // friendly-aircraft: same polity owns battery and aircraft.
            {
                var world = NewWorld();
                uint owner = 1u, airfield = 130u, batterySite = 131u, aircraft = 5300u;
                SpawnPolity(world, "p33-iads-friendly-polity", 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                PlaceAirfield(world, "p33-iads-friendly-airfield", 100, owner, airfield);
                PlaceAirfield(world, "p33-iads-friendly-battery", 100, owner, batterySite);
                SpawnAircraft(world, "p33-iads-friendly-aircraft", 100, owner, aircraft,
                    airfield, UnitClass.Fighter);
                var result = AirCombatEngine.EvaluateIadsEngagement(world, owner, batterySite,
                    aircraft);
                Assert(result.Tracked && !result.Fired && result.Reason == "friendly-aircraft",
                    "same-polity aircraft yields friendly-aircraft");
                Assert(world.Units[aircraft].HealthBp == 10000,
                    "friendly-aircraft engagement does no damage");
            }

            // roe-hold-fire via an active Airspace treaty (HoldsFire or authorization).
            {
                var world = NewWorld();
                uint defender = 1u, attacker = 2u;
                uint airfield = 140u, batterySite = 141u, aircraft = 5400u;
                SpawnPolity(world, "p33-iads-roe-polity", 100, defender, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-iads-roe-foe", 100, attacker, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-iads-roe-airfield", 100, attacker, airfield);
                PlaceAirfield(world, "p33-iads-roe-battery", 100, defender, batterySite);
                SpawnAircraft(world, "p33-iads-roe-aircraft", 100, attacker, aircraft,
                    airfield, UnitClass.Fighter);
                ProposeAirspaceTreaty(world, "p33-iads-roe-treaty", 100, defender, attacker);
                var result = AirCombatEngine.EvaluateIadsEngagement(world, defender, batterySite,
                    aircraft);
                Assert(result.Tracked && !result.Fired && result.Reason == "roe-hold-fire",
                    "active airspace treaty yields roe-hold-fire");
                Assert(world.Events.Contains("air.iads.tracked.v1:" + defender + ":" + aircraft),
                    "roe-hold-fire still emits the real tracked event");
                Assert(world.Units[aircraft].HealthBp == 10000,
                    "roe-hold-fire does no damage");
            }

            // missing-or-destroyed-target: no unit under the given id.
            {
                var world = NewWorld();
                var result = AirCombatEngine.EvaluateIadsEngagement(world, 1u, 0u, 999999u);
                Assert(!result.Tracked && !result.Fired
                       && result.Reason == "missing-or-destroyed-target",
                    "missing target yields missing-or-destroyed-target");
            }
        }

        private static void TestIadsDeterministicHitAndCountermeasure()
        {
            // ActiveConflict + zero countermeasures: deterministic hit with damage.
            {
                var world = NewWorld();
                uint defender = 1u, attacker = 2u;
                uint airfield = 150u, batterySite = 151u, aircraft = 5500u;
                SpawnPolity(world, "p33-iads-hit-polity", 100, defender, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-iads-hit-foe", 100, attacker, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-iads-hit-airfield", 100, attacker, airfield);
                PlaceAirfield(world, "p33-iads-hit-battery", 100, defender, batterySite);
                SpawnAircraft(world, "p33-iads-hit-aircraft", 100, attacker, aircraft,
                    airfield, UnitClass.Fighter);
                DeclareWar(world, "p33-iads-hit-war", 100, attacker, defender);

                var result = AirCombatEngine.EvaluateIadsEngagement(world, defender, batterySite,
                    aircraft, 2800, 0);
                Assert(result.Tracked && result.Fired && result.TargetHit
                       && !result.CountermeasureEvaded && result.Reason == "hit",
                    "war + zero countermeasures yields a hit");
                Assert(result.DamageDealtBp == 2800
                       && world.Units[aircraft].HealthBp == 7200,
                    "hit applies exactly the supplied samDamageBp");
                Assert(world.Events.Contains("air.iads.engaged.v1:" + defender + ":" + aircraft),
                    "hit emits the real engaged event");
            }

            // Full countermeasures always evade; no health change.
            {
                var world = NewWorld();
                uint defender = 1u, attacker = 2u;
                uint airfield = 160u, batterySite = 161u, aircraft = 5600u;
                SpawnPolity(world, "p33-iads-evade-polity", 100, defender, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-iads-evade-foe", 100, attacker, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-iads-evade-airfield", 100, attacker, airfield);
                PlaceAirfield(world, "p33-iads-evade-battery", 100, defender, batterySite);
                SpawnAircraft(world, "p33-iads-evade-aircraft", 100, attacker, aircraft,
                    airfield, UnitClass.Fighter);
                DeclareWar(world, "p33-iads-evade-war", 100, attacker, defender);

                var result = AirCombatEngine.EvaluateIadsEngagement(world, defender, batterySite,
                    aircraft, 2800, 10000);
                Assert(result.Tracked && result.Fired && result.CountermeasureEvaded
                       && !result.TargetHit && result.Reason == "evaded-countermeasures",
                    "max countermeasures yield evaded-countermeasures");
                Assert(world.Units[aircraft].HealthBp == 10000,
                    "evaded engagement does no damage");
                Assert(world.Events.Contains("air.countermeasures.deployed.v1:" + aircraft),
                    "evasion emits the real countermeasures event");
            }
        }

        private static void TestResolveAirMissionDeterministic()
        {
            // CAP air-to-air: deterministic damage and ammo/supply consumption.
            {
                var world = NewWorld();
                uint owner = 1u, foe = 2u, airfield = 170u;
                uint aircraft = 5700u, target = 5701u;
                SpawnPolity(world, "p33-mission-cap-polity", 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-mission-cap-foe", 100, foe, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-mission-cap-airfield", 100, owner, airfield);
                SpawnAircraft(world, "p33-mission-cap-aircraft", 100, owner, aircraft,
                    airfield, UnitClass.Fighter);
                IssueOrder(world, "p33-mission-cap-order", 100, aircraft, UnitOrder.CAP);
                SpawnAircraft(world, "p33-mission-cap-target", 100, foe, target, 0u,
                    UnitClass.Fighter);
                DeclareWar(world, "p33-mission-cap-war", 100, owner, foe);

                var result = AirCombatEngine.ResolveAirMission(world, aircraft, target, 0u);
                Assert(result.Executed && result.Reason == "ok" && result.DamageDealtBp == 3500,
                    "CAP mission executes with deterministic 3500bp damage");
                Assert(world.Units[target].HealthBp == 6500,
                    "CAP damage is applied to the real target unit");
                Assert(world.Units[aircraft].AmmoBp == 7500
                       && world.Units[aircraft].SupplyBp == 8500,
                    "CAP consumes 2500 ammo and 1500 supply");
                Assert(!result.TargetUnitDestroyed && !result.TargetSiteDisabled,
                    "CAP result flags are deterministic");
            }

            // CAS vs a land target, then a repeat call using a fresh world: same numbers.
            {
                int damageA = 0, damageB = 0;
                for (int run = 0; run < 2; run++)
                {
                    var world = NewWorld();
                    uint owner = 1u, foe = 2u, airfield = (uint)(180 + run);
                    uint aircraft = (uint)(5800 + run), target = (uint)(5900 + run);
                    SpawnPolity(world, "p33-mission-cas-polity-" + run, 100, owner, 110,
                        PolityFlags.InfiniteSupply);
                    SpawnPolity(world, "p33-mission-cas-foe-" + run, 100, foe, 111,
                        PolityFlags.None);
                    PlaceAirfield(world, "p33-mission-cas-airfield-" + run, 100, owner, airfield);
                    SpawnAircraft(world, "p33-mission-cas-aircraft-" + run, 100, owner, aircraft,
                        airfield, UnitClass.CAS);
                    IssueOrder(world, "p33-mission-cas-order-" + run, 100, aircraft, UnitOrder.CAS);
                    SpawnGroundUnit(world, "p33-mission-cas-target-" + run, 100, foe, target);
                    DeclareWar(world, "p33-mission-cas-war-" + run, 100, owner, foe);

                    var result = AirCombatEngine.ResolveAirMission(world, aircraft, target, 0u);
                    Assert(result.Executed && result.Reason == "ok",
                        "CAS run " + run + " executes");
                    damageA = run == 0 ? result.DamageDealtBp : damageA;
                    damageB = run == 1 ? result.DamageDealtBp : damageB;
                    Assert(result.DamageDealtBp == 2800
                           && world.Units[target].HealthBp == 7200,
                        "CAS run " + run + " applies exactly 2800bp");
                }
                Assert(damageA == damageB, "ResolveAirMission is deterministic across runs");
            }

            // Strike vs site: site disabled on destruction, real event emitted.
            {
                var world = NewWorld();
                uint owner = 1u, foe = 2u, airfield = 190u, targetSite = 191u;
                uint aircraft = 6000u;
                SpawnPolity(world, "p33-mission-strike-polity", 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-mission-strike-foe", 100, foe, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-mission-strike-airfield", 100, owner, airfield);
                PlaceAirfield(world, "p33-mission-strike-target", 100, foe, targetSite);
                SpawnAircraft(world, "p33-mission-strike-aircraft", 100, owner, aircraft,
                    airfield, UnitClass.Bomber);
                IssueOrder(world, "p33-mission-strike-order", 100, aircraft, UnitOrder.Strike);
                DeclareWar(world, "p33-mission-strike-war", 100, owner, foe);

                var result = AirCombatEngine.ResolveAirMission(world, aircraft, 0u, targetSite);
                Assert(result.Executed && result.Reason == "ok" && result.DamageDealtBp == 5500,
                    "Strike mission executes with deterministic 5500bp damage");
                Assert(world.Sites[targetSite].HealthBp == 4500,
                    "first Strike leaves the target site at 4500bp");
                var second = AirCombatEngine.ResolveAirMission(world, aircraft, 0u, targetSite);
                Assert(second.Executed && second.TargetSiteDisabled && world.Sites[targetSite].HealthBp == 0,
                    "second Strike disables the target site");
                Assert(world.Events.Contains("air.site.disabled.v1:" + targetSite),
                    "Strike emits the real site disabled event");
            }

            // Recon: recon-complete, warning when unauthorized, deterministic supply burn.
            {
                var world = NewWorld();
                uint owner = 1u, foe = 2u, airfield = 200u, targetSite = 201u;
                uint aircraft = 6100u;
                SpawnPolity(world, "p33-mission-recon-polity", 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                SpawnPolity(world, "p33-mission-recon-foe", 100, foe, 111, PolityFlags.None);
                PlaceAirfield(world, "p33-mission-recon-airfield", 100, owner, airfield);
                PlaceAirfield(world, "p33-mission-recon-target", 100, foe, targetSite);
                SpawnAircraft(world, "p33-mission-recon-aircraft", 100, owner, aircraft,
                    airfield, UnitClass.Recon);
                IssueOrder(world, "p33-mission-recon-order", 100, aircraft, UnitOrder.Recon);

                var result = AirCombatEngine.ResolveAirMission(world, aircraft, 0u, targetSite);
                Assert(result.Executed && result.Reason == "recon-complete"
                       && result.AirspaceWarningIssued,
                    "Recon completes and warns on an unauthorized foreign site");
                Assert(world.Units[aircraft].SupplyBp == 9000,
                    "Recon burns exactly 1000 supply");
                Assert(world.Events.Contains("air.airspace.warning.v1:" + owner + ":" + foe),
                    "Recon emits the real airspace warning event");
            }

            // Negative: non-combat order is rejected with the real reason.
            {
                var world = NewWorld();
                uint owner = 1u, airfield = 210u, aircraft = 6200u;
                SpawnPolity(world, "p33-mission-negative-polity", 100, owner, 110,
                    PolityFlags.InfiniteSupply);
                PlaceAirfield(world, "p33-mission-negative-airfield", 100, owner, airfield);
                SpawnAircraft(world, "p33-mission-negative-aircraft", 100, owner, aircraft,
                    airfield, UnitClass.Fighter);
                IssueOrder(world, "p33-mission-negative-order", 100, aircraft, UnitOrder.Hold);
                var result = AirCombatEngine.ResolveAirMission(world, aircraft, 0u, 0u);
                Assert(!result.Executed && result.Reason == "non-combat-order",
                    "a non-combat order yields non-combat-order");
            }
        }

        private static void TestRoeHoldFireViaDiplomaticStateRules()
        {
            Assert(DiplomaticStateRules.HoldsFire(DiplomaticState.Cooperative)
                   && DiplomaticStateRules.HoldsFire(DiplomaticState.Strained)
                   && DiplomaticStateRules.HoldsFire(DiplomaticState.Deescalating)
                   && DiplomaticStateRules.HoldsFire(DiplomaticState.Alliance),
                "HoldsFire is true for the real cooperative/strained/deescalating/alliance states");
            Assert(!DiplomaticStateRules.HoldsFire(DiplomaticState.ActiveConflict)
                   && !DiplomaticStateRules.HoldsFire(DiplomaticState.ColdWar),
                "HoldsFire is false for ActiveConflict and ColdWar");

            // Cooperative relation set via the real god.set_relation command:
            // IADS must hold fire even without a treaty.
            var world = NewWorld();
            uint defender = 1u, attacker = 2u;
            uint airfield = 220u, batterySite = 221u, aircraft = 6300u;
            SpawnPolity(world, "p33-hold-polity", 100, defender, 110, PolityFlags.InfiniteSupply);
            SpawnPolity(world, "p33-hold-foe", 100, attacker, 111, PolityFlags.None);
            PlaceAirfield(world, "p33-hold-airfield", 100, attacker, airfield);
            PlaceAirfield(world, "p33-hold-battery", 100, defender, batterySite);
            SpawnAircraft(world, "p33-hold-aircraft", 100, attacker, aircraft, airfield,
                UnitClass.Fighter);

            var setRelation = Envelope("god.set_relation", "p33-hold-relation", world.Commands.Revision, 100);
            setRelation.SourcePolityId = defender;
            setRelation.TargetPolityId = attacker;
            setRelation.RelationState = DiplomaticState.Cooperative;
            setRelation.RelationStanding = 0;
            Admit(world, setRelation, "set cooperative relation");

            var result = AirCombatEngine.EvaluateIadsEngagement(world, defender, batterySite, aircraft);
            Assert(result.Tracked && !result.Fired && result.Reason == "roe-hold-fire",
                "cooperative relation via AdmitAndApply yields roe-hold-fire without a treaty");
            Assert(world.Units[aircraft].HealthBp == 10000,
                "roe-hold-fire leaves aircraft health untouched");
            world.AssertAllInvariants();
        }
    }
}
