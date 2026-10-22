using System;
using AfterTheKnock;
public static class ToolboxTestFixture
{
    // Generator tests obtain the story tool through the same saved movement
    // commands. Detailed movement/invalid-order assertions live in ToolboxTests.
    public static GameModel Open(GameModel model)
    {
        foreach(string part in new[]{"left","right","lid","tray"})
        {
            var state=model.ToolboxSnapshot();if(part=="left"||part=="right"?D.B(state,part):D.F(state,part)>=1)continue;
            var result=model.Perform("interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",part=="left"||part=="right"?(object)true:1d));
            if(!result.Ok)throw new InvalidOperationException("Toolbox fixture: "+result.Message);
        }
        return model;
    }
}
