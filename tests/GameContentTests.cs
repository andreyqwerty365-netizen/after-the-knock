using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class GameContentTests
{
    public static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"atk-content-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir,"content.json"),"{\"npcs\":[],\"events\":[{\"id\":\"old\"}],\"exterior\":{\"garden\":[],\"neighbor\":[]}}");
            File.WriteAllText(Path.Combine(dir,"expanded-events.json"),"{\"events\":[{\"id\":\"new\"}],\"exterior_garden\":[{\"id\":\"garden_test\",\"text\":\"A scene\"}],\"exterior_neighbor\":[]}");
            File.WriteAllText(Path.Combine(dir,"character-stories.json"),"{\"stories\":[{\"npc\":\"vera\",\"scenes\":[]}]}");
            var content=GameContent.Load(dir);
            if(C.L(content,"events").Count!=2||C.L(content,"character_stories").Count!=1||D.S(D.Map(C.L(C.M(content,"exterior"),"garden")[0]),"description")!="A scene")throw new Exception("Runtime overlays not merged");
            if(C.L(D.Map(Json.Parse(File.ReadAllText(Path.Combine(dir,"content.json")))),"events").Count!=1)throw new Exception("Base file modified");
            Console.WriteLine("Content loader: 4 checks, 0 failures");return 0;
        }
        finally{Directory.Delete(dir,true);}
    }
}
