using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MapInspectionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("MapInspectionSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh()
    {
        var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);
        content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>(),"finale",C.Obj("start_day",14,"end_day",16,"routes",new List<object>{C.Obj("id","boardwalk","title","Настил","description","Настил.","requirements",C.Obj("resources",C.Obj("materials",2))),C.Obj("id","service_hatch","title","Лаз","description","Лаз.","requirements",C.Obj("resources",C.Obj("fuel",1)))}));
        C.M(content,"modernization")["finale"]=C.Obj("routes",new List<object>{C.Obj("id","boardwalk","stages",new List<object>{C.Obj("id","cross","title","Выход","text","Идите.","action","cross","completion","Вышли.")}),C.Obj("id","service_hatch","stages",new List<object>{C.Obj("id","light","title","Свет","text","Фонарь.","action","share_light","completion","Свет готов.")})});
        var m=new GameModel(content,Path.Combine(Path.GetTempPath(),"map-inspection-"+Guid.NewGuid().ToString("N")));m.NewGame();m.State["day"]=14;return m;
    }
    static ActionResult Move(GameModel m,string part,object value,string source="map_inspection")=>m.Perform("map_inspection_move",C.Obj("source",source,"part",part,"value",value));
    static ActionResult Select(GameModel m,string route,string source="map_inspection")=>m.Perform("map_inspection_select",C.Obj("source",source,"route",route));
    static bool Unfold(GameModel m)=>Move(m,"clip",1d).Ok&&Move(m,"first",1d).Ok&&Move(m,"second",1d).Ok;
    static string Story(GameModel m)
    {var state=D.Clone(m.State);var flags=C.M(state,"flags");foreach(string key in flags.Keys.Where(k=>k.StartsWith("map_inspection_",StringComparison.Ordinal)).ToArray())flags.Remove(key);C.M(state,"modernization").Remove("next_auto_slot");return Json.Stringify(state);}
    static bool Reload(GameModel m,out GameModel loaded)
    {
        string path=Path.Combine(Path.GetTempPath(),"map-partial-"+Guid.NewGuid().ToString("N")+".json");loaded=Fresh();
        try{return m.SaveGame(path)&&loaded.LoadGame(path);}finally{foreach(string suffix in new[]{"",".bak"})if(File.Exists(path+suffix))File.Delete(path+suffix);}
    }
    public static int Main()
    {
        try
        {
            var m=Fresh();string before=Json.Stringify(m.State);var s=Snapshot(m);
            Check(!D.B(s,"enabled")&&!Flags(m).Keys.Any(k=>k.StartsWith("map_inspection_"))&&before==Json.Stringify(m.State),"legacy snapshot does not opt in or mutate state");
            Check(!Move(m,"clip",1d).Ok&&!Select(m,"boardwalk").Ok&&before==Json.Stringify(m.State),"legacy map cannot gesture or select without opt-in");
            Check(m.Perform("map_inspection_enable").Ok&&D.B(Flags(m),"map_inspection_flow")&&D.I(Flags(m),"map_inspection_version")==1,"first map open lazily enables version one physical flow");
            s=Snapshot(m);Check(new[]{"enabled","version","clip","first","second","route","ready"}.All(s.ContainsKey)&&D.B(s,"enabled")&&D.I(s,"version")==1&&!D.B(s,"ready")&&D.F(s,"clip")==0&&D.F(s,"first")==0&&D.F(s,"second")==0&&D.S(s,"route")=="","snapshot describes clipped folded map without selected route");
            before=Json.Stringify(m.State);Check(!Move(m,"first",1d).Ok&&!Move(m,"second",1d).Ok&&!Select(m,"boardwalk").Ok&&before==Json.Stringify(m.State),"folded map blocks out-of-order panels and route selection atomically");
            Check(!Move(m,"clip",1d,"map").Ok&&!Move(m,"bad",1d).Ok&&!Move(m,"clip",double.NaN).Ok&&!Move(m,"clip",double.PositiveInfinity).Ok&&!Move(m,"clip",-.1d).Ok&&!Move(m,"clip",1.1d).Ok&&!Move(m,"clip","1").Ok&&before==Json.Stringify(m.State),"invalid source part nonnumeric non-finite and out-of-range movements reject atomically");
            string story=Story(m);Check(Move(m,"clip",.6d).Ok&&!Move(m,"first",.1d).Ok,"partial clip displacement remains too small to unfold first panel");
            Check(Reload(m,out var partial)&&Math.Abs(D.F(Snapshot(partial),"clip")-.6)<.001&&!D.B(Snapshot(partial),"ready"),"partial clip survives save reload without committing route");m=partial;
            Check(Move(m,"clip",.95d).Ok&&Move(m,"first",.94d).Ok&&!Move(m,"second",.1d).Ok,"clip clearance permits first panel but nearly open first blocks second");
            before=Json.Stringify(m.State);Check(!Move(m,"clip",0d).Ok&&before==Json.Stringify(m.State),"clip cannot close over unfolded first panel");
            Check(Move(m,"first",.95d).Ok&&Move(m,"second",.4d).Ok&&!D.B(Snapshot(m),"ready"),"second panel persists partial opening without readable full route");
            Check(Reload(m,out partial)&&Math.Abs(D.F(Snapshot(partial),"first")-.95)<.001&&Math.Abs(D.F(Snapshot(partial),"second")-.4)<.001,"both partial panels survive reload");m=partial;
            before=Json.Stringify(m.State);Check(!Move(m,"first",0d).Ok&&!Move(m,"clip",0d).Ok&&before==Json.Stringify(m.State),"second panel blocks closing first and clip without state changes");
            Check(Move(m,"second",.95d).Ok&&D.B(Snapshot(m),"ready")&&D.S(Snapshot(m),"route")=="","fully opened map is ready without automatically choosing or departing");
            before=Json.Stringify(m.State);Check(!Select(m,"unknown").Ok&&!Select(m,"boardwalk","map").Ok&&!m.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&before==Json.Stringify(m.State),"unknown source route and begin without marker are rejected atomically");
            Check(Select(m,"boardwalk").Ok&&D.S(Snapshot(m),"route")=="boardwalk"&&m.FinaleSnapshot().Count==0&&D.S(m.State,"ending")=="","marker chooses known route without starting finale");
            before=Json.Stringify(m.State);Check(m.Perform("map_inspection_enable").Ok&&before==Json.Stringify(m.State),"repeated enable preserves all map progress and route");
            Check(Reload(m,out partial)&&D.B(Snapshot(partial),"ready")&&D.S(Snapshot(partial),"route")=="boardwalk"&&partial.FinaleSnapshot().Count==0,"selected marker and unfolded map survive reload without departure");m=partial;
            Check(story==Story(m),"physical gestures and marker cost no time energy resources or narrative state");
            before=Json.Stringify(m.State);Check(!m.Perform("finale_begin",C.Obj("route","service_hatch")).Ok&&before==Json.Stringify(m.State),"final confirmation must match physically selected route");
            Check(Move(m,"second",.05d).Ok&&Move(m,"first",.05d).Ok&&Move(m,"clip",0d).Ok&&!D.B(Snapshot(m),"ready")&&D.S(Snapshot(m),"route")=="boardwalk","reverse sequential folding retains marker but removes readiness");
            before=Json.Stringify(m.State);Check(!m.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&before==Json.Stringify(m.State),"retained marker on closed map cannot bypass confirmation readiness");
            Check(Unfold(m)&&m.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&D.S(m.FinaleSnapshot(),"route")=="boardwalk","existing finale begins only after full map and matching marker confirmation");
            var blocked=Fresh();blocked.Perform("map_inspection_enable");Unfold(blocked);C.M(blocked.State,"resources")["materials"]=0d;
            Check(Select(blocked,"boardwalk").Ok&&blocked.FinaleSnapshot().Count==0,"route lacking supplies can be planned without departure");before=Json.Stringify(blocked.State);
            Check(!blocked.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&before==Json.Stringify(blocked.State),"physical map never overrides existing route resource requirements");
            Check(Select(blocked,"service_hatch").Ok&&blocked.Perform("finale_begin",C.Obj("route","service_hatch")).Ok,"alternate eligible authored route can be selected and confirmed");
            var early=Fresh();early.State["day"]=1;early.Perform("map_inspection_enable");Unfold(early);Check(Select(early,"boardwalk").Ok&&!early.Perform("finale_begin",C.Obj("route","boardwalk")).Ok,"map planning never bypasses weather window");
            var opening=Fresh();opening.State["day"]=1;opening.Perform("opening_start",C.Obj("manual_cycle",true));story=Story(opening);
            bool openingUnfold=opening.Perform("map_inspection_enable").Ok&&Unfold(opening);
            Check(openingUnfold&&Story(opening)==story,"opening allows harmless map exploration without advancing prologue");before=Json.Stringify(opening.State);
            Check(!Select(opening,"boardwalk").Ok&&!Select(opening,"service_hatch").Ok&&before==Json.Stringify(opening.State),"opening cannot earn route knowledge through map marker");
            foreach(string gate in new[]{"pending","ending","mainline"})
            {
                var guarded=Fresh();guarded.Perform("map_inspection_enable");Unfold(guarded);
                if(gate=="pending")guarded.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")guarded.State["ending"]="death";if(gate=="mainline"){Flags(guarded)["mainline_enabled"]=true;Flags(guarded)["mainline_operation_active"]=true;}
                before=Json.Stringify(guarded.State);Check(!Move(guarded,"second",0d).Ok&&!Select(guarded,"boardwalk").Ok&&!guarded.Perform("map_inspection_enable").Ok&&before==Json.Stringify(guarded.State),gate+" global gate protects all physical map actions");
            }
            var legacy=Fresh();Check(legacy.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&!D.B(Snapshot(legacy),"enabled"),"untouched legacy saves preserve existing direct finale route");
            var night=Fresh();TimeCycleSystem.Begin(night.State,night.Content);Flags(night)["cycle_phase"]="night";Flags(night)["cycle_rain_forecast"]=true;night.State["minute"]=1200;story=Story(night);
            Check(night.Perform("map_inspection_enable").Ok&&Unfold(night)&&Select(night,"boardwalk").Ok&&story==Story(night),"night map exploration and marker never tick rain or mutate story supplies and energy");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        Console.WriteLine("MapInspection: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
