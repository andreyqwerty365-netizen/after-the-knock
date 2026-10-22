using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class AuditRegressionTests
{
    static int checks, failures;
    static readonly string Root = "tests/artifacts/audit-regressions";
    static GameModel Fresh(string directory = null)
    {
        var content = GameContent.Load("Assets/StreamingAssets");
        content["events"] = new List<object>();
        content["horror"] = C.Obj("enabled", false);
        var model = new GameModel(content, directory ?? Path.Combine(Root, Guid.NewGuid().ToString("N")));
        model.NewGame();
        return model;
    }
    static void Check(bool condition, string message)
    {
        checks++;
        if (condition) return;
        failures++;
        Console.WriteLine("FAIL: " + message);
    }
    static bool Valid(GameModel model) => SaveStore.Validate(C.Obj("schema", 2, "state", model.State), model.Content);
    static Dictionary<string, object> AddCopy(GameModel model)
    {
        var copy = D.Clone(C.Npc(model.State, "lev"));
        copy["id"] = "copy_lev_audit";
        copy["entity_id"] = "copy_lev_audit";
        copy["character_id"] = "lev";
        copy["origin"] = "copy";
        copy["status"] = "resident";
        copy["location"] = "bedroom";
        copy["current_task"] = "";
        copy.Remove("room_slot");
        C.M(model.State, "entities")["copy_lev_audit"] = copy;
        RoomPlacementSystem.Normalize(model.State, model.Content);
        return copy;
    }
    static GameModel ActiveFinale()
    {
        var model = Fresh();
        model.State["day"] = 14;
        model.State["minute"] = 1200;
        CampaignSystem.OnAdvance(model.State, model.Campaign, C.Now(model.State));
        foreach (string flag in new[] { "route_known", "radio_checked", "generator_repaired", "group_ready" })
            C.M(model.State, "flags")[flag] = true;
        model.State["generator"] = 80d;
        C.M(model.State, "resources")["fuel"] = 20d;
        EventSystem.Weather(model.State, model.Content);
        Check(model.Perform("finale_begin", C.Obj("route", "boardwalk")).Ok && Valid(model), "fixture starts a valid departure");
        return model;
    }
    static void FinaleDeathRoundTrip()
    {
        var model = ActiveFinale();
        C.M(model.State, "resources")["food"] = 0d;
        C.M(model.State, "resources")["water"] = 0d;
        C.M(model.State, "player")["health"] = 20d;
        Check(model.Perform("sleep", C.Obj("hours", 8)).Ok && D.S(model.State, "ending") == "house_lost", "abandoned departure can reach deprivation ending");
        Check(model.FinaleSnapshot().Count == 0 && Valid(model), "death settles active departure before autosave");
        string path = Path.Combine(Root, "finale-death.json");
        Check(model.SaveGame(path) && Fresh().LoadGame(path), "terminal departure save reloads successfully");
    }
    static void InvalidStateDoesNotOverwriteSave()
    {
        var model = Fresh();
        string path = Path.Combine(Root, "valid-before-invalid.json");
        Check(model.SaveGame(path), "valid checkpoint writes");
        string checkpoint = File.ReadAllText(path);
        C.M(model.State, "player")["health"] = -1d;
        Check(!model.SaveGame(path), "save refuses an invalid state");
        Check(File.ReadAllText(path) == checkpoint, "refused save preserves last valid checkpoint");
    }
    static void BackupRecovery()
    {
        string directory = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        var model = Fresh(directory);
        Check(model.SaveSlot(1), "first manual slot writes");
        int previousTime = C.Now(model.State);
        model.Perform("clock");
        Check(model.SaveSlot(1), "second manual slot creates backup");
        string path = Path.Combine(directory, "manual-1.save.json");
        string lastBackup = File.ReadAllText(path + ".bak");
        File.WriteAllText(path, "{damaged");
        var restored = Fresh(directory);
        Check(restored.LoadSlot(1) && C.Now(restored.State) == previousTime, "corrupt primary recovers last valid backup");
        var slot = D.Map(restored.SlotSnapshot(false)[0]);
        Check(D.B(slot, "exists") && D.B(slot, "recovered"), "recoverable slot remains selectable and identifies backup");
        Check(File.ReadAllText(path + ".bak") == lastBackup, "loading backup never overwrites recovery data");
        Check(restored.SaveSlot(1) && File.ReadAllText(path + ".bak") == lastBackup, "saving a recovered slot preserves the last valid backup");
        var invalid = D.Map(Json.Parse(lastBackup));
        C.M(C.M(invalid, "state"), "player")["health"] = -2d;
        File.WriteAllText(path, Json.Stringify(invalid));
        Check(restored.LoadSlot(1), "semantic corruption also recovers backup");
        File.WriteAllText(path + ".bak", "{damaged");
        slot = D.Map(restored.SlotSnapshot(false)[0]);
        Check(!D.B(slot, "exists") && D.B(slot, "damaged"), "unrecoverable slot is marked damaged instead of advertised as loadable");
    }
    static void HistoricTerminalSaveRecovery()
    {
        var model = ActiveFinale();
        model.State["ending"] = "house_lost";
        model.State["ending_reason"] = "deprivation";
        string path = Path.Combine(Root, "historic-finale.json");
        File.WriteAllText(path, Json.Stringify(C.Obj("schema", 2, "state", model.State)));
        var restored = Fresh();
        Check(restored.LoadGame(path) && restored.FinaleSnapshot().Count == 0 && Valid(restored), "previously written terminal departure saves can be recovered");
    }
    static void SocialConsequencesIncludeCopies()
    {
        foreach (string decision in new[] { "peaceful", "harsh" })
        {
            var model = Fresh();
            var copy = AddCopy(model);
            var social = C.L(C.M(model.Content, "development"), "events").Select(D.Map).First(e => D.S(e, "category") == "social_conflict");
            var choice = C.L(social, "choices").Select(D.Map).First(c => D.S(c, "decision") == decision);
            double originalBefore = D.F(C.Npc(model.State, "vera"), "trust"), copyBefore = D.F(copy, "trust");
            DevelopmentSystem.QueueChoice(model.State, social, choice);
            model.Perform("wait", C.Obj("minutes", 180));
            double expected = decision == "peaceful" ? 3 : -3;
            Check(D.F(C.Npc(model.State, "vera"), "trust") == originalBefore + expected, "original social consequence: " + decision);
            Check(D.F(copy, "trust") == copyBefore + expected && Valid(model), "copy receives same social consequence: " + decision);
        }
        var isolatedModel=Fresh();var isolatedCopy=AddCopy(isolatedModel);isolatedCopy["status"]="isolated";RoomPlacementSystem.Normalize(isolatedModel.State,isolatedModel.Content);
        Check(isolatedModel.HostComment().Contains(D.S(isolatedCopy,"name")+" за ширмой"),"Host reacts to the isolation of any resident, including a copy");
    }
    static void RepairRequiresFirstStartup()
    {
        var model = Fresh();
        model.Perform("tutorial_start");
        string before = Json.Stringify(model.State);
        Check(!model.Perform("assign", C.Obj("npc", "vera", "task", "repair")).Ok, "maintenance assignment requires first startup");
        Check(Json.Stringify(model.State) == before, "rejected maintenance consumes no stock or time");
        Check(model.Perform("generator_sequence", C.Obj("steps", new List<object> { "isolate", "tighten", "prime", "start" })).Ok, "first manual startup remains available");
        Check(model.Perform("assign", C.Obj("npc", "vera", "task", "repair")).Ok, "NPC maintenance works after first startup");
        model.Perform("wait", C.Obj("minutes", 360));
        Check(FirstDaysSystem.PowerOn(model.State) && D.B(C.M(model.State, "flags"), "generator_repaired") && Valid(model), "completed maintenance keeps working power and a valid save");
    }
    static void MorningWaitsUntilSeven()
    {
        var model = Fresh();
        model.State["day"] = 4;
        model.State["minute"] = 60;
        CampaignSystem.Resolve(model.State, model.Campaign, "lev", "admit");
        MorningAftermathSystem.Tick(model.State);
        Check(!D.B(C.M(model.State, "flags"), "first_morning_observed"), "late-night decision never reveals aftermath immediately");
        model.State["minute"] = 420;
        MorningAftermathSystem.Tick(model.State);
        Check(D.B(C.M(model.State, "flags"), "first_morning_observed"), "after-midnight decision appears at seven that same morning");
        model = Fresh();
        model.State["day"] = 2;
        model.State["minute"] = 600;
        CampaignSystem.Resolve(model.State, model.Campaign, "lev", "refuse");
        MorningAftermathSystem.Tick(model.State);
        Check(!D.B(C.M(model.State, "flags"), "first_morning_observed"), "daytime decision waits for the next morning");
        model.State["day"] = 3;
        model.State["minute"] = 419;
        MorningAftermathSystem.Tick(model.State);
        Check(!D.B(C.M(model.State, "flags"), "first_morning_observed"), "next-day aftermath remains hidden until seven");
        model.State["minute"] = 420;
        MorningAftermathSystem.Tick(model.State);
        Check(D.B(C.M(model.State, "flags"), "first_morning_observed"), "daytime decision appears the following morning");
    }
    static void InfirmaryInspectionCommitsOnce()
    {
        var model = Fresh();
        Check(model.Perform("interaction_begin", C.Obj("kind", "infirmary")).Ok, "infirmary inspection starts");
        model.Perform("interaction_input", C.Obj("operation", "hold", "seconds", 2d));
        model.Perform("interaction_input", C.Obj("operation", "hold", "seconds", 2d));
        string session = D.S(model.InteractionSnapshot(), "id");
        Check(D.S(model.InteractionSnapshot(), "status") == "ready", "infirmary inspection reaches ready");
        Check(model.Perform("interaction_finish", C.Obj("session", session)).Ok, "ready infirmary inspection commits authored observation");
        int now = C.Now(model.State), journal = C.L(model.State, "journal").Count;
        Check(model.Perform("interaction_finish", C.Obj("session", session)).Ok && C.Now(model.State) == now && C.L(model.State, "journal").Count == journal, "infirmary completion cannot duplicate time or observations");
        Check(Valid(model), "completed infirmary operation is persistable");
    }
    public static int Main()
    {
        Directory.CreateDirectory(Root);
        foreach (Action test in new Action[] { FinaleDeathRoundTrip, InvalidStateDoesNotOverwriteSave, BackupRecovery, HistoricTerminalSaveRecovery, SocialConsequencesIncludeCopies, RepairRequiresFirstStartup, MorningWaitsUntilSeven, InfirmaryInspectionCommitsOnce })
        {
            try { test(); }
            catch (Exception error) { failures++; Console.WriteLine("FAIL exception: " + test.Method.Name + ": " + error); }
        }
        Console.WriteLine("Audit regression checks: " + checks + "; failures: " + failures);
        return failures == 0 ? 0 : 1;
    }
}
