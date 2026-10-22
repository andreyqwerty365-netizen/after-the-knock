using System;
using System.Collections.Generic;
using System.Reflection;
using AfterTheKnock;

public static class GameplayHintRegressionTests
{
    static int checks,failures;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var method=typeof(FirstDaysSystem).GetMethod("WrenchHintRelevant",BindingFlags.Public|BindingFlags.Static);
        Check(method!=null,"the actual wrench hint has a gameplay relevance condition");
        if(method!=null)
        {
            var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/gameplay-fixes-20261011/hints/profile");model.NewGame();
            var flags=C.M(model.State,"flags");flags["generator_started"]=false;
            Func<bool> relevant=()=> (bool)method.Invoke(null,new object[]{model.State});
            Check(!relevant(),"without the wrench no return-to-generator hint is queued");
            var pickup=ToolboxTestFixture.Open(model).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));
            Check(pickup.Ok&&relevant(),"actual pickup gives useful guidance while the engine needs repair");
            var queue=new ThoughtSequence();queue.Enqueue(pickup.Message,relevant);queue.Advance(.1,true);
            var repair=model.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
            Check(repair.Ok,"actual repair completes while the hint is blocked behind the equipment panel");
            Check(!relevant(),"successful engine repair makes the instruction obsolete");
            queue.Advance(.1,true);queue.Advance(2.6,false);
            Check(queue.Count==0&&!queue.IsVisible,"closing the panel cannot display the obsolete wrench instruction");
            model.State["generator"]=40d;
            Check(relevant(),"a later genuine engine fault can make the owned tool useful again");
            queue.Enqueue(pickup.Message,relevant);queue.Advance(2.6,false);
            Check(queue.IsVisible,"the instruction is visible for the new fault");
            model.State["generator"]=100d;flags["generator_started"]=true;queue.Advance(.1,false);
            Check(queue.Count==0&&!queue.IsVisible,"even a visible wrench hint stops as soon as repair is complete");
        }
        Console.WriteLine("GameplayHintRegressionTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
