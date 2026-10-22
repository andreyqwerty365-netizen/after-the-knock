using System;
using System.Linq;
using AfterTheKnock;

public static class EnergyLegacyOpeningTests
{
    const string Root=".runtime/player-fixes-six-20261018/energy/legacy-early/";
    static void Require(bool condition,string message)
    {if(!condition)throw new InvalidOperationException(message);}
    static void Do(GameModel model,string action,System.Collections.Generic.Dictionary<string,object> payload=null)
    {var result=model.Perform(action,payload);Require(result.Ok,action+": "+result.Message);}
    public static int Main()
    {
        try
        {
            var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"fresh");model.NewGame();
            Do(model,"opening_start",C.Obj("manual_cycle",true,"story_progression",true));
            Do(model,"mainline_start");
            foreach(string operation in new[]{"pin","turn","turn","slide"})Do(model,"prologue_latch",C.Obj("operation",operation,"delta",55));
            Do(model,"prologue_open",C.Obj("delta",55));Do(model,"prologue_tune",C.Obj("value",.64));
            Do(model,"prologue_signal",C.Obj("seconds",1.5));Do(model,"prologue_reply");Do(model,"opening_arrive");
            var flags=C.M(model.State,"flags");Require(!D.B(flags,"opening_vera"),"the legacy fixture precedes the essential Vera question");
            // Only legacy compatibility fixtures modify flags directly: old builds
            // permitted spending all ten forces here and had no migration marker.
            flags.Remove("opening_generator_energy_version");flags["energy"]=0d;
            int now=C.Now(model.State);double sanity=D.F(model.State,"sanity"),fatigue=D.F(C.M(model.State,"player"),"fatigue");
            string supplies=Json.Stringify(C.M(model.State,"resources"));string path=Root+"old-save.json";
            Require(model.SaveGame(path),"old zero-energy save validates");
            var restored=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"restored");
            Require(restored.LoadGame(path),"old zero-energy save loads");
            Require(restored.Energy==4,"legacy pre-Vera save recovers three repair forces and one essential conversation force");
            Require(C.Now(restored.State)==now&&D.F(restored.State,"sanity")==sanity&&D.F(C.M(restored.State,"player"),"fatigue")==fatigue&&Json.Stringify(C.M(restored.State,"resources"))==supplies,"migration preserves time, supplies and existing consequences");
            Do(restored,"conversation_question",C.Obj("npc","vera","topic","sit"));
            Do(restored,"conversation_question",C.Obj("npc","vera","topic","plan"));
            Require(restored.Energy==3&&D.B(C.M(restored.State,"flags"),"opening_vera"),"the recovered mandatory conversation still costs one force and leaves the full repair reserve");
            Do(restored,"story_progression_enable");Do(restored,"story_progression_enable");
            Require(restored.Energy==3,"repeated enable cannot refund the spent conversation force");
            path=Root+"migrated-save.json";
            Require(restored.SaveGame(path)&&restored.LoadGame(path)&&restored.Energy==3,"saving and loading cannot refund the spent conversation force");
            Console.WriteLine("Legacy early opening recovery: OK");return 0;
        }
        catch(Exception error){Console.WriteLine("FAIL: "+error);return 1;}
    }
}
