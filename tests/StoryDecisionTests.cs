using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class StoryDecisionTests
{
    static int checks, failures;
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var content=GameContent.Load("Assets/StreamingAssets");
        foreach(var story in C.L(content,"character_stories").Select(D.Map))
        {
            string npc=D.S(story,"npc");
            foreach(string late in new[]{"listen","act"})
            {
                var model=new GameModel(content,Path.Combine("tests/artifacts/story-decisions",npc+late));model.NewGame();
                var person=C.Npc(model.State,npc);person["status"]="resident";person["location"]="kitchen";
                foreach(string resource in C.M(model.State,"resources").Keys.ToList())C.M(model.State,"resources")[resource]=100d;
                // The first choice is deliberately opposite to the final decision.
                string first=late=="listen"?"act":"listen";
                for(int stage=1;stage<=5;stage++)
                {
                    model.State["day"]=stage;
                    var scene=CharacterStorySystem.Begin(model.State,content,npc);
                    string choice=stage==1?first:stage==2||stage==4?"act":"listen";
                    if(stage==5)choice=late;
                    Check(D.S(scene,"id")==npc+"_"+stage.ToString("00"),npc+" opens stage "+stage);
                    Check(D.B(CharacterStorySystem.Resolve(model.State,content,npc,choice),"ok"),npc+" resolves stage "+stage);
                }
                model.State["day"]=6;
                string direction=late=="listen"?"care":"action";
                var available=CharacterStorySystem.Available(model.State,content,npc);
                Check(available.Count==1&&D.S(available[0],"id")==npc+"_ending_"+direction,npc+" final decision can reverse the first answer");
                var flags=C.M(model.State,"flags");
                Check(D.B(flags,"story_path_"+npc+"_care")!=D.B(flags,"story_path_"+npc+"_action"),npc+" has one exclusive current direction");
                string save=Path.Combine("tests/artifacts/story-decisions",npc+late+".json");
                Check(model.SaveGame(save),npc+" decision saves");
                var restored=new GameModel(content,Path.Combine("tests/artifacts/story-decisions",npc+late+"-reload"));restored.NewGame();
                Check(restored.LoadGame(save),npc+" decision reloads");
                Check(D.B(C.M(restored.State,"flags"),"story_path_"+npc+"_"+direction),npc+" latest direction survives reload");
            }
        }
        Console.WriteLine("Story decision checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
