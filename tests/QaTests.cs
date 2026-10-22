using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

// Independent domain QA. No changes to implementation and no Unity dependencies.
public static class QaTests
{
    static int checks;
    static int failures;
    static string root;
    static string saveDir;
    static Dictionary<string, object> Package()
    {
        return D.Map(Json.Parse(File.ReadAllText(Path.Combine(root, "Assets/StreamingAssets/content.json"))));
    }
    static Dictionary<string, object> P(params object[] args)
    {
        var result = new Dictionary<string, object>();
        for (int i = 0; i < args.Length; i += 2) result[(string)args[i]] = args[i + 1];
        return result;
    }
    static Dictionary<string, object> Map(Dictionary<string, object> source, string key)
    {
        return source.ContainsKey(key) ? D.Map(source[key]) : new Dictionary<string, object>();
    }
    static string Text(Dictionary<string, object> source, string key)
    {
        return source.ContainsKey(key) ? Convert.ToString(source[key]) : "";
    }
    static double Num(Dictionary<string, object> source, string key)
    {
        return source.ContainsKey(key) ? Convert.ToDouble(source[key]) : 0;
    }
    static bool Flag(GameModel m, string key)
    {
        var flags = Map(m.State, "flags");
        return flags.ContainsKey(key) && Convert.ToBoolean(flags[key]);
    }
    static int Now(GameModel m) { return ((int)Num(m.State, "day") - 1) * 1440 + (int)Num(m.State, "minute"); }
    static Dictionary<string, object> Npc(GameModel m, string id) { return Map(Map(m.State, "npcs"), id); }
    static Dictionary<string, object> Pending(GameModel m) { return Map(m.State, "pending_event"); }
    static GameModel Fresh(Dictionary<string, object> package = null)
    {
        var model = new GameModel(package ?? Package(), saveDir);
        model.NewGame();
        return model;
    }
    static void Check(bool ok, string name)
    {
        checks++;
        if (!ok) { failures++; Console.WriteLine("FAIL: " + name); }
    }
    static bool Act(GameModel m, string action, Dictionary<string, object> payload = null)
    {
        var result = m.Perform(action, payload ?? P());
        Check(result.Ok, action + " accepted: " + result.Message);
        return result.Ok;
    }
    static void Drain(GameModel m, bool acceptPeople, bool keepStranger)
    {
        for (int safety = 0; safety < 20; safety++)
        {
            if (!string.IsNullOrEmpty(Text(m.State, "ending"))) return;
            if (Pending(m).Count != 0)
            {
                int choice = Text(Pending(m), "id") == "expedition_warning" ? 1 : 0;
                if (!Act(m, "choice", P("index", choice))) return;
                continue;
            }
            string visitor = Text(m.State, "visitor");
            if (visitor == "") return;
            if (visitor == "stranger" && keepStranger) return;
            string action = acceptPeople && (visitor == "lev" || visitor == "nina") ? "door_admit" : "door_refuse";
            if (!Act(m, action)) return;
        }
        Check(false, "Event and visitor drain must terminate");
    }
    static void AdvanceTo(GameModel m, int absolute, bool acceptPeople = false, bool keepStranger = false)
    {
        for (int safety = 0; safety < 400 && Now(m) < absolute; safety++)
        {
            Drain(m, acceptPeople, keepStranger);
            if (!string.IsNullOrEmpty(Text(m.State, "ending"))) return;
            if (keepStranger && Text(m.State, "visitor") == "stranger") return;
            if (Now(m) >= absolute) break; // Resolving a decision itself may cross this boundary.
            if (!Act(m, "wait", P("minutes", Math.Min(30, absolute - Now(m))))) return;
        }
        Drain(m, acceptPeople, keepStranger);
        Check(Now(m) >= absolute || Text(m.State, "ending") != "", "Time reaches requested boundary without soft lock");
    }
    static Dictionary<string, object> Entry(Dictionary<string, object> package, string array, string id)
    {
        foreach (var item in D.List(package[array]))
        {
            var entry = D.Map(item);
            if (Text(entry, "id") == id) return entry;
        }
        throw new Exception("Missing content entry: " + id);
    }
    static void StartupAndErrors()
    {
        var m = Fresh();
        Check(Now(m) == 480, "New game begins day 1 08:00");
        Check(Text(Npc(m, "vera"), "status") == "resident", "Familiar companion present");
        Check(new[]{"arkady","asya","tamara","savva","pavel","efim","stepan","roman","ilya","anya","grigory"}.All(id => Map(m.State, "npcs").ContainsKey(id)), "All archived visitor characters are initialized in game state");
        double food = Num(Map(m.State, "resources"), "food");
        var result = m.Perform("does_not_exist", P());
        Check(!result.Ok && Now(m) == 480 && Num(Map(m.State, "resources"), "food") == food, "Unknown action is atomic");
        result = m.Perform("assign", P("npc", "nobody", "task", "repair"));
        Check(!result.Ok && Now(m) == 480, "Unknown NPC assignment is atomic");
        result = m.Perform("expedition", P("npc", "lev"));
        Check(!result.Ok && Now(m) == 480, "Unadmitted visitor cannot be sent outside");
        result = m.Perform("choice", P("index", 0));
        Check(!result.Ok && Now(m) == 480, "Choice without an event fails safely");
        result = m.Perform("leave", P());
        Check(!result.Ok && Text(m.State, "ending") == "", "Ending cannot be triggered by time alone");
        Map(m.State, "resources")["materials"] = 0.0;
        result = m.Perform("repair", P());
        Check(!result.Ok && Now(m) == 480, "Repair cannot spend unavailable materials");
        Act(m, "clock");
        Check(Now(m) >= 480, "Clock can be examined");
    }
    static void EventCostsAndDataDrivenSchedule()
    {
        var package = Package();
        Entry(package, "events", "lev_arrival")["minute"] = 1200;
        var m = Fresh(package);
        AdvanceTo(m, 1195);
        Check(Text(m.State, "visitor") == "", "Changed visitor schedule is respected before boundary");
        Act(m, "wait", P("minutes", 5));
        Check(Text(m.State, "visitor") == "lev", "Visitor arrives from edited JSON schedule");
        if (Pending(m).Count > 0) Act(m, "choice", P("index", 0));
        Act(m, "door_refuse");

        package = Package();
        var resourceEvent = Entry(package, "events", "resource_issue");
        var first = D.Map(D.List(resourceEvent["choices"])[0]);
        Map(Map(first, "effects"), "resources")["materials"] = -3;
        m = Fresh(package);
        AdvanceTo(m, 775);
        Act(m, "wait", P("minutes", 5));
        Check(Text(Pending(m), "id") == "resource_issue", "Resource issue enters pending state");
        double materials = Num(Map(m.State, "resources"), "materials");
        double water = Num(Map(m.State, "resources"), "water");
        Act(m, "choice", P("index", 0));
        Check(Num(Map(m.State, "resources"), "materials") == materials - 3, "Edited effect cost applied exactly once");
        Check(Num(Map(m.State, "resources"), "water") == water + 2, "Positive event effect applied exactly once");

        m = Fresh();
        AdvanceTo(m, 775);
        Act(m, "wait", P("minutes", 5));
        Map(m.State, "resources")["materials"] = 0;
        int at = Now(m);
        water = Num(Map(m.State, "resources"), "water");
        var bad = m.Perform("choice", P("index", 0));
        Check(!bad.Ok && Now(m) == at && Pending(m).Count > 0, "Unaffordable choice keeps decision pending and time unchanged");
        Check(Num(Map(m.State, "resources"), "water") == water, "Failed choice cannot manufacture water");
        Act(m, "choice", P("index", 2));
        Check(Pending(m).Count == 0, "Affordable alternative prevents resource soft lock");

        m = Fresh();
        AdvanceTo(m, 775);
        Act(m, "wait", P("minutes", 5));
        foreach (var key in new List<string>(Map(m.State, "resources").Keys)) Map(m.State, "resources")[key] = 0;
        Act(m, "choice", P("index", 2));
        Check(Pending(m).Count == 0 && Num(Map(m.State, "resources"), "water") == 0, "All-empty inventory still permits punitive option without negative resource");

        package = Package();
        Entry(package, "weather", "acid_rain")["minute"] = 1000;
        m = Fresh(package);
        AdvanceTo(m, 995);
        Check(Text(Map(m.State, "weather"), "id") != "acid_rain", "Edited weather schedule has no early onset");
        Act(m, "wait", P("minutes", 5));
        Check(Text(Map(m.State, "weather"), "id") == "acid_rain", "Weather uses JSON time boundary");
    }
    static void VisitorsEventsAndSaving()
    {
        var package = Package();Entry(package, "events", "lev_arrival")["minute"] = 1200;var m = Fresh(package);
        AdvanceTo(m, 1195);
        Act(m, "wait", P("minutes", 5));
        string path = Path.Combine(saveDir, "qa_visitor.json");
        Check(m.SaveGame(path), "Save pending visitor");
        var restored = Fresh();
        Check(restored.LoadGame(path), "Load pending visitor");
        Check(Text(restored.State, "visitor") == "lev" && Now(restored) == Now(m), "Visitor survives save and load");
        if (Pending(restored).Count > 0) Act(restored, "choice", P("index", 0));
        Act(restored, "door_question");
        Act(restored, "door_admit");
        Check(Text(Npc(restored, "lev"), "status") == "resident" && Text(Npc(restored, "lev"), "location") == "kitchen", "Admitted guest has a room assignment");
        Act(restored, "assign", P("npc", "lev", "task", "cook"));
        path = Path.Combine(saveDir, "qa_room_task.json"); Check(restored.SaveGame(path), "Save admitted resident during a room task");
        var taskCopy = Fresh(); Check(taskCopy.LoadGame(path) && Text(Npc(taskCopy, "lev"), "location") == "kitchen" && Text(Npc(taskCopy, "lev"), "current_task") == "cook", "Resident room and task survive save/load");
        AdvanceTo(taskCopy, (int)Num(D.Map(D.List(taskCopy.State["tasks"])[0]), "finish_at") + 5);
        Check(Text(Npc(taskCopy, "lev"), "status") == "resident" && Text(Npc(taskCopy, "lev"), "location") == "hub", "Task completion keeps resident in a visible house room");
        m = Fresh(); AdvanceTo(m, 775);
        Act(m, "wait", P("minutes", 5));
        path = Path.Combine(saveDir, "qa_event.json");
        Check(m.SaveGame(path), "Save pending choice");
        Check(m.LoadGame(path) && Text(Pending(m), "id") == "resource_issue", "Pending choice survives save and load");
        var envelope = D.Map(Json.Parse(File.ReadAllText(path)));
        var alteredPending = Map(Map(envelope, "state"), "pending_event");
        var alteredChoice = D.Map(D.List(alteredPending["choices"])[0]);
        Map(Map(alteredChoice, "effects"), "resources")["medicine"] = "not a number";
        string poisonedPath = Path.Combine(saveDir, "qa_poisoned_effect.json");
        File.WriteAllText(poisonedPath, Json.Stringify(envelope));
        int preservedTime = Now(m);
        Check(!m.LoadGame(poisonedPath) && Now(m) == preservedTime && Text(Pending(m), "id") == "resource_issue", "Malformed saved choice effects are rejected atomically");
        Check(m.LoadGame(path), "Valid pending save remains loadable after adversarial case");
        var wrong = m.Perform("choice", P("index", 999));
        Check(!wrong.Ok && Text(Pending(m), "id") == "resource_issue", "Out of range choice retains event");
        Act(m, "choice", P("index", 0));
        path = Path.Combine(saveDir, "qa_bad.json");
        File.WriteAllText(path, "{broken");
        int at = Now(m);
        Check(!m.LoadGame(path) && Now(m) == at && Text(Npc(m, "lev"), "status") == "outside", "Malformed load is atomic");
        File.WriteAllText(path, "{\"schema\":999,\"state\":{}}");
        Check(!m.LoadGame(path) && Now(m) == at, "Unsupported save schema rejected atomically");
        var template = Entry(m.Content, "npcs", "vera");
        double old = Num(template, "health");
        Npc(m, "vera")["health"] = 31;
        Check(Num(template, "health") == old, "State never mutates NPC template");
    }
    static void NightOnlyVisitorsAndPlacement()
    {
        var package = Package(); Entry(package, "events", "lev_arrival")["minute"] = 600;
        var m = Fresh(package); AdvanceTo(m, 1075);
        Check(Text(m.State, "visitor") == "", "Daytime visitor event waits until night");
        Act(m, "wait", P("minutes", 5));
        if (Pending(m).Count > 0) Act(m, "choice", P("index", 0));
        Check(Text(m.State, "visitor") == "", "Daytime-deferred visitor stays outside through early night");
        AdvanceTo(m, 1195); Act(m, "wait", P("minutes", 5));
        if (Pending(m).Count > 0) Act(m, "choice", P("index", 0));
        Check(Text(m.State, "visitor") == "lev", "Deferred visitor arrives after dusk");
        Act(m, "door_isolate");
        Check(Text(Npc(m, "lev"), "status") == "isolated" && Text(Npc(m, "lev"), "location") == "storage", "Isolation assigns the storage room");
        string path = Path.Combine(saveDir, "qa_isolated.json"); Check(m.SaveGame(path), "Save isolated guest");
        var copy = Fresh(); Check(copy.LoadGame(path) && Text(Npc(copy, "lev"), "status") == "isolated" && Text(Npc(copy, "lev"), "location") == "storage", "Isolation placement survives save/load");

        package = Package(); Entry(package, "events", "lev_arrival")["minute"] = 1200; var weather = Entry(package, "weather", "clear");
        var expedition = Fresh(package); AdvanceTo(expedition, 1195); Act(expedition, "wait", P("minutes", 5)); if (Pending(expedition).Count > 0) Act(expedition, "choice", P("index", 0)); Act(expedition, "door_admit");
        expedition.State["weather"] = D.Clone(weather);
        Act(expedition, "expedition", P("npc", "lev"));
        Check(Text(Npc(expedition, "lev"), "status") == "away" && Text(Npc(expedition, "lev"), "location") == "pharmacy", "Expedition removes guest from the rooms");
        path = Path.Combine(saveDir, "qa_expedition_placement.json"); Check(expedition.SaveGame(path), "Save active expedition placement");
        copy = Fresh(package); Check(copy.LoadGame(path) && Text(Npc(copy, "lev"), "status") == "away" && Text(Npc(copy, "lev"), "location") == "pharmacy", "Away placement survives save/load");
        AdvanceTo(copy, (int)Num(D.Map(D.List(copy.State["tasks"])[0]), "midpoint") + 1);
        AdvanceTo(copy, (int)Num(D.Map(D.List(copy.State["tasks"])[0]), "finish_at") + 5);
        Check(Text(Npc(copy, "lev"), "status") == "resident" && Text(Npc(copy, "lev"), "location") == "hub", "Returned explorer reappears in a visible house room");

        var legacy = Fresh(); Npc(legacy, "vera")["location"] = "old_corridor"; Npc(legacy, "lev")["status"] = "dead"; Npc(legacy, "lev")["location"] = "kitchen";
        path = Path.Combine(saveDir, "qa_legacy_placement.json"); Check(legacy.SaveGame(path), "Save legacy placement fixture");
        copy = Fresh(); Check(copy.LoadGame(path) && Text(Npc(copy, "vera"), "location") == "bedroom" && Text(Npc(copy, "lev"), "location") == "outside", "Legacy invalid/dead placements normalize safely");

        var oldSlot = Fresh(); Npc(oldSlot, "vera")["trust"] = 37.0;
        path = Path.Combine(saveDir, "qa_pre_archive_roster.json"); Check(oldSlot.SaveGame(path), "Save pre-archive slot migration fixture");
        var oldEnvelope = D.Map(Json.Parse(File.ReadAllText(path))); var oldState = Map(oldEnvelope, "state");
        foreach (string id in new[]{"arkady","asya","tamara","savva","pavel","efim","stepan","roman","ilya","anya","grigory"}) { Map(oldState, "npcs").Remove(id); Map(oldState, "visitor_questions").Remove(id); }
        File.WriteAllText(path, Json.Stringify(oldEnvelope));
        copy = Fresh(); Check(copy.LoadGame(path) && Text(Npc(copy, "arkady"), "status") == "outside" && Text(Npc(copy, "arkady"), "location") == "outside" && Num(Npc(copy, "vera"), "trust") == 37, "Pre-archive save gains new cast without losing existing progress");
    }
    static void TasksSleepAndKnowledge()
    {
        var m = Fresh();
        m.State["sanity"] = 40;
        Act(m, "sleep", P("hours", 1));
        Check(Now(m) == 540 && Num(m.State, "sanity") > 40, "Undisturbed sleep restores hidden sanity and advances exact hours");
        m = Fresh();
        Npc(m, "vera")["fatigue"] = 95;
        var refused = m.Perform("assign", P("npc", "vera", "task", "repair"));
        Check(!refused.Ok, "Exhausted NPC refuses strenuous work");
        Act(m, "assign", P("npc", "vera", "task", "rest"));
        AdvanceTo(m, Now(m) + 185);
        Check(Num(Npc(m, "vera"), "fatigue") < 85, "Rest restores ability to work");
        Act(m, "assign", P("npc", "vera", "task", "repair"));
        var repairTask = D.Map(D.List(m.State["tasks"])[0]);
        AdvanceTo(m, (int)Num(repairTask, "finish_at") + 5);
        Check(Flag(m, "generator_repaired"), "Delegated repair completes");

        var nightVoices=Package();Entry(nightVoices,"events","lev_arrival")["minute"]=1200;var scheduledNina=Entry(nightVoices,"events","nina_arrival");scheduledNina["day"]=1;scheduledNina["minute"]=1200;m = Fresh(nightVoices);
        Act(m, "radio");
        Act(m, "window");
        Act(m, "thermometer");
        Act(m, "rats");
        AdvanceTo(m, 1230, true);
        Act(m, "talk", P("npc", "lev"));
        Act(m, "talk", P("npc", "nina"));
        bool rumor = false, observation = false, contradiction = false;
        foreach (var item in D.List(m.State["journal"]))
        {
            string kind = Text(D.Map(item), "kind");
            rumor |= kind == "rumor";
            observation |= kind == "observation";
            contradiction |= kind == "contradiction";
            Check(!Text(D.Map(item), "text").Contains("NPC солгал"), "Journal avoids omniscient verdict");
        }
        Check(rumor && observation && contradiction, "Knowledge contains source-backed rumor, observation and contradiction");
        AdvanceTo(m, 1210, true);
        Check(Flag(m, "generator_failed"), "Missed generator deadline has consequence");
        double fatigue = Num(Map(m.State, "player"), "fatigue");
        int before = Now(m);
        Act(m, "sleep", P("hours", 6));
        Check(Now(m) > before && Num(Map(m.State, "player"), "fatigue") < fatigue, "Sleep restores fatigue despite unattended night events");
        Check(Text(m.State, "ending") == "", "Ordinary overnight events remain survivable");
        Check(Flag(m, "event_suspicious_knock") || Flag(m, "voice_knock_heard"), "Night knock occurs during sleep");
    }
    static void ExpeditionAndEvacuation()
    {
        var m = Fresh();
        Act(m, "radio");
        Act(m, "talk", P("npc", "vera"));
        Act(m, "repair");
        AdvanceTo(m, 1200, true);
        Act(m, "assign", P("npc", "vera", "task", "watch"));
        Act(m, "sleep", P("hours", 8));
        AdvanceTo(m, 1805, true);
        Check(Text(Map(m.State, "weather"), "id") == "clearing", "Next morning weather clears");
        Act(m, "expedition", P("npc", "lev"));
        Check(Text(Npc(m, "lev"), "status") == "away", "Expedition removes person from house");
        var task = D.Map(D.List(m.State["tasks"])[D.List(m.State["tasks"]).Count - 1]);
        int midpoint = (int)Num(task, "start_at") + 120;
        while (Now(m) < midpoint && Pending(m).Count == 0) Act(m, "wait", P("minutes", Math.Min(30, midpoint - Now(m))));
        Check(Text(Pending(m), "id") == "expedition_warning", "Expedition interrupts with decision");
        string path = Path.Combine(saveDir, "qa_expedition.json");
        Check(m.SaveGame(path), "Save mid-expedition decision");
        var restored = Fresh();
        Check(restored.LoadGame(path), "Load mid-expedition decision");
        Check(Text(Npc(restored, "lev"), "status") == "away" && Text(Pending(restored), "id") == "expedition_warning", "Away state and complication restored together");
        Act(restored, "choice", P("index", 1));
        AdvanceTo(restored, midpoint + 190, true);
        Check(Flag(restored, "route_known") && Text(Npc(restored, "lev"), "status") == "resident", "Successful expedition returns and unlocks verified route");
        Act(restored, "talk", P("npc", "vera"));
        Check(Flag(restored, "group_ready"), "Vera coordinates departure after receiving verified route");
        string departureSave = Path.Combine(saveDir, "qa_departure.json");
        Check(restored.SaveGame(departureSave), "Save assembled evacuation group");
        var powerless = Fresh();
        Check(powerless.LoadGame(departureSave), "Restore independent depleted-power branch");
        powerless.State["generator"] = 0;
        Map(powerless.State, "resources")["fuel"] = 0;
        var powerlessDeparture = powerless.Perform("leave", P());
        Check(!powerlessDeparture.Ok && Text(powerless.State, "ending") == "", "Evacuation needs current generator power, not just historical repair flag");
        Act(restored, "leave");
        Check(Text(restored.State, "ending") == "evacuation", "Complete small ending reached through game actions");
        Check(D.List(restored.State["collection"]).Count > 0, "Ending recorded in persistent collection");
    }
    static void StrangerEnding()
    {
        var package=Package();var m = Fresh(package);foreach(var key in new List<string>(Map(m.State,"resources").Keys))Map(m.State,"resources")[key]=10000.0;
        Act(m, "repair");
        AdvanceTo(m, 5520, false, true);
        Check(Text(m.State, "visitor") == "stranger", "Antagonist appears once at authored moment");
        Act(m, "door_question");
        Act(m, "door_admit");
        Act(m, "sleep", P("hours", 8));
        Check(Text(m.State, "ending") == "house_lost", "Admitted antagonist plus unwatched sleep triggers plot ending");
        Check(D.List(m.State["collection"]).Count > 0, "Plot ending opens collection card");

        m = Fresh(package);foreach(var key in new List<string>(Map(m.State,"resources").Keys))Map(m.State,"resources")[key]=10000.0;Act(m, "repair");AdvanceTo(m, 5520, false, true);Act(m, "door_refuse");
        Act(m, "sleep", P("hours", 8));
        Check(Text(m.State, "ending") == "", "Refusing antagonist preserves continued play");

        m = Fresh();
        int knownCards = D.List(m.State["collection"]).Count;
        Map(m.State, "player")["health"] = 0;
        Act(m, "wait", P("minutes", 1));
        Check(Text(m.State, "ending_reason") == "deprivation", "Survival loss preserves truthful distinct cause");
        Check(Text(m.State, "ending_text").Length > 0 && !Text(m.State, "ending_text").Contains("пальто"), "Survival loss does not borrow antagonist narrative");
        Check(D.List(m.State["collection"]).Count == knownCards, "Survival loss does not falsely unlock antagonist card");
        string deprivationSave = Path.Combine(saveDir, "qa_deprivation.json");
        Check(m.SaveGame(deprivationSave), "Save survival loss context");
        var reloaded = Fresh();
        Check(reloaded.LoadGame(deprivationSave) && Text(reloaded.State, "ending_reason") == "deprivation", "Survival loss context persists through load");
    }
    public static int Main()
    {
        root = Directory.GetCurrentDirectory();
        saveDir = Path.Combine(root, ".runtime/qa");
        Directory.CreateDirectory(saveDir);
        var suites = new Action[] {StartupAndErrors, EventCostsAndDataDrivenSchedule, VisitorsEventsAndSaving, NightOnlyVisitorsAndPlacement, TasksSleepAndKnowledge, ExpeditionAndEvacuation, StrangerEnding};
        foreach (var suite in suites)
        {
            try { suite(); }
            catch (Exception ex) { failures++; Console.WriteLine("FAIL suite " + suite.Method.Name + ": " + ex); }
        }
        Console.WriteLine("Independent QA: " + checks + " assertions, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
