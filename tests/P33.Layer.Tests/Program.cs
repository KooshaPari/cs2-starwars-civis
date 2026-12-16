using System;
using System.Globalization;
using System.Text.Json;
using Wsii.Civis.Core;
using Cs2StarWarsCivis.Adapters;

namespace Cs2StarWarsCivis.Headless.P33.Layer
{
    public static class Program
    {
        private static int _checks;
        private static void Assert(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException("ASSERTION FAILED: " + message);
        }
        private static CivisCommandEnvelope Env(CivisWorldState w, string type, string id, long tick)
        {
            return new CivisCommandEnvelope { CommandId = id, ActorKind = CommandActorKind.God,
                Type = type, ExpectedRevision = w.Commands.Revision, RequestedTick = tick };
        }
        private static void Admit(CivisWorldState w, CivisCommandEnvelope e)
        {
            var r = w.AdmitAndApply(e);
            Assert(r.Status == CommandAdmissionStatus.Accepted, e.Type + " accepted: " + r.Reason);
        }
        private static void Polity(CivisWorldState w, uint id, uint site)
        {
            var e = Env(w, "god.spawn_polity", "p." + id, 100); e.SourcePolityId = id;
            e.SiteId = site; e.TileX = (int)id + 4; e.TileY = 6; e.Name = "P" + id;
            e.PolityType = PolityType.Lord; e.PolityFlags = PolityFlags.InfiniteSupply;
            e.PrefabId = "cs2:CityHall01"; Admit(w, e);
        }
        private static void Site(CivisWorldState w, uint polity, uint id)
        {
            var e = Env(w, "god.place_base_site", "s." + id, 100); e.SourcePolityId = polity;
            e.SiteId = id; e.SiteType = SiteType.Airfield; e.TileX = (int)id + 10; e.TileY = 8;
            e.Name = "Airfield" + id; e.PrefabId = "civis:Airfield01"; Admit(w, e);
        }
        private static void Aircraft(CivisWorldState w, uint polity, uint id, uint home)
        {
            var e = Env(w, "god.spawn_unit", "u." + id, 100); e.SourcePolityId = polity;
            e.UnitId = id; e.SiteId = home; e.UnitClass = UnitClass.Fighter;
            e.TileX = (int)id + 20; e.TileY = 9; Admit(w, e);
        }
        private static CivisWorldState World()
        { var w = new CivisWorldState(); w.CurrentTick = 100; return w; }
        private static string MissionRun()
        {
            var w = World(); Polity(w, 1, 101); Site(w, 1, 120); Aircraft(w, 1, 5200, 120);
            var a = new MissionAdapter(); a.LaunchMission(w, 5200, UnitOrder.CAP);
            var r = AirCombatEngine.ResolveAirMission(w, 5200, 0, 0);
            return JsonSerializer.Serialize(new { r.Executed, r.Reason, r.DamageDealtBp,
                order = w.Units[5200].Order, supply = w.Units[5200].SupplyBp,
                events = string.Join("|", w.Events) });
        }
        public static int Main()
        {
            var adapter = new MissionAdapter();
            var w = World(); Polity(w, 1, 101); Site(w, 1, 120); Aircraft(w, 1, 5200, 120);
            var id = MissionAdapter.BuildIssueOrderCommandId(5200, UnitOrder.CAP);
            var order = adapter.BuildIssueOrder(5200, UnitOrder.CAP, w.Commands.Revision, 100, id);
            var same = adapter.BuildIssueOrder(5200, UnitOrder.CAP, w.Commands.Revision, 100, id);
            Assert(order.CommandId == same.CommandId && id == "p33.mission.5200." + ((int)UnitOrder.CAP).ToString(CultureInfo.InvariantCulture), "stable profile-independent numeric mission id");
            var applied = w.AdmitAndApply(order);
            Assert(applied.Status == CommandAdmissionStatus.Accepted && w.Units[5200].Order == UnitOrder.CAP, "issue order admitted by core");
            var replay = w.AdmitAndApply(same);
            Assert(replay.Status == CommandAdmissionStatus.Replayed && replay.Reason == "duplicate-id", "stable order replay deduplicated");
            var hold = adapter.BuildIssueOrder(5200, UnitOrder.Hold, w.Commands.Revision, 100, "hold");
            var bad = w.AdmitAndApply(hold);
            Assert(bad.Status == CommandAdmissionStatus.Accepted && w.Units[5200].Order == UnitOrder.Hold,
                "non-combat order is admitted by the core ledger as a plain order mutation");

            var t = World(); Polity(t, 1, 101); Polity(t, 2, 102);
            var treaty = adapter.BuildAirspaceTreaty(1, 2, t.Commands.Revision, 100, "airspace-1");
            Admit(t, treaty);
            Assert(AirCombatEngine.HasAirspaceAuthorization(t, 2, 1), "airspace treaty grants authorization");
            var treatyReplay = t.AdmitAndApply(adapter.BuildAirspaceTreaty(1, 2, t.Commands.Revision, 100, "airspace-1"));
            Assert(treatyReplay.Status == CommandAdmissionStatus.Replayed, "airspace treaty command replay is stable");

            var launchWorld = World(); Polity(launchWorld, 1, 101); Site(launchWorld, 1, 120); Aircraft(launchWorld, 1, 5201, 120);
            Assert(adapter.LaunchMission(launchWorld, 5201, UnitOrder.CAP), "CAP sortie accepted");
            var launch2 = World(); Polity(launch2, 1, 101); Site(launch2, 1, 120); Aircraft(launch2, 1, 5201, 120);
            Assert(!adapter.LaunchMission(launch2, 5201, UnitOrder.Bombard) && launch2.Units[5201].SupplyBp == 10000, "Bombard rejected without mutation");

            var iads = World(); Polity(iads, 1, 101); Polity(iads, 2, 102);
            Site(iads, 1, 130); Site(iads, 2, 140); Aircraft(iads, 2, 5300, 140);
            Admit(iads, adapter.BuildAirspaceTreaty(1, 2, iads.Commands.Revision, 100, "iads-treaty"));
            var held = adapter.EvaluateIads(iads, 1, 130, 5300, 2800, 0);
            Assert(held.Tracked && !held.Fired && held.Reason == "roe-hold-fire" && iads.Units[5300].HealthBp == 10000, "IADS holds fire under airspace treaty");
            var war = World(); Polity(war, 1, 101); Polity(war, 2, 102);
            Site(war, 1, 130); Site(war, 2, 140); Aircraft(war, 2, 5300, 140);
            var warDecl = Env(war, "diplomacy.declare_war", "war", 100);
            warDecl.SourcePolityId = 2; warDecl.TargetPolityId = 1; Admit(war, warDecl);
            var hit = adapter.EvaluateIads(war, 1, 130, 5300, 2800, 0);
            Assert(hit.Fired && hit.TargetHit && hit.DamageDealtBp == 2800 && war.Units[5300].HealthBp == 7200,
                "IADS hits declared-war aircraft with deterministic damage");

            Assert(MissionRun() == MissionRun(), "fresh identical mission runs serialize identically");
            Assert(DiplomaticStateRules.HoldsFire(DiplomaticState.Cooperative) && !DiplomaticStateRules.HoldsFire(DiplomaticState.ActiveConflict), "core ROE rules exposed consistently");
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P33.Layer checks=" + _checks);
            return 0;
        }
    }
}
