using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class CampaignTests
{
    static int checks, failures;
    static Dictionary<string, object> Map(object value) => D.Map(value);
    static void Check(bool condition, string name)
    { checks++; if (!condition) { failures++; Console.WriteLine("FAIL: " + name); } }

    public static int Main()
    {
        var campaign = Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/campaign.json")));
        Check(CampaignSystem.Validate(new Dictionary<string, object>(), campaign), "legacy state is accepted for migration");
        var state = new Dictionary<string, object>
        {
            ["day"] = 1, ["minute"] = 480, ["resources"] = new Dictionary<string, object>
                { ["food"] = 28d, ["water"] = 30d, ["medicine"] = 4d, ["fuel"] = 16d, ["materials"] = 10d },
            ["flags"] = new Dictionary<string, object>(), ["player"] = new Dictionary<string, object> { ["health"] = 100d },
            ["npcs"] = new Dictionary<string, object>(), ["sanity"] = 80d, ["journal"] = new List<object>()
        };
        CampaignSystem.Initialize(state, campaign);
        Check(CampaignSystem.Validate(state, campaign), "initialized campaign state validates");

        int ordinary = D.List(D.Get(campaign, "arrivals")).Select(Map).Count(x => !D.B(x, "host"));
        int hosts = D.List(D.Get(campaign, "arrivals")).Select(Map).Count(x => D.B(x, "host"));
        Check(ordinary == 15 && hosts == 4, "schedule contains all door arrivals and four host visits");
        Check(CampaignSystem.QuestionOptions(campaign, "lev").Count == 3, "ordinary visitor has three questions");
        Check(CampaignSystem.HostPoseLines(campaign, 1).Count == 2 && CampaignSystem.HostPoseLines(campaign, 4).Count == 2,
            "each host meeting exposes only its own pair of poses");
        Check(CampaignSystem.QuestionOptions(campaign, "host", 2).Count == 3, "host questions can be selected per meeting");
        Check(D.S(CampaignSystem.QuestionOptions(campaign, "host", 1)[0], "id") != D.S(CampaignSystem.QuestionOptions(campaign, "host", 2)[0], "id"),
            "Host asks different visit-specific questions");
        Check(D.I(CampaignSystem.HostEncounter(campaign, 10), "meeting") == 3, "host scene can be resolved from campaign day");
        var weather = D.List(D.Get(Map(D.Get(campaign, "balance")), "weather")).Select(Map).ToList();
        Check(weather.Count >= 8 && weather.Any(x => D.I(x, "day") == 5 && D.B(x, "danger")) &&
            weather.Any(x => D.I(x, "day") == 9 && !D.B(x, "danger")) &&
            weather.Any(x => D.I(x, "day") == 14 && !D.B(x, "danger")),
            "two-week weather includes dangerous fronts, intervening clearings and a safe day-14 window");

        var legacy = new Dictionary<string, object> { ["day"] = 9, ["minute"] = 480,
            ["flags"] = new Dictionary<string, object>(), ["npcs"] = new Dictionary<string, object>
                { ["lev"] = new Dictionary<string, object> { ["status"] = "resident" } } };
        CampaignSystem.Initialize(legacy, campaign);
        Check(D.B(Map(D.Get(legacy, "flags")), "event_arrival_lev_d1") && D.B(Map(D.Get(legacy, "flags")), "event_arrival_ilya_d3"),
            "migration marks past visitor EventSystem ids to avoid replay");
        Check(CampaignSystem.Validate(legacy, campaign), "migrated resident status is an accepted campaign outcome");

        var runtime = new Dictionary<string, object>
        {
            ["campaign"] = campaign,
            ["events"] = new List<object> { new Dictionary<string, object> { ["id"] = "legacy", ["type"] = "visitor" } },
            ["resources"] = new Dictionary<string, object> { ["food"] = new Dictionary<string, object> { ["initial"] = 1 } },
            ["tasks"] = new Dictionary<string, object>(), ["weather"] = new List<object>()
        };
        CampaignSystem.ApplyContent(runtime);
        Check(D.List(D.Get(runtime, "events")).Select(Map).Count(x => D.S(x, "type") == "visitor") == 19,
            "runtime clone receives scheduled visitors instead of legacy visitor events");
        Check(D.I(Map(D.Get(Map(D.Get(runtime, "resources")), "food")), "initial") == 28,
            "campaign runtime balance overrides starting stock");

        var dayResult = CampaignSystem.OnAdvance(state, campaign, 480);
        Check(D.List(D.Get(dayResult, "work_offers")).Count == 3 && D.S(dayResult, "daily_focus") != "" &&
            D.List(D.Get(dayResult, "work_offers")).Select(Map).All(x => D.S(x, "title") != "" && D.S(x, "description") != ""),
            "day board returns three titled work choices and the day's focus");

        var result = CampaignSystem.OnAdvance(state, campaign, 12 * 1440);
        Check(!D.B(Map(D.Get(result, "finale")), "available"), "finale is unavailable before day 14");
        state["day"] = 14;
        Map(D.Get(state, "resources"))["materials"] = 3d; Map(D.Get(state, "resources"))["fuel"] = 1d;
        state["generator"] = 0d;
        var flags = Map(D.Get(state, "flags"));
        foreach (string flag in new[] { "route_known", "radio_checked", "generator_repaired", "group_ready" }) flags[flag] = true;
        Map(D.Get(state, "resources"))["fuel"] = 2d;
        var boardwalk = D.List(D.Get(CampaignSystem.Finale(state, campaign), "routes")).Select(Map).First(x => D.S(x, "id") == "boardwalk");
        Check(!D.B(boardwalk, "ready"), "boardwalk requires a repaired generator that is actually running");
        state["generator"] = 11d;
        boardwalk = D.List(D.Get(CampaignSystem.Finale(state, campaign), "routes")).Select(Map).First(x => D.S(x, "id") == "boardwalk");
        Check(D.B(boardwalk, "ready"), "boardwalk becomes ready with power, route evidence, radio, group and safe weather");
        Map(D.Get(state, "resources"))["materials"] = 3d; Map(D.Get(state, "resources"))["fuel"] = 1d;
        var finale = CampaignSystem.Finale(state, campaign);
        bool serviceReady = D.List(D.Get(finale, "routes")).Select(Map).Any(x => D.S(x, "id") == "service_hatch" && D.B(x, "ready"));
        Check(D.B(finale, "available") && serviceReady,
            "NPC-independent reserve route is available with its basic supplies");
        var ending = CampaignSystem.ResolveFinale(state, campaign, "service_hatch");
        Check(D.B(ending, "ok") && D.S(state, "ending") == "evacuation" && D.F(Map(D.Get(state, "resources")), "materials") == 0,
            "finale commit checks and spends route supplies once");
        state["ending"] = ""; state["day"] = 17;
        Map(D.Get(state, "resources"))["materials"] = 3d; Map(D.Get(state, "resources"))["fuel"] = 1d;
        Check(D.B(CampaignSystem.Finale(state, campaign), "available") && D.B(CampaignSystem.Finale(state, campaign), "late"),
            "missing the intended finale window does not softlock the evacuation");

        Console.WriteLine("Campaign checks: " + checks + "; failures: " + failures);
        return failures == 0 ? 0 : 1;
    }
}
