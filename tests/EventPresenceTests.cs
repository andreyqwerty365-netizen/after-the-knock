using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class EventPresenceTests
{
    static int checks,failures,serial;
    static Dictionary<string,object> source;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel Scene(string id,string[] actors,string missing="",string status="outside")
    {
        var content=D.Clone(source);var scene=C.L(content,"events").Select(D.Map).Single(e=>D.S(e,"id")==id);
        content["events"]=new List<object>{D.Clone(scene)};var m=new GameModel(content,"tests/artifacts/event-presence/"+(++serial));m.NewGame();
        m.State["day"]=D.I(scene,"day");m.State["minute"]=D.I(scene,"minute");
        if(D.S(C.M(scene,"conditions"),"phase")=="night"&&D.I(m.State,"minute")>=420&&D.I(m.State,"minute")<1200)m.State["minute"]=1200;
        foreach(var key in C.L(scene,"flags_required"))C.M(m.State,"flags")[Convert.ToString(key)]=true;
        foreach(var pair in C.M(C.M(scene,"conditions"),"flags"))C.M(m.State,"flags")[pair.Key]=pair.Value;
        foreach(string actor in actors){C.Npc(m.State,actor)["status"]="resident";C.Npc(m.State,actor)["location"]="kitchen";}
        if(missing!=""){C.Npc(m.State,missing)["status"]=status;C.Npc(m.State,missing)["location"]=status=="away"?"pharmacy":status=="isolated"?"storage":"outside";}
        return m;
    }
    public static int Main()
    {
        source=GameContent.Load("Assets/StreamingAssets");
        var cases=new Dictionary<string,string[]>{
            {"laundry_wind",new[]{"asya","arkady"}},
            {"neighbor_wrong_code",new[]{"arkady","ilya","grigory"}},
            {"neighbor_code_followup_true",new[]{"vera","nina","arkady"}},
            {"neighbor_code_followup_silence",new[]{"ilya","vera","tamara"}},
            {"grain_names_second",new[]{"nina","grigory","vera","savva","arkady"}},
            {"grain_names_sealed_second",new[]{"tamara","grigory","vera"}},
            {"garden_cart",new[]{"arkady","savva"}},
            {"cart_second",new[]{"vera","arkady","nina"}},
            {"cart_second_followed",new[]{"vera","savva","arkady"}},
            {"garden_procession",new[]{"asya","savva","arkady"}},
            {"house_roof_patch",new[]{"pavel","grigory","vera"}},
            {"kitchen_shift",new[]{"tamara","stepan","asya","grigory","vera"}},
            {"well_rope",new[]{"ilya","savva"}},
            {"night_clock",new[]{"arkady","savva"}},
            {"room_exchange",new[]{"pavel","efim","asya","vera"}},
            {"radio_recipe",new[]{"nina","savva","grigory"}},
            {"hostile_supper",new[]{"vera","arkady","pavel","savva"}},
            {"last_laundry",new[]{"asya","savva","arkady"}},
            {"neighbor_window_end",new[]{"vera","ilya","arkady"}},
            {"cart_final",new[]{"vera","grigory","arkady"}},
            {"resident_story_roman",new[]{"roman","arkady","asya","vera"}},
            {"repair_stove",new[]{"tamara","stepan","grigory"}},
            {"night_stairs",new[]{"vera","arkady","savva"}},
            {"night_stairs_repeat",new[]{"arkady","tamara","vera"}},
            {"supply_count",new[]{"pavel","grigory","vera"}},
            {"fence_repair",new[]{"stepan","roman","asya"}}
        };
        foreach(var item in cases)
        {
            var present=Scene(item.Key,item.Value);EventSystem.Tick(present.State,present.Content,false);
            Check(D.S(C.M(present.State,"pending_event"),"id")==item.Key,item.Key+" is playable with every named participant present");
            foreach(string actor in item.Value)foreach(string status in new[]{"outside","away","dead","refused","isolated"})
            {
                var absent=Scene(item.Key,item.Value,actor,status);string unmarked="event_"+item.Key;EventSystem.Tick(absent.State,absent.Content,false);
                Check(C.M(absent.State,"pending_event").Count==0&&!D.B(C.M(absent.State,"flags"),unmarked),item.Key+" waits rather than inventing "+actor+" ("+status+")");
            }
        }
        Console.WriteLine("EventPresenceTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
