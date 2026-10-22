using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class DialogueResourceLogicRegressionTests
{
    static int checks, failures, serial;
    static void Check(bool ok, string label)
    {
        checks++;
        if (!ok) { failures++; Console.WriteLine("FAIL: " + label); }
    }

    static GameModel Prepared(string npc, string scene, string resource, double balance)
    {
        var model = new GameModel(GameContent.Load("Assets/StreamingAssets"),
            "tests/artifacts/dialogue-resource-regression/case-" + (++serial));
        model.NewGame();
        if (!model.Perform("opening_start", C.Obj("manual_cycle", true)).Ok ||
            !model.Perform("mainline_start").Ok)
            throw new Exception("The real chapter entry failed.");

        // Prepare a free resident after the prologue; unrelated survival stock is ample.
        int day = npc == "mark" ? 4 : 2;
        var flags = C.M(model.State, "flags");
        flags["opening_complete"] = true;
        flags["opening_prologue_finished"] = true;
        flags["opening_visitor_resolved"] = true;
        flags["cycle_phase"] = "morning";
        flags["energy"] = 20d;
        flags["energy_limit"] = 20d;
        flags["energy_day"] = day;
        model.State["day"] = day;
        model.State["minute"] = 480;
        model.State["visitor"] = "";
        C.M(model.State, "pending_event").Clear();
        C.L(model.State, "tasks").Clear();
        C.M(model.State, "horror_state")["active"] = "";
        C.M(model.State, "horror_state")["next_at"] = 1000000;
        foreach (string key in C.M(model.State, "resources").Keys.ToList())
            C.M(model.State, "resources")[key] = 1000d;
        C.M(model.State, "resources")[resource] = balance;
        var resident = ModernizationSystem.Entity(model.State, npc);
        resident["status"] = "resident";
        resident["location"] = "kitchen";
        resident["current_task"] = "";
        resident["health"] = 100d;
        resident["fatigue"] = 0d;
        if (scene == "mark_02")
        {
            flags["story_done_mark_mark_01"] = true;
            flags["narrative_hook_mark_02"] = true;
        }
        foreach (var arrival in C.L(MainlineSystem.Definition(model.Content), "arrivals")
            .Select(D.Map).Where(a => D.I(a, "day") <= day))
        {
            string id = D.S(arrival, "id");
            C.L(C.M(model.State, "campaign_state"), "claimed_arrivals").Add(id);
            flags["campaign_arrival_" + id] = true;
            flags["event_" + id] = true;
        }
        return model;
    }

    static void ChoiceNeedsNoStock(string npc, string scene, string choice, string resource)
    {
        string label = scene + "/" + choice;
        var model = Prepared(npc, scene, resource, 0d);
        var begin = model.Perform("story_begin", C.Obj("npc", npc));
        Check(begin.Ok && D.S(model.LastSceneResult, "id") == scene,
            label + " is offered from real merged content at zero " + resource);
        var answer = model.Perform("story_choice", C.Obj("npc", npc, "choice", choice));
        Check(answer.Ok, label + " succeeds at zero " + resource + ": " + answer.Message);
        Check(D.B(C.M(model.State, "flags"), "story_done_" + npc + "_" + scene),
            label + " records the completed scene through GameModel");

        var direct = Prepared(npc, scene, resource, 7d);
        begin = direct.Perform("story_begin", C.Obj("npc", npc));
        Check(begin.Ok && D.S(direct.LastSceneResult, "id") == scene,
            label + " opens the same loaded scene with existing stock");
        string stockBefore = Json.Stringify(C.M(direct.State, "resources"));
        // Resolve omits clock/survival drain, isolating the authored choice's direct cost.
        var result = CharacterStorySystem.Resolve(direct.State, direct.Content, npc, choice);
        Check(D.B(result, "ok"), label + " resolves in the real story runner");
        Check(Json.Stringify(C.M(direct.State, "resources")) == stockBefore,
            label + " directly preserves every resource, including existing " + resource);
    }

    public static int Main()
    {
        try
        {
            ChoiceNeedsNoStock("vera", "vera_01", "act", "materials");
            ChoiceNeedsNoStock("lev", "lev_01", "act", "materials");
            ChoiceNeedsNoStock("nina", "nina_01", "act", "medicine");
            ChoiceNeedsNoStock("mark", "mark_02", "listen", "food");
        }
        catch (Exception e) { failures++; Console.WriteLine("FAIL exception: " + e); }
        Console.WriteLine("Dialogue resources: " + checks + " checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
