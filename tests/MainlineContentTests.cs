using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MainlineContentTests
{
    static int checks, failures;
    static Dictionary<string, object> data;
    static List<Dictionary<string, object>> stages;
    static Dictionary<string, Dictionary<string, object>> byId;

    public static int Main()
    {
        string path = "Assets/StreamingAssets/mainline.json";
        Check(File.Exists(path), "Authored mainline content exists");
        if (!File.Exists(path)) return Report();
        try
        {
            data = D.Map(Json.Parse(File.ReadAllText(path)));
            stages = L(data, "stages").Select(D.Map).ToList();
            Check(I(data, "version") == 1, "Mainline schema version is supported");
            Check(stages.Count >= 30 && stages.Count <= 45, "Mainline contains a playable complete chapter");
            Check(stages.All(s => S(s, "id") != "") && stages.Select(s => S(s, "id")).Distinct().Count() == stages.Count,
                "Stage IDs are present and unique");
            byId = stages.ToDictionary(s => S(s, "id"));
            ValidateStructure();
            ValidateArrivals();
            ValidateTrial();
            ValidateRescue();
            ValidateEvidenceAndEnding();
        }
        catch (Exception error) { Check(false, "Unexpected content error: " + error); }
        return Report();
    }

    static int Report() { Console.WriteLine("Mainline content: " + checks + " checks; " + failures + " failures"); return failures == 0 ? 0 : 1; }
    static void Check(bool value, string label) { checks++; if (!value) { failures++; Console.WriteLine("FAIL: " + label); } }
    static string S(Dictionary<string, object> map, string key) { return D.S(map, key); }
    static int I(Dictionary<string, object> map, string key) { return D.I(map, key); }
    static Dictionary<string, object> M(Dictionary<string, object> map, string key) { return map.ContainsKey(key) ? D.Map(map[key]) : new Dictionary<string, object>(); }
    static List<object> L(Dictionary<string, object> map, string key) { return map.ContainsKey(key) ? D.List(map[key]) : new List<object>(); }
    static List<Dictionary<string, object>> Actions(string id) { return L(byId[id], "actions").Select(D.Map).ToList(); }
    static Dictionary<string, object> Action(string stage, string id) { return Actions(stage).Single(a => S(a, "id") == id); }
    static string Text(string id) { return string.Join("\n", Actions(id).Select(a => S(a, "text") + "\n" + S(a, "result"))); }

    static void ValidateStructure()
    {
        var rooms = new HashSet<string>(new[] { "radio", "map", "door", "storage", "infirmary", "kitchen", "bedroom" });
        var resources = new HashSet<string>(new[] { "food", "water", "medicine", "fuel", "materials", "ammo" });
        var ids = new HashSet<string>();
        foreach (var stage in stages)
        {
            string stageId = S(stage, "id");
            Check(S(stage, "title") != "" && S(stage, "objective") != "", stageId + " has a visible objective");
            Check(rooms.Contains(S(stage, "room")), stageId + " belongs to a supported room");
            var actions = L(stage, "actions").Select(D.Map).ToList();
            Check(actions.Count > 0, stageId + " has actionable content");
            foreach (var action in actions)
            {
                string id = S(action, "id");
                Check(id != "" && ids.Add(id), stageId + " action ID is unique");
                Check(S(action, "text") != "" && S(action, "result").Length >= 100, id + " has a choice and a staged scene");
                Check(I(action, "duration") >= 0, id + " duration is nonnegative");
                string next = S(action, "next");
                Check(D.B(action, "finish") || byId.ContainsKey(next), id + " leads to a known stage or the ending");
                foreach (var key in new[] { "cost", "reward" })
                    foreach (var amount in M(action, key))
                        Check(resources.Contains(amount.Key) && Convert.ToInt32(amount.Value) > 0, id + " uses a positive known " + key);
                foreach (var flag in M(action, "flags"))
                    Check(flag.Key.StartsWith("mainline_", StringComparison.Ordinal) || flag.Key == "route_known" || flag.Key == "generator_repaired"
                        || new[] { "opening_bunker_contact_count", "opening_bunker_contact_day", "opening_bunker_contact_lost" }.Contains(flag.Key),
                        id + " owns its narrative flag " + flag.Key);
            }
        }
        var reached = new HashSet<string>();
        var pending = new Queue<string>();
        pending.Enqueue(S(data, "start"));
        while (pending.Count > 0)
        {
            string current = pending.Dequeue();
            if (!reached.Add(current) || !byId.ContainsKey(current)) continue;
            foreach (var action in Actions(current)) if (!D.B(action, "finish")) pending.Enqueue(S(action, "next"));
        }
        Check(reached.Count == stages.Count && reached.All(byId.ContainsKey), "Every authored stage is reachable from the start");
        var flagsProduced = new HashSet<string>(stages.SelectMany(s => L(s, "actions").Select(D.Map)).SelectMany(a => M(a, "flags").Keys));
        foreach (var stage in stages)
            foreach (string required in L(stage, "requires").Select(Convert.ToString))
                Check(flagsProduced.Contains(required), S(stage, "id") + " required evidence has a producer");
    }

    static void ValidateArrivals()
    {
        var arrivals = L(data, "arrivals").Select(D.Map).ToList();
        Check(arrivals.Count == 4, "Only four mainline newcomers are scheduled");
        var expected = new Dictionary<string, int> { { "lev", 1 }, { "nina", 1 }, { "mark", 2 }, { "pavel", 5 } };
        Check(arrivals.All(a => expected.ContainsKey(S(a, "npc")) && I(a, "day") == expected[S(a, "npc")])
            && arrivals.Select(a => S(a, "npc")).Distinct().Count() == 4, "Canonical resident arrivals use nights 1/1/2/5");
        Check(arrivals.All(a => I(a, "minute") >= 1200 && I(a, "minute") < 1440), "Every mainline arrival is after sunset");
    }

    static void ValidateTrial()
    {
        Check(Actions("lantern_offer").Any(a => S(a, "operation") == "trial_begin"), "The lantern deadline is recorded when agreed");
        var delivery = Actions("lantern_deliver").Single(a => S(a, "operation") == "trial_deliver");
        Check(I(delivery, "deadline_minute") == 1260, "The lantern trial states its 21:00 deadline");
        Check(Text("lantern_offer").Contains("один лист") && Text("lantern_offer").Contains("Принесёшь один лист — фонарь твой")
            && Text("lantern_offer").Contains("фонарь остаётся у Хозяина"), "Original lantern exchange and unearned reward are visible before collecting the page");
        Check(S(delivery, "result").Contains("весь журнал") && S(delivery, "result").Contains("фонарь"), "Player enforces the original condition before receiving the lantern");
        Check(Actions("lantern_deliver").Any(a => D.B(a, "after_deadline") && S(a, "next") == "lantern_offer"
            && !M(a, "flags").ContainsKey("mainline_lantern_received")), "A missed trial can be agreed again without an unearned lantern");
    }

    static void ValidateRescue()
    {
        var contract = Actions("rescue_contract").Single(a => S(a, "operation") == "contract");
        string terms = S(contract, "result");
        Check(terms.Contains("До возвращения") && terms.Contains("Передышку до следующей ночной смены")
            && terms.Contains("Передышка начнётся, когда вернёмся со всеми согласившимися"), "Rescue contract records return, earned rest and the following night as observable boundaries");
        Check(terms.Contains("подчинённые") && terms.Contains("Всех спасать не требуется"), "Contract covers both subordinates and only consenting people");
        Check(M(Action("rescue_ready", "prepare_rescue"), "cost").Count >= 2, "Preparing rescue consumes actual supplies");
        foreach (string name in new[] { "Вера", "Нина", "Лев", "Павел", "кухонн", "связь" })
            Check(Text("rescue_roles").ToLowerInvariant().Contains(name.ToLowerInvariant()), "Rescue plan names role " + name);
        var departure = Actions("rescue_departure").Single(a => S(a, "operation") == "begin");
        Check(I(departure, "at_day") == 13 && I(departure, "at_minute") == 1320, "Rescue physically departs in night 13 at 22:00");
        var returned = Actions("rescue_return").Single(a => S(a, "operation") == "return");
        Check(I(returned, "set_day") == 14 && I(returned, "set_minute") == 108, "Canonical rescue returns at 01:48 on day 14");
        var rescued = M(returned, "npcs");
        Check(new[] { "denis", "mikhail", "olga" }.All(id => S(M(rescued, id), "status") == "resident"), "Three consenting bunker survivors become residents");
        Check(new[] { "raisa", "sergey" }.All(id => S(M(rescued, id), "status") == "bunker"), "Two people remain alive in the bunker");
        Check(I(M(Action("nina_injury", "treat_nina"), "cost"), "medicine") > 0
            && I(M(M(Action("nina_injury", "treat_nina"), "npcs"), "nina"), "health") < 100, "Nina's rescue injury affects health and medical supplies");
        Check(Actions("enforce_contract").Any(a => S(a, "operation") == "enforce_contract"), "Protection is enforced before exposing Pavel");
    }

    static void ValidateEvidenceAndEnding()
    {
        Check(Text("delayed_departure").Contains("боишься") && Text("upper_route").Contains("проходима"), "Player delay remains a choice with a physically available route");
        Check(Text("mimic_warning").Contains("лицо") && Text("mark_departure").Contains("в открытом эфире")
            && Text("mark_return").Contains("Заслонка"), "Borrowed face and public password are introduced before the returning copy uses them");
        Check(Text("mark_body").Contains("тело") && Text("mark_confirm").Contains("укус"), "Mark's death has physical evidence and does not retroactively indict his bite");
        Check(S(M(M(Action("mark_confirm", "record_mark_death"), "npcs"), "mark"), "status") == "dead", "Dead Mark leaves the roster");
        Check(Text("denis_recording").Contains("Эта запись помечена девятым днём") && Text("denis_recording").Contains("архивную дату: день девятый")
            && Text("dated_evidence").Contains("второй день") && !Text("denis_recording").Contains("с сегодняшнего утра"), "The small lie contrasts the claimed archival ninth day with the actual second day");
        foreach (string clue in new[] { "поручение", "доклад", "ответ", "журнал" })
            Check(Text("dated_evidence").Contains(clue), "Dated betrayal evidence includes " + clue);
        foreach (string clue in new[] { "номер", "оборот", "разрыв", "половин" })
            Check(Text("pavel_evidence").Contains(clue), "Pavel's accusation has inspectable clue " + clue);
        Check(Text("pavel_exile").Contains("одежду") && Text("pavel_exile").Contains("фонарь") && Text("pavel_exile").Contains("небольшой запас еды и воды")
            && Text("pavel_exile").Contains("до следующей ночной смены"), "Pavel leaves with supplies and his promised protection through the next night boundary");
        var exile = Action("pavel_exile", "expel_pavel");
        Check(S(M(M(exile, "npcs"), "pavel"), "status") == "refused", "Pavel no longer participates in house tasks");
        var finishes = stages.SelectMany(s => L(s, "actions").Select(D.Map)).Where(a => D.B(a, "finish")).ToList();
        Check(finishes.Count == 1 && I(finishes[0], "at_day") == 14 && I(finishes[0], "at_minute") == 1200,
            "Only the first post-protection knock at 20:00 finishes the chapter");
        Check(S(finishes[0], "ending") == "mainline_round", "Final chapter outcome is a temporary won round");
        Check(S(finishes[0], "result").Contains("Список обновили?") && Text("denis_after").Contains("Сегодня — да"), "Ending preserves the new threat and Denis's resentment");
    }
}
