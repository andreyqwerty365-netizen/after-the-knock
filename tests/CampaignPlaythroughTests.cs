using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class CampaignPlaythroughTests
{
    static int checks, failures;
    static Dictionary<string, object> content, campaign;
    static readonly string[] WideRoster = { "lev", "nina", "mark", "ilya", "asya", "tamara", "grigory" };
    static readonly string[] SmallRoster = { "lev", "nina", "tamara" };

    sealed class Run
    {
        public string Name;
        public GameModel Model;
        public HashSet<string> Admit;
        public string PreferredRoute;
        public bool Wide;
        public bool AllRefused;
        public bool AskedDoorQuestion;
        public bool Repaired;
        public bool RadioChecked;
        public bool ExpeditionStarted;
        public bool StoryCompleted;
        public bool WatchAssigned;
        public bool WatchCompleted;
        public bool MealObserved;
        public bool NightPhaseSeen;
        public bool MorningPhaseSeen;
        public bool GroupGathered;
        public bool RationSelected;
        public bool JobResetSeen;
        public int LastResetCheckDay;
        public int WatchStartedAt = -1;
        public int Steps;
        public readonly Queue<string> Trace = new Queue<string>();
        public string RouteBlocker = "";
    }

    public static int Main()
    {
        try
        {
            content = GameContent.Load("Assets/StreamingAssets");
            campaign = D.Map(content["campaign"]);
            RunAndCheck("wide roster", WideRoster, true, "boardwalk", 8);
            RunAndCheck("small roster", SmallRoster, false, "service_hatch", 4);
            RunAndCheck("all refused catch-up", new string[0], false, "service_hatch", 1);
            RunAndCheck("nine residents", new[]{"lev","nina","mark","ilya","asya","tamara","grigory","pavel"},true,"boardwalk",9);
            RunAndCheck("guided wide roster", WideRoster, true, "boardwalk", 8, true);
        }
        catch (Exception exception) { Fail("unexpected exception: " + exception); }
        Console.WriteLine("Campaign playthrough checks: " + checks + "; failures: " + failures);
        return failures == 0 ? 0 : 1;
    }

    static void RunAndCheck(string name, IEnumerable<string> roster, bool wide, string route, int minimumResidents,bool guided=false)
    {
        var run = new Run
        {
            Name = name,
            Admit = new HashSet<string>(roster, StringComparer.Ordinal),
            Model = new GameModel(content, Path.Combine(".runtime", "campaign-playthrough-" + name.Replace(' ', '-'))),
            PreferredRoute = route,
            Wide = wide,
            AllRefused = !roster.Any()
        };
        run.Model.NewGame();
        if(guided)
        {
            var m=run.Model;m.Perform("opening_start");
            Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok,
                "guided opening joins Vera before asking for the plan");
            Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&D.B(C.M(m.State,"flags"),"opening_vera"),
                "guided opening completes the practical conversation with Vera");
            Check(!FirstDaysSystem.PowerOn(m.State)&&m.Perform("opening_check_water").Ok&&m.Perform("opening_check_fuel").Ok,"guided arrival checks water and fuel while the engine is off");
            Check(m.Perform("opening_generator_start").Ok&&m.Perform("opening_bunker_contact").Ok&&FirstDaysSystem.PowerOn(m.State),"guided arrival explicitly starts the generator and reports to the bunker");
            var firstRadio=m.Perform("radio");run.RadioChecked=firstRadio.Ok&&D.B(C.M(m.State,"flags"),"radio_checked");
            Check(run.RadioChecked,"guided opening actually receives radio information");
            m.Perform("window");m.Perform("ration",C.Obj("mode","economy"));
            Check(m.Perform("opening_prepare",C.Obj("watch","vera")).Ok,
                "guided opening assigns the first watch after actual preparation");
            m.Perform("opening_arrive");m.Perform("wait",C.Obj("minutes",1));Check(D.S(m.State,"visitor")=="lev"&&!FirstDaysSystem.PowerOn(m.State),"guided first knock after arrival stops the generator before Lev teaches repair");m.Perform("door_question",C.Obj("question","world"));Check(m.Perform("door_admit").Ok&&D.B(C.M(m.State,"flags"),"lev_guide_admitted"),"first guide is admitted before servicing the engine");
            var firstRepair=m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));run.Repaired=firstRepair.Ok&&D.B(C.M(m.State,"flags"),"generator_repaired")&&FirstDaysSystem.PowerOn(m.State);
            Check(run.Repaired&&D.B(C.M(m.State,"flags"),"first_night_generator_fixed"),"guided night repair follows Lev's introduction and restores power");m.Perform("mirror");m.Perform("next_morning");
            Check(D.B(C.M(m.State,"flags"),"opening_complete")&&D.I(m.State,"day")==2,"guided campaign leaves first morning through real actions");run.AskedDoorQuestion=true;
        }
        RunUntilEgress(run, minimumResidents);
        if (run.Wide)
        {
            var finale = CampaignSystem.Finale(run.Model.State, run.Model.Campaign);
            var boardwalk = L(finale, "routes").Select(D.Map).FirstOrDefault(x => S(x, "id") == "boardwalk");
            if (boardwalk != null && !B(boardwalk, "ready"))
            {
                run.RouteBlocker = MissingRouteInfo(finale, run.Model.State);
                Console.WriteLine("BOTTLENECK " + run.Name + " boardwalk not ready; missing flags=" + run.RouteBlocker
                    + "; actual=" + Snapshot(run.Model));
            }
            Check(run.Model.State.ContainsKey("ending") && S(run.Model.State, "ending") == "evacuation",
                "Wide roster exits by an available route");
            Check(ResidentCount(run.Model) >= minimumResidents,
                "Wide roster reaches at least seven admitted people plus Vera");
            Check(run.ExpeditionStarted && run.RadioChecked && run.Repaired && run.StoryCompleted && run.WatchAssigned,
                "Wide roster exercised expedition, radio, repair, story, and watch actions");
            Check(run.WatchCompleted && B(M(run.Model.State, "flags"), "generator_repaired"),
                "Wide roster completes its assigned watch and preserves a repaired generator");
            Check(run.MealObserved && run.NightPhaseSeen && run.MorningPhaseSeen,
                "Wide roster observes meal consumption and both phase transitions");
        }
        else if (run.AllRefused)
        {
            Check(run.Model.State.ContainsKey("ending") && S(run.Model.State, "ending") == "evacuation",
                "All-refused run reaches the NPC-independent catch-up exit");
            Check(run.AskedDoorQuestion && run.RationSelected && run.JobResetSeen,
                "All-refused run exercised a visitor question, food ration, and daily work reset");
            Check(run.MealObserved && run.NightPhaseSeen && run.MorningPhaseSeen,
                "All-refused run observes consumption and day/night phases");
        }
        else
        {
            Check(S(run.Model.State, "ending") == "evacuation", "Small roster reaches the fallback exit");
            Check(ResidentCount(run.Model) >= minimumResidents, "Small roster keeps its selected admission outcomes");
            Check(run.JobResetSeen, "Small roster sees daily jobs reset after a new day");
            Check(run.MealObserved && run.NightPhaseSeen && run.MorningPhaseSeen,
                "Small roster observes consumption and day/night phases");
        }
        Check(S(run.Model.State, "ending") == "evacuation", name + " completes a real evacuation");
        Check(I(run.Model.State, "day") >= 14, name + " does not evacuate before day 14");
        Check(D.F(M(run.Model.State, "player"), "health") > 20, name + " retains enough player health to leave");
        Check(L(run.Model.State, "tasks").Count == 0, name + " has no unfinished task at evacuation");
        Console.WriteLine("PLAYTHROUGH " + name + ": " + Snapshot(run.Model) + "; steps=" + run.Steps);
    }

    static void RunUntilEgress(Run run, int minimumResidents)
    {
        const int maxActions = 1500;
        while (run.Steps++ < maxActions && S(run.Model.State, "ending") == "")
        {
            if (!ResolveBlocking(run)) break;
            var model = run.Model;
            int day = I(model.State, "day"), minute = I(model.State, "minute");
            if (day > I(M(campaign, "finale"), "end_day", 16) + 2)
            { FailWithSnapshot(run, "catch-up route still unavailable after the late window; " + run.RouteBlocker); break; }
            TrackDayReset(run, day, minute);
            if (run.WatchAssigned && !run.WatchCompleted && run.WatchStartedAt >= 0
                && C.Now(model.State) >= run.WatchStartedAt + 480
                && !L(model.State, "tasks").Select(D.Map).Any(x => S(x, "task") == "watch")) run.WatchCompleted = true;

            if (day >= I(M(campaign, "finale"), "start_day", 14))
            {
                var finale = CampaignSystem.Finale(model.State, model.Campaign);
                var desired = L(finale, "routes").Select(D.Map).FirstOrDefault(x => S(x, "id") == run.PreferredRoute && B(x, "ready"));
                if (desired != null)
                {
                    var result = model.Perform("leave", P("route", run.PreferredRoute));
                    Record(run, "leave " + run.PreferredRoute + " => " + result.Ok + " " + result.Message);
                    if (result.Ok) break;
                }
                else if (B(finale, "available")) run.RouteBlocker = MissingRouteInfo(finale, model.State);
            }

            if (minute >= 480 && minute < 1200)
            {
                if (TryRunAuthoredAction(run)) { if (!ResolveBlocking(run)) break; continue; }
                if (TryDoDailyJob(run)) { if (!ResolveBlocking(run)) break; continue; }
                var next = model.Perform("next_night");
                Record(run, "next_night => " + next.Ok + " " + next.Message);
                if (!next.Ok) { FailWithSnapshot(run, "next_night rejected"); break; }
                run.NightPhaseSeen |= I(model.State, "minute") == 1200 && model.Phase() == "Ночь";
                if (!ResolveBlocking(run)) break;
                continue;
            }

            int lastArrival = campaignArrivalsFor(day).Select(x => I(x, "minute")).DefaultIfEmpty(1200).Max();
            if ((minute >= 1200 || minute < 420) && minute >= lastArrival)
            {
                double foodBefore = D.F(M(model.State, "resources"), "food"), waterBefore = D.F(M(model.State, "resources"), "water");
                var morning = model.Perform("next_morning");
                Record(run, "next_morning => " + morning.Ok + " " + morning.Message);
                if (!morning.Ok) { FailWithSnapshot(run, "next_morning rejected"); break; }
                run.MorningPhaseSeen |= I(model.State, "minute") == 480 && model.Phase() == "День";
                RecordMealDelta(run, foodBefore, waterBefore);
            }
            else
            {
                int target = Math.Max(minute + 1, lastArrival);
                int advance = Math.Min(30, target - minute);
                if (advance < 1) advance = 30;
                var wait = model.Perform("wait", P("minutes", advance));
                Record(run, "wait " + advance + " => " + wait.Ok + " " + wait.Message);
                if (!wait.Ok) { FailWithSnapshot(run, "wait rejected"); break; }
            }
            if (!ResolveBlocking(run)) break;
        }

        if (S(run.Model.State, "ending") != "evacuation")
            FailWithSnapshot(run, "playthrough stopped before evacuation; expected residents=" + minimumResidents);
    }

    static bool TryRunAuthoredAction(Run run)
    {
        var model = run.Model; var state = model.State; var flags = M(state, "flags");
        int day = I(state, "day"), minute = I(state, "minute");
        if (run.Wide && !run.Repaired && day <= 2 && D.F(state, "generator") < 85
            && D.F(M(state, "resources"), "materials") >= 2 && D.F(M(state, "resources"), "fuel") >= 1)
        {
            var repair = model.Perform("repair"); Record(run, "repair => " + repair.Ok + " " + repair.Message); run.Repaired = repair.Ok;
            return repair.Ok;
        }
        if (run.Wide && run.Repaired && !run.RadioChecked && D.F(state, "generator") > 10)
        {
            var radio = model.Perform("radio"); Record(run, "radio => " + radio.Ok + " " + radio.Message);
            run.RadioChecked = radio.Ok && B(M(state, "flags"), "radio_checked"); return radio.Ok;
        }
        if (!run.RationSelected)
        {
            var ration = model.Perform("ration", P("mode", "economy"));
            Record(run, "ration economy => " + ration.Ok + " " + ration.Message); run.RationSelected = ration.Ok;
            return ration.Ok;
        }
        if (run.Wide && !run.ExpeditionStarted && day >= 3 && EventSystem.SafeWeather(state))
        {
            string worker = run.Admit.FirstOrDefault(id => S(Npc(model, id), "status") == "resident" && !TaskSystem.Busy(state, id));
            if (worker != null && D.F(M(state, "resources"), "food") >= 1 && D.F(M(state, "resources"), "water") >= 1)
            {
                var expedition = model.Perform("assign", P("npc", worker, "task", "expedition"));
                Record(run, "assign expedition " + worker + " => " + expedition.Ok + " " + expedition.Message);
                run.ExpeditionStarted = expedition.Ok; return expedition.Ok;
            }
        }
        if (run.Wide && !run.WatchAssigned && day >= 7)
        {
            string watchman = run.Admit.FirstOrDefault(id => S(Npc(model, id), "status") == "resident" && !TaskSystem.Busy(state, id));
            if (watchman != null)
            {
                var watch = model.Perform("assign", P("npc", watchman, "task", "watch"));
                Record(run, "assign watch " + watchman + " => " + watch.Ok + " " + watch.Message);
                run.WatchAssigned = watch.Ok; if (watch.Ok) run.WatchStartedAt = C.Now(state); return watch.Ok;
            }
        }
        if (run.Wide && !run.StoryCompleted && day >= 6)
        {
            string resident = run.Admit.FirstOrDefault(id => S(Npc(model, id), "status") == "resident" && !TaskSystem.Busy(state, id));
            if (resident != null)
            {
                var begin = model.Perform("story_begin", P("npc", resident)); Record(run, "story_begin " + resident + " => " + begin.Ok + " " + begin.Message);
                var choices = L(model.LastSceneResult, "choices").Select(D.Map).ToList();
                var choice = choices.FirstOrDefault();
                if (choice != null)
                {
                    var result = model.Perform("story_choice", P("npc", resident, "choice", S(choice, "id")));
                    Record(run, "story_choice " + resident + " => " + result.Ok + " " + result.Message);
                    run.StoryCompleted = result.Ok; return result.Ok;
                }
                if (begin.Ok) { run.StoryCompleted = true; return true; }
            }
        }
        if (run.Wide && run.ExpeditionStarted && B(flags, "route_known") && !B(flags, "group_ready")
            && !run.GroupGathered && minute < 1200 && L(state, "tasks").Count == 0)
        {
            var gathered = model.Perform("gather_group"); Record(run, "gather_group => " + gathered.Ok + " " + gathered.Message);
            run.GroupGathered = gathered.Ok; return gathered.Ok;
        }
        return false;
    }

    static bool TryDoDailyJob(Run run)
    {
        var model = run.Model; int minute = I(model.State, "minute");
        if (minute < 480 || minute >= 1200) return false;
        var offers = model.DayJobs();
        if (offers.Count == 0) return false;
        var resources = M(model.State, "resources");
        var offer = offers.FirstOrDefault(x => (S(x, "id").EndsWith("_food", StringComparison.Ordinal)
            || S(x, "id").EndsWith("_water", StringComparison.Ordinal)) && CanAfford(resources, M(x, "cost")));
        if (offer == null && (D.F(resources, "fuel") < 3 || D.F(model.State, "generator") < 25)
            && D.F(resources, "materials") > 3)
            offer = offers.FirstOrDefault(x => CanAfford(resources, M(x, "cost")) && D.F(M(x, "reward"), "fuel") > 0);
        if (offer == null) return false;
        double foodBefore = D.F(resources, "food"), waterBefore = D.F(resources, "water");
        var result = model.Perform("day_job", P("id", S(offer, "id")));
        Record(run, "day_job " + S(offer, "id") + " => " + result.Ok + " " + result.Message);
        if (result.Ok) RecordMealDelta(run, foodBefore, waterBefore);
        return result.Ok;
    }

    static bool ResolveBlocking(Run run)
    {
        for (int guard = 0; guard < 20; guard++)
        {
            var model = run.Model;
            string visitor = S(model.State, "visitor");
            if (visitor != "")
            {
                if (!run.AskedDoorQuestion && visitor != "host")
                {
                    var question = model.QuestionOptions().FirstOrDefault();
                    if (question != null)
                    {
                        var asked = model.Perform("door_question", P("question", S(question, "id")));
                        Record(run, "question " + visitor + " => " + asked.Ok + " " + asked.Message);
                        run.AskedDoorQuestion |= asked.Ok;
                    }
                }
                string decision = visitor == "host" ? "door_refuse" : run.Admit.Contains(visitor) && ResidentCount(model) < D.I(C.M(model.Campaign,"rules"),"resident_capacity",8) ? "door_admit" : "door_refuse";
                var response = model.Perform(decision);
                Record(run, decision + " " + visitor + " => " + response.Ok + " " + response.Message);
                if (!response.Ok) { FailWithSnapshot(run, "visitor response rejected for " + visitor); return false; }
                continue;
            }
            var pending = M(model.State, "pending_event");
            if (pending.Count > 0)
            {
                var choices = L(pending, "choices").Select(M).ToList();
                var candidates = choices.Select((choice, index) => new { choice, index })
                    .Where(x => EventSystem.Affordable(model.State, x.choice))
                    .OrderByDescending(x => ChoiceScore(x.choice)).ToList();
                if (candidates.Count == 0)
                {
                    FailWithSnapshot(run, "no affordable choice for event " + S(pending, "id")); return false;
                }
                var selected = S(pending, "id") == "expedition_warning"
                    ? candidates.FirstOrDefault(x => x.index == 1) ?? candidates[0]
                    : candidates[0];
                var outcome = model.Perform("choice", P("index", selected.index));
                Record(run, "choice " + S(pending, "id") + "/" + selected.index + " => " + outcome.Ok + " " + outcome.Message);
                if (!outcome.Ok) { FailWithSnapshot(run, "event choice rejected " + S(pending, "id")); return false; }
                continue;
            }
            return true;
        }
        FailWithSnapshot(run, "blocking events did not drain"); return false;
    }

    static double ChoiceScore(Dictionary<string, object> choice)
    {
        double score = -D.I(choice, "time_cost", 20) * .01;
        foreach (var item in M(M(choice, "effects"), "resources"))
            score += Convert.ToDouble(item.Value) * (item.Key == "food" || item.Key == "water" ? 2 : 1);
        score += D.F(M(choice, "effects"), "sanity") * .15;
        foreach (var npc in M(M(choice, "effects"), "npcs")) score += D.F(D.Map(npc.Value), "trust") * .01;
        return score;
    }

    static void TrackDayReset(Run run, int day, int minute)
    {
        if (day > 1 && minute >= 480 && run.LastResetCheckDay != day)
        {
            var progress = M(run.Model.State, "campaign_state");
            bool reset = L(progress, "work_done").Count == 0 && run.Model.DayJobs().Count > 0;
            run.JobResetSeen |= reset;
            Check(reset, run.Name + " daily work resets when the new day begins");
            run.LastResetCheckDay = day;
        }
    }

    static IEnumerable<Dictionary<string, object>> campaignArrivalsFor(int day)
    { return L(campaign, "arrivals").Select(D.Map).Where(x => I(x, "day") == day); }
    static Dictionary<string, object> Npc(GameModel model, string id) { return M(M(model.State, "npcs"), id); }
    static int ResidentCount(GameModel model) => M(model.State, "npcs").Values.Select(D.Map).Count(x => S(x, "status") == "resident");
    static bool CanAfford(Dictionary<string, object> resources, Dictionary<string, object> cost)
    { return cost.All(x => D.F(resources, x.Key) >= Convert.ToDouble(x.Value)); }
    static void RecordMealDelta(Run run, double foodBefore, double waterBefore)
    {
        var resources = M(run.Model.State, "resources");
        if (D.F(resources, "food") < foodBefore || D.F(resources, "water") < waterBefore) run.MealObserved = true;
    }
    static Dictionary<string, object> M(Dictionary<string, object> value, string key)
    { return value.ContainsKey(key) ? D.Map(value[key]) : new Dictionary<string, object>(); }
    static Dictionary<string, object> M(object value) { return D.Map(value); }
    static List<object> L(Dictionary<string, object> value, string key)
    { return value.ContainsKey(key) ? D.List(value[key]) : new List<object>(); }
    static string S(Dictionary<string, object> value, string key, string fallback = "") { return D.S(value, key, fallback); }
    static int I(Dictionary<string, object> value, string key, int fallback = 0) { return D.I(value, key, fallback); }
    static bool B(Dictionary<string, object> value, string key) { return D.B(value, key); }
    static Dictionary<string, object> P(params object[] values)
    { var result = new Dictionary<string, object>(); for (int i = 0; i + 1 < values.Length; i += 2) result[Convert.ToString(values[i])] = values[i + 1]; return result; }

    static string MissingRouteInfo(Dictionary<string, object> finale, Dictionary<string, object> state)
    {
        var flags = M(state, "flags"); var resources = M(state, "resources");
        return string.Join("; ", L(finale, "routes").Select(D.Map).Select(route =>
        {
            var requirements = M(route, "requirements");
            var missingFlags = L(requirements, "flags").Select(Convert.ToString)
                .Where(flag => flag == "safe_weather" ? !EventSystem.SafeWeather(state) : !B(flags, flag));
            var missingResources = M(requirements, "resources")
                .Where(item => D.F(resources, item.Key) < Convert.ToDouble(item.Value))
                .Select(item => item.Key + " needs " + item.Value + ", has " + D.F(resources, item.Key));
            return S(route, "id") + " missing flags=[" + string.Join(",", missingFlags) + "] resources=[" + string.Join(",", missingResources) + "]";
        }));
    }
    static string Snapshot(GameModel model)
    {
        var res = M(model.State, "resources"); var player = M(model.State, "player");
        var roster = M(model.State, "npcs").Where(x => S(D.Map(x.Value), "status") == "resident").Select(x => x.Key);
        return "day=" + I(model.State, "day") + " time=" + model.ClockText() + " ending=" + S(model.State, "ending")
            + " route=" + S(M(model.State, "flags"), "campaign_final_route") + " roster=[" + string.Join(",", roster) + "]"
            + " playerHP=" + D.F(player, "health") + " food=" + D.F(res, "food") + " water=" + D.F(res, "water")
            + " fuel=" + D.F(res, "fuel") + " materials=" + D.F(res, "materials") + " generator=" + D.F(model.State, "generator")
            + " routeFlags=[route:" + B(M(model.State, "flags"), "route_known") + ",radio:" + B(M(model.State, "flags"), "radio_checked")
            + ",group:" + B(M(model.State, "flags"), "group_ready") + ",generator:" + B(M(model.State, "flags"), "generator_repaired")
            + ",weatherSafe:" + EventSystem.SafeWeather(model.State) + "]";
    }
    static void Record(Run run, string message)
    {
        string line = "d" + I(run.Model.State, "day") + " " + run.Model.ClockText() + " " + message;
        run.Trace.Enqueue(line);
        if (line.Contains("expedition") || line.Contains("route_known") || line.Contains("gather_group")) Console.WriteLine(run.Name + " TRACE " + line);
        while (run.Trace.Count > 12) run.Trace.Dequeue();
    }
    static void FailWithSnapshot(Run run, string reason)
    { Fail(run.Name + ": " + reason + " | " + Snapshot(run.Model) + " | last=" + string.Join(" || ", run.Trace)); }
    static void Check(bool condition, string message)
    { checks++; if (!condition) Fail(message); }
    static void Fail(string message)
    { failures++; Console.WriteLine("FAIL: " + message); }
}
