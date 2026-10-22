using System;
using System.Collections.Generic;
using AfterTheKnock;
public static class SituationThoughtTests
{
    static int checks,failures;
    static void Check(bool value,string text){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+text);}}
    public static int Main()
    {
        var f=new Dictionary<string,object>();var thoughts=new SituationThoughtSystem();
        Check(thoughts.Observe(f)=="","no observation invents undiscovered facts");
        f["generator_started"]=true;
        string light=thoughts.Observe(f);
        Check(light.Contains("свет")&&!light.Contains("Пойду"),"the restored light prompts a reaction, not a task");
        Check(thoughts.Observe(f)=="","repeated refreshes do not repeat the reaction");
        f["opening_radio"]=true;
        Check(thoughts.Observe(f).Length>0,"actually hearing the broadcast unlocks a personal reaction");
        Check(new SituationThoughtSystem().Observe(f)=="","loading known events does not replay old observations");
        f["opening_ration"]=true;
        Check(thoughts.Observe(f).Contains("голод"),"an actual ration choice prompts its own reaction");
        f["generator_started"]=false;thoughts.Observe(f);f["generator_started"]=true;
        Check(thoughts.Observe(f)=="","a later repair does not replay the first discovery");
        Console.WriteLine("Situation thoughts: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
