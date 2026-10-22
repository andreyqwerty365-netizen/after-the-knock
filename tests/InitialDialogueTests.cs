using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class InitialDialogueTests
{
    static int checks, failures;
    static void Check(bool ok, string label) { checks++; if (!ok) { failures++; Console.WriteLine("FAIL: " + label); } }
    static bool Offered(GameModel m, string npc, string topic) => NarrativeSystem.Topics(m.State, m.Content, npc).Any(t => D.S(t, "id") == topic);
    static GameModel Fresh(Dictionary<string, object> content, string npc)
    {
        var model = new GameModel(content, "tests/artifacts/initial-dialogues"); model.NewGame();
        model.State["minute"] = 980;
        var person = C.Npc(model.State, npc); person["status"] = "resident"; person["location"] = "kitchen";
        return model;
    }
    static Dictionary<string, object> Answer(GameModel model, string npc, string topic) => NarrativeSystem.Answer(model.State, model.Content, npc, topic);
    public static int Main()
    {
        var content = GameContent.Load("Assets/StreamingAssets");
        var conversations = new[] {
            new[] { "vera", "plan", "rest_offer", "keep_moving" },
            new[] { "lev", "work", "warm_first", "inspect_together" },
            new[] { "nina", "work", "prepare_clean", "ask_exam" }
        };
        foreach (var conversation in conversations)
        {
            string npc = conversation[0], root = conversation[1];
            var first = Fresh(content, npc);
            Check(NarrativeSystem.Topics(first.State, content, npc).Count <= 4, npc + " starts with a short set of questions");
            foreach (string response in conversation.Skip(2))
                Check(!Offered(first, npc, response), npc + " response waits for its own opening question: " + response);
            Check(!Offered(first, npc, "settled"), npc + " closing line waits for an actual choice");
            var endings = new List<string>();
            foreach (string response in conversation.Skip(2))
            {
                var model = Fresh(content, npc);
                string snapshot = Json.Stringify(model.State);
                Check(!D.B(Answer(model, npc, response), "ok") && Json.Stringify(model.State) == snapshot,
                    npc + " hidden response cannot be invoked before the question");
                var opening = Answer(model, npc, root);
                Check(D.B(opening, "ok") && Offered(model, npc, response), npc + " question opens the authored response");
                Check(D.B(Answer(model, npc, response), "ok") && Offered(model, npc, "settled"), npc + " choice reaches a closing line");
                Check(conversation.Skip(2).All(choice => !Offered(model, npc, choice)), npc + " selected response removes both incompatible alternatives");
                string chosenSnapshot = Json.Stringify(model.State);
                string otherChoice = conversation.Skip(2).First(choice => choice != response);
                Check(!D.B(Answer(model, npc, otherChoice), "ok") && Json.Stringify(model.State) == chosenSnapshot,
                    npc + " incompatible response cannot be invoked after choosing");
                var ending = Answer(model, npc, "settled");
                Check(D.B(ending, "ok") && D.S(ending, "text").Length > 35, npc + " branch has a complete closing reply");
                endings.Add(D.S(ending, "text"));
                int entries = C.L(model.State, "journal").Count;
                string completed=Json.Stringify(model.State);
                Check(!D.B(Answer(model, npc, root), "ok") && Json.Stringify(model.State)==completed && C.L(model.State, "journal").Count == entries,
                    npc + " repeating a completed question is rejected without changing evidence");
                string path = Path.Combine("tests/artifacts/initial-dialogues", npc + "-" + response + ".json");
                Check(model.SaveGame(path), npc + " choice and ending save");
                var restored = Fresh(content, npc);
                Check(restored.LoadGame(path) && !Offered(restored, npc, "settled") && D.S(C.M(C.Npc(restored.State,npc),"current_dialogue"), "text") == endings.Last(),
                    npc + " chosen response survives loading");
            }
            Check(endings.Distinct().Count() == 2, npc + " closing reply reacts to the chosen response");
        }
        var vera = Fresh(content, "vera");
        Check(!Offered(vera, "vera", "recording"), "Vera's confession stays gated by her later story");
        Check(D.B(Answer(vera, "vera", "plan"), "ok") && D.B(C.M(vera.State, "flags"), "opening_vera"), "Vera's rewritten plan still advances the opening");
        var isolated = Fresh(content, "lev"); C.Npc(isolated.State, "lev")["status"] = "isolated";
        Check(D.S(Answer(isolated, "lev", "work"), "text").Contains("запер"), "Lev acknowledges isolation instead of pretending to work in the room");
        foreach (var conversation in conversations)
        {
            string npc = conversation[0];
            foreach (string response in conversation.Skip(2))
            {
                var model = Fresh(content, npc); C.Npc(model.State, npc)["status"] = "isolated";
                foreach (string topic in new[] { conversation[1], response, "settled" })
                {
                    string line = D.S(Answer(model, npc, topic), "text");
                    Check(line.Contains("двер") || line.Contains("запер"), npc + " isolated branch acknowledges the physical separation: " + topic);
                }
            }
        }
        Console.WriteLine("Initial dialogues: " + checks + " checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
