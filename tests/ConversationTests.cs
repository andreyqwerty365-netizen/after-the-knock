using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class ConversationTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var c=GameContent.Load("Assets/StreamingAssets");var m=new GameModel(c,"tests/artifacts/conversations");m.NewGame();
        foreach(var story in C.L(c,"character_stories").Select(D.Map))
        {
            string id=D.S(story,"npc");var p=C.Npc(m.State,id);p["status"]="resident";p["location"]="kitchen";
            Check(m.ConversationOptions(id).Count>=4,id+" has addressable practical and personal questions");
            var topic=m.ConversationOptions(id).FirstOrDefault();if(topic==null)continue;
            Check(m.Perform("conversation_question",C.Obj("npc",id,"topic",D.S(topic,"id"))).Ok,id+" gives an actual authored answer");
            string answer=D.S(C.M(p,"current_dialogue"),"text");Check(answer.Length>25,id+" answer is meaningful");
            int at=C.Now(m.State),entries=C.L(m.State,"journal").Count;m.Perform("conversation_question",C.Obj("npc",id,"topic",D.S(topic,"id")));
            Check(C.Now(m.State)==at&&C.L(m.State,"journal").Count==entries,id+" repeated question is free and not duplicated in journal");
            string before=Json.Stringify(m.State);Check(!m.Perform("conversation_question",C.Obj("npc",id,"topic","unknown")).Ok&&before==Json.Stringify(m.State),id+" unavailable answer is atomic");
        }
        m.NewGame();C.Npc(m.State,"lev")["status"]="isolated";C.Npc(m.State,"lev")["location"]="storage";
        Check(m.Perform("conversation_question",C.Obj("npc","lev","topic","work")).Ok&&D.S(C.M(C.Npc(m.State,"lev"),"current_dialogue"),"text").Contains("запер"),"isolated Lev remembers the player's decision");
        m.NewGame();Check(!m.ConversationOptions("vera").Any(t=>D.S(t,"id")=="recording"),"Vera's late confession is not exposed in first meeting");
        Check(m.SaveGame("tests/artifacts/conversations/memory.json"),"conversation memory uses a valid save");
        m.Perform("conversation_question",C.Obj("npc","vera","topic","house"));m.SaveGame("tests/artifacts/conversations/memory.json");
        var other=new GameModel(c,"tests/artifacts/conversations/reload");other.NewGame();Check(other.LoadGame("tests/artifacts/conversations/memory.json")&&!other.ConversationOptions("vera").Any(t=>D.S(t,"id")=="house")&&D.B(C.M(other.State,"flags"),"conversation_heard_vera_house"),"heard questions remain remembered without being offered again after reload");
        m.NewGame();m.Perform("opening_start");Check(m.Perform("prologue_latch",C.Obj("operation","pin")).Ok,"latch pin is a real persisted action");
        string snapshot=Json.Stringify(m.State);Check(!m.Perform("prologue_latch",C.Obj("operation","slide")).Ok&&snapshot==Json.Stringify(m.State),"bar cannot be moved before releasing pressure");
        foreach(int delta in new[]{40,40,30})m.Perform("prologue_latch",C.Obj("operation","turn","delta",delta));Check(m.Perform("prologue_latch",C.Obj("operation","slide")).Ok&&D.I(C.M(m.State,"flags"),"opening_latch_stage")==3,"rotation opens the physically staged bar");
        m.NewGame();m.Perform("opening_start");
        Check(m.Perform("prologue_tune",C.Obj("value",.64)).Ok,"bunker radio accepts actual dial input");
        Check(m.Perform("prologue_signal",C.Obj("seconds",1.5)).Ok&&D.B(C.M(m.State,"flags"),"opening_prologue_heard"),"message emerges only after sustained reception");
        snapshot=Json.Stringify(m.State);Check(!m.Perform("prologue_tune",C.Obj("value",double.NaN)).Ok&&snapshot==Json.Stringify(m.State),"invalid tuning is atomic");
        m.SaveGame("tests/artifacts/conversations/prologue.json");other.LoadGame("tests/artifacts/conversations/prologue.json");
        Check(D.B(C.M(other.State,"flags"),"opening_prologue_heard")&&D.F(C.M(other.State,"flags"),"opening_prologue_tuning")==.64,"prologue controls survive save and reload");
        foreach(var story in C.L(c,"character_stories").Select(D.Map))
        {
            string id=D.S(story,"npc");var quiet=D.Clone(c);quiet["events"]=new System.Collections.Generic.List<object>();quiet["horror"]=C.Obj("enabled",false);
            var person=new GameModel(quiet,"tests/artifacts/conversations/gated-"+id);person.NewGame();person.State["day"]=14;
            C.Npc(person.State,id)["status"]="resident";C.Npc(person.State,id)["location"]="kitchen";
            C.M(person.State,"flags")["opening_profile"]=true;C.M(person.State,"flags")["opening_complete"]=true;
            Check(person.Perform("story_begin",C.Obj("npc",id)).Ok&&D.S(C.M(person.State,"flags"),"story_active_"+id)==id+"_01",id+" has an authored first personal scene");
            Check(person.Perform("story_choice",C.Obj("npc",id,"choice","listen")).Ok&&!CharacterStorySystem.Available(person.State,person.Content,id).Any(s=>D.S(s,"id")==id+"_02"),id+" history does not advance from elapsed days alone");
            if(id=="lev")
            {
                Check(!person.ConversationOptions(id).Any(t=>D.S(t,"id")=="followup_02"),"Lev cannot refer to an unheard companion before the player asks about him");
                Check(person.Perform("conversation_question",C.Obj("npc",id,"topic","companion")).Ok,"real companion question supplies knowledge required for Lev followup");
            }
            Check(person.Perform("conversation_question",C.Obj("npc",id,"topic","followup_02")).Ok&&CharacterStorySystem.Available(person.State,person.Content,id).Any(s=>D.S(s,"id")==id+"_02"),id+" relevant question unlocks the next personal scene");
        }
        Console.WriteLine("Conversations: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
