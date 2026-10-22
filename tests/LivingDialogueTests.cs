using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class LivingDialogueTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static bool Topic(GameModel m,string id)=>m.ConversationOptions("vera").Any(t=>D.S(t,"id")==id);
    public static int Main()
    {
        var c=GameContent.Load("Assets/StreamingAssets");var m=new GameModel(c,"tests/artifacts/living-dialogues");m.NewGame();m.Perform("opening_start");
        Check(m.ConversationOptions("vera").Count==1&&Topic(m,"sit"),"Vera invites player to sit before the full conversation");
        Check(!m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok,"initial invitation cannot be bypassed");
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok&&Topic(m,"plan"),"joining Vera unlocks the plan");
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&!Topic(m,"plan"),"asked questions disappear");
        string snapshot=Json.Stringify(m.State);
        Check(!m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&snapshot==Json.Stringify(m.State),"repeating a question is rejected atomically");
        Check(m.ConversationOptions("vera").Any(t=>D.S(t,"id")=="rest_offer"&&D.B(t,"contextual")),"reply to the current plan is shown in context");
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","rest_offer")).Ok&&Topic(m,"settled")&&!Topic(m,"keep_moving"),"authored mutually exclusive response branches remain intact");
        string save="tests/artifacts/living-dialogues/remembered.json";Check(m.SaveGame(save),"conversation can save");var restored=new GameModel(c,"tests/artifacts/living-dialogues/reload");restored.NewGame();
        Check(restored.LoadGame(save)&&!Topic(restored,"plan")&&Topic(restored,"settled"),"save preserves both question memory and unfinished branch");
        m.State["visitor"]="lev";m.State["minute"]=1200;C.Npc(m.State,"lev")["status"]="outside";C.M(m.State,"flags")["visitor_until"]=1500;
        Check(D.S(m.ExteriorSnapshot("door"),"title").Contains("Лев"),"the name spoken in the arrival introduction is already known");
        Check(D.S(m.ExteriorSnapshot("door"),"description").Contains("креплении"),"first generator remark explains the fixed frame and leads to its mounting");
        Check(m.QuestionOptions().Any(q=>D.S(q,"id")=="mechanic"&&D.B(q,"contextual")),"generator remark offers a mechanic follow-up");
        Check(!m.QuestionOptions().Any(q=>D.S(q,"id")=="companion"),"no unmotivated question about companions");
        Check(!m.Perform("door_question",C.Obj("question","mounting")).Ok,"technical follow-up waits for a mechanic explanation");
        Check(m.Perform("door_question",C.Obj("question","mechanic")).Ok&&m.QuestionOptions().Any(q=>D.S(q,"id")=="mounting"&&D.B(q,"contextual")),"mechanic answer unlocks mounting clarification");
        Check(m.Perform("door_question",C.Obj("question","home")).Ok&&m.QuestionOptions().Any(q=>D.S(q,"id")=="shelter"),"home question unlocks where he sheltered");
        Check(!m.Perform("door_question",C.Obj("question","identity")).Ok&&D.S(m.ExteriorSnapshot("door"),"title").Contains("Лев"),"a redundant name question is rejected without losing his introduction");
        Check(!m.QuestionOptions().Any(q=>D.S(q,"id")=="identity"),"asked visitor questions disappear");
        C.M(m.State,"flags")["opening_visitor_resolved"]=true;
        Check(!OpeningSystem.ReflectionReady(m.State)&&!OpeningSystem.Goal(m.State).Contains("зеркал"),"first night does not introduce a mirror duty");
        m.State["day"]=2;
        Check(!OpeningSystem.ReflectionReady(m.State),"day two alone does not introduce reflection checking");
        C.M(m.State,"flags")["radio_checked"]=true;
        Check(D.B(NarrativeSystem.Answer(m.State,c,"vera","reflection_lead"),"ok")&&OpeningSystem.ReflectionReady(m.State),"resident narrative lead unlocks reflection checking on day two");
        var resident=new GameModel(c,"tests/artifacts/living-dialogues/resident");resident.NewGame();C.Npc(resident.State,"lev")["status"]="resident";
        Check(resident.ConversationOptions("lev").Any(t=>D.S(t,"id")=="work"&&D.B(t,"contextual")),"resident greeting about the generator offers its practical follow-up immediately");
        var broadcast=new GameModel(c,"tests/artifacts/living-dialogues/broadcast");broadcast.NewGame();broadcast.Perform("opening_start");C.M(broadcast.State,"flags")["generator_started"]=true;
        broadcast.Perform("radio");
        Check(C.L(broadcast.State,"log").OfType<string>().Any(t=>t.Contains("Прямой солнечный свет обжигает")&&t.Contains("Туман не защищает")&&t.Contains("между укрытиями")&&!t.Contains("Вера:")),"broadcast itself gives the full warning without speaking for absent Vera");
        Console.WriteLine("Living dialogues: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
