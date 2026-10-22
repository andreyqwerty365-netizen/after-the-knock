using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MedicineCabinetTests
{
    static int checks,failures;
    static readonly List<string> directories=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("MedicineCabinetSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(int seed=3)
    {
        var content=D.Clone(GameContent.Load("Assets/StreamingAssets"));content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);content["pacing"]=C.Obj("enabled",false);
        string directory=Path.Combine(Path.GetTempPath(),"medicine-cabinet-"+Guid.NewGuid().ToString("N"));directories.Add(directory);var m=new GameModel(content,directory);m.NewGame();C.M(m.State,"modernization")["seed"]=seed;m.State["day"]=2;m.State["minute"]=1000;TimeCycleSystem.Begin(m.State,m.Content);return m;
    }
    static ActionResult Command(GameModel m,string name,params object[] args)
    {var p=C.Obj(args);if(!p.ContainsKey("source"))p["source"]="medicine_cabinet";return m.Perform("medicine_cabinet_"+name,p);}
    static ActionResult Move(GameModel m,string part,object value)=>Command(m,"move","part",part,"value",value);
    static bool Open(GameModel m)=>Command(m,"enable").Ok&&Move(m,"latch",1d).Ok&&Move(m,"door",1d).Ok;
    static bool Read(GameModel m,int index)=>Command(m,"pick","index",index).Ok&&Command(m,"rotate","index",index,"value",.5d).Ok&&Command(m,"observe","index",index,"angle",.5d).Ok;
    static string Story(GameModel m)
    {var s=D.Clone(m.State);var f=C.M(s,"flags");foreach(string key in f.Keys.Where(k=>k.StartsWith("medicine_cabinet_",StringComparison.Ordinal)).ToArray())f.Remove(key);C.M(s,"modernization").Remove("next_auto_slot");return Json.Stringify(s);}
    static void Invalid(GameModel m,string command,string label,params object[] args)
    {string before=Json.Stringify(m.State);Check(!Command(m,command,args).Ok&&before==Json.Stringify(m.State),label);}
    public static int Main()
    {
        try
        {
            foreach(int target in Enumerable.Range(0,3))
            {
                var shuffled=Fresh(3+target);string initialState=Json.Stringify(shuffled.State);
                Check(D.I(Snapshot(shuffled),"target_index",-1)==target&&Json.Stringify(shuffled.State)==initialState,"unopened room cabinet previews the same stable layout without mutation: "+target);
                Check(Open(shuffled),"shuffled cabinet opens for target "+target);
                var shuffledState=Snapshot(shuffled);
                Check(D.I(shuffledState,"target_index",-1)==target&&Enumerable.Range(0,3).Count(i=>D.I(shuffledState,"status_"+i,-1)==0)==1&&D.I(shuffledState,"status_"+target,-1)==0&&Enumerable.Range(0,3).Select(i=>D.I(shuffledState,"status_"+i,-1)).OrderBy(i=>i).SequenceEqual(new[]{0,1,2}),"new-game seed shuffles exactly one usable and two distinct unusable bottles: "+target);
                foreach(int wrong in Enumerable.Range(0,3).Where(i=>i!=target))
                {Check(Read(shuffled,wrong),"shuffled wrong label can be read: "+wrong);Invalid(shuffled,"place","each shuffled unusable bottle rejected","index",wrong);Command(shuffled,"return");}
                Check(Read(shuffled,target)&&Command(shuffled,"place","index",target).Ok&&Move(shuffled,"door",0d).Ok&&Move(shuffled,"latch",0d).Ok&&D.B(Snapshot(shuffled),"ready"),"any usable shelf position can complete preparation: "+target);
                string shuffledSave=Path.Combine(directories.Last(),"shuffled.json");Check(shuffled.SaveGame(shuffledSave),"shuffled layout saves");var reloaded=Fresh(99);Check(reloaded.LoadGame(shuffledSave)&&Json.Stringify(Snapshot(reloaded))==Json.Stringify(Snapshot(shuffled)),"shuffled layout and readiness survive reload with another seed");
                string unchanged=Json.Stringify(reloaded.State);Check(Command(reloaded,"enable").Ok&&unchanged==Json.Stringify(reloaded.State),"reopening never reshuffles bottles");
            }
            var legacy=Fresh(5);Flags(legacy)["medicine_cabinet_flow"]=true;Flags(legacy)["medicine_cabinet_selected"]=0;Flags(legacy)["medicine_cabinet_read_0"]=true;string legacyBefore=Json.Stringify(legacy.State);
            Check(D.I(Snapshot(legacy),"target_index",-1)==0&&D.B(Snapshot(legacy),"ready")&&Command(legacy,"enable").Ok&&Json.Stringify(legacy.State)==legacyBefore,"legacy enabled cabinet retains first usable bottle and readiness without mutation");
            var m=Fresh();string before=Json.Stringify(m.State);var s=Snapshot(m);
            Check(s.ContainsKey("enabled")&&!D.B(s,"enabled")&&D.I(s,"held",-9)==-1&&D.I(s,"selected",-9)==-1&&D.I(s,"target_index",-9)==0&&!D.B(s,"ready")&&before==Json.Stringify(m.State),"snapshot supplies legacy-safe defaults without mutation");
            Invalid(m,"move","disabled cabinet rejects movement","part","latch","value",1d);
            string story=Story(m);Check(m.Perform("medicine_cabinet_enable").Ok&&D.B(Snapshot(m),"enabled")&&story==Story(m),"enable needs no source and never changes story economics");
            s=Snapshot(m);Check(D.F(s,"door")==0&&D.F(s,"latch")==0&&Enumerable.Range(0,3).All(i=>s.ContainsKey("angle_"+i)&&D.F(s,"angle_"+i)==0&&s.ContainsKey("read_"+i)&&!D.B(s,"read_"+i)),"enabled cabinet starts closed with three unread bottles");
            Invalid(m,"move","latched door is blocked","part","door","value",1d);Check(Move(m,"latch",.94d).Ok,"latch has continuous travel");Invalid(m,"move","partial latch cannot release door","part","door","value",.1d);
            Check(Move(m,"latch",.95d).Ok&&Move(m,"door",.94d).Ok,"latch threshold permits partial door");Invalid(m,"pick","partial door denies access","index",0);Invalid(m,"move","open door blocks closing latch","part","latch","value",.5d);
            Check(Move(m,"door",.05d).Ok&&Move(m,"latch",0d).Ok&&!D.B(Snapshot(m),"ready"),"unprepared cabinet can be closed and postponed");
            foreach(object value in new object[]{-.01d,1.01d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,".5",true,null})
            {
                Invalid(m,"move","invalid move value: "+(value??"null"),"part","latch","value",value);
                Invalid(m,"rotate","invalid rotation value: "+(value??"null"),"index",0,"value",value);
                Invalid(m,"observe","invalid observation angle: "+(value??"null"),"index",0,"angle",value);
            }
            Invalid(m,"move","unknown part rejected","part","shelf","value",1d);
            foreach(string action in new[]{"move","pick","rotate","observe","place","return"})
                foreach(object source in new object[]{"fuel_transfer","",null,true})Invalid(m,action,"source required for "+action,"source",source,"part","latch","value",.5d,"index",0,"angle",.5d);
            Check(Open(m),"cabinet reopens after postponement");
            foreach(object index in new object[]{-1,3,.5d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,"0",true,null})
                foreach(string action in new[]{"pick","rotate","observe","place"})Invalid(m,action,"invalid index for "+action+": "+(index??"null"),"index",index,"value",.5d,"angle",.5d);
            Invalid(m,"rotate","bottle must be held to rotate","index",0,"value",.5d);Invalid(m,"observe","bottle must be held to read","index",0,"angle",.5d);Invalid(m,"place","bottle must be held to place","index",0);
            Check(Command(m,"pick","index",1).Ok&&D.I(Snapshot(m),"held")==1,"pick wrong bottle for inspection");Invalid(m,"pick","only one held bottle","index",0);Invalid(m,"move","held bottle blocks door closing","part","door","value",.5d);
            Invalid(m,"rotate","cannot rotate a different bottle","index",0,"value",.5d);Invalid(m,"observe","cannot read a different bottle","index",0,"angle",.5d);Invalid(m,"place","cannot place a different bottle","index",0);
            Invalid(m,"observe","read flag cannot fake visible label","index",1,"angle",0d,"read",true);Invalid(m,"observe","submitted front angle cannot bypass actual back angle","index",1,"angle",.5d);
            Check(Command(m,"rotate","index",1,"value",.5d).Ok,"rotation changes persisted display angle");Invalid(m,"observe","back-facing display payload cannot read label","index",1,"angle",.3d);
            Check(Command(m,"observe","index",1,"angle",.5d).Ok&&D.B(Snapshot(m),"read_1"),"front-facing held bottle records label reading");Invalid(m,"place","wrong read bottle rejected without penalties","index",1);
            int changes=0;m.Changed+=()=>changes++;before=Json.Stringify(m.State);Check(Command(m,"observe","index",1,"angle",.5d).Ok&&changes==0&&before==Json.Stringify(m.State),"duplicate observe does not notify or autosave");
            Check(Command(m,"return").Ok&&D.I(Snapshot(m),"held")==-1&&D.B(Snapshot(m),"read_1")&&D.F(Snapshot(m),"angle_1")==.5d,"return preserves inspection progress");before=Json.Stringify(m.State);Check(Command(m,"return").Ok&&before==Json.Stringify(m.State),"return with empty hand succeeds without mutation");
            Check(Command(m,"pick","index",0).Ok,"correct bottle picked");Invalid(m,"place","correct unread bottle still cannot be selected","index",0);
            Check(Command(m,"rotate","index",0,"value",.4d).Ok&&Command(m,"observe","index",0,"angle",.4d).Ok,"front label threshold is inclusive");
            string save=Path.Combine(directories[directories.Count-1],"held.json");Check(m.SaveGame(save),"partial held inspected state saves");var loaded=Fresh();Check(loaded.LoadGame(save)&&Json.Stringify(Snapshot(loaded))==Json.Stringify(Snapshot(m)),"all partial state survives reload");m=loaded;
            before=Json.Stringify(m.State);Check(Command(m,"enable").Ok&&before==Json.Stringify(m.State),"re-enable preserves partial state");
            story=Story(m);Check(Command(m,"place","index",0).Ok&&D.I(Snapshot(m),"selected")==0&&D.I(Snapshot(m),"held")==-1&&!D.B(Snapshot(m),"ready")&&story==Story(m),"correct placement selects bottle without healing or assignment");
            Check(Command(m,"return").Ok&&D.I(Snapshot(m),"selected")==0,"empty-hand return preserves tray selection");Check(Command(m,"pick","index",0).Ok&&D.I(Snapshot(m),"selected")==-1,"picking from tray clears selection");
            Check(Command(m,"return").Ok&&D.I(Snapshot(m),"selected")==-1&&Read(m,0)&&Command(m,"place","index",0).Ok,"returned bottle can be picked and selected again");
            Check(Move(m,"door",.05d).Ok&&!D.B(Snapshot(m),"ready")&&Move(m,"latch",.05d).Ok&&D.B(Snapshot(m),"ready"),"ready needs selected read bottle empty hand closed door and latch");
            save=Path.Combine(directories[directories.Count-1],"ready.json");Check(m.SaveGame(save),"ready cabinet saves");loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"ready"),"ready state survives reload");
            m=Fresh();Flags(m)["cycle_phase"]="night";Flags(m)["cycle_rain_forecast"]=true;Flags(m)["energy"]=0d;m.State["minute"]=1200;story=Story(m);
            Check(Open(m)&&Read(m,0)&&Command(m,"place","index",0).Ok&&Move(m,"door",0d).Ok&&Move(m,"latch",0d).Ok&&D.B(Snapshot(m),"ready")&&story==Story(m),"night physical flow costs no time energy resources and never ticks rain");
            foreach(string gate in new[]{"pending","ending","mainline"})
            {m=Fresh();Open(m);if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")m.State["ending"]="death";if(gate=="mainline"){Flags(m)["mainline_enabled"]=true;Flags(m)["mainline_operation_active"]=true;}Invalid(m,"enable",gate+" guard denies enable");Invalid(m,"move",gate+" guard denies physical move","part","door","value",0d);}
            foreach(bool enable in new[]{false,true})
            {m=Fresh();if(enable)Command(m,"enable");C.Npc(m.State,"vera")["health"]=35d;Check(m.Perform("assign",C.Obj("npc","vera","task","treat","room","infirmary")).Ok,"original treatment available with cabinet enabled="+enable);Check(!m.Perform("assign",C.Obj("npc","vera","task","treat","room","kitchen")).Ok,"original room restriction remains");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string directory in directories)if(Directory.Exists(directory))Directory.Delete(directory,true);}
        Console.WriteLine("MedicineCabinet: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
