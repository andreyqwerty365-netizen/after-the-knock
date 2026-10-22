using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string storyRadioCaptureDirectory;bool storyRadioCaptureFailed;int storyRadioCaptureFrames;
        bool StoryRadioCheck(bool ok,string message)
        {
            if(ok)return true;if(storyRadioCaptureFailed)return false;storyRadioCaptureFailed=true;
            File.WriteAllText(Path.Combine(storyRadioCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"interaction",Model.InteractionSnapshot(),"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyRadioCaptureDirectory,"failure.png"));Debug.LogError("STORY_RADIO_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryRadioEconomy(GameModel model)
        {
            var people=Map(Get(model.State,"npcs")).OrderBy(pair=>pair.Key).Select(pair=>
            {
                var npc=Map(pair.Value);return (object)AfterTheKnock.C.Obj("id",pair.Key,"status",Get(npc,"status"),"location",Get(npc,"location"),"current_task",Get(npc,"current_task"),"health",Get(npc,"health"),"fatigue",Get(npc,"fatigue"),"hunger",Get(npc,"hunger"),"trust",Get(npc,"trust"));
            }).ToList();
            return Json.Stringify(AfterTheKnock.C.Obj("resources",Get(model.State,"resources"),"day",Int(model.State,"day"),"minute",Int(model.State,"minute"),"energy",model.Energy,"player",Get(model.State,"player"),"npcs",people));
        }
        bool StoryRadioClick(string name)
        {var button=CaptureButton(name);return StoryRadioCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real pointer clicks "+name);}
        IEnumerator StoryRadioFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases();string path=Path.Combine(storyRadioCaptureDirectory,name+".png");CaptureBasementFrame(path);
            var frame=new Texture2D(2,2);bool valid=frame.LoadImage(File.ReadAllBytes(path))&&frame.width==Screen.width&&frame.height==Screen.height;Destroy(frame);
            if(StoryRadioCheck(valid,"fresh frame matches Player size: "+name)){storyRadioCaptureFrames++;Debug.Log("STORY_RADIO_FRAME_OK: "+name);}
        }
        IEnumerator StoryRadioPoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("radio");yield return new WaitForSecondsRealtime(.2f);Physics.SyncTransforms();
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryRadioCheck(point!=null&&point.Id=="radio","first-person ray reaches house radio"))yield break;SelectObject(point.Id);yield return null;
            if(modalKind=="mainline"){yield return new WaitForSecondsRealtime(.25f);if(!StoryRadioClick("Mainline action: bunker_windows:bunker_truth"))yield break;yield return null;}
            if(PhysicalInput("House radio physical dial input")==null&&CaptureButton("Choice: Настроить частоту")!=null){if(!StoryRadioClick("Choice: Настроить частоту"))yield break;yield return null;}
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.25f);var button=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryRadioCheck(button!=null&&CaptureClick(button.gameObject),"physical radio guide acknowledgement"))yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.25f);Canvas.ForceUpdateCanvases();
            StoryRadioCheck(PhysicalInput("House radio physical dial input")!=null,"story uses the actual house radio spindle");
        }
        IEnumerator StoryRadioReceive(float targetProgress=1)
        {
            float until=Time.realtimeSinceStartup+35;
            while(Float(Model.InteractionSnapshot(),"stability")<targetProgress&&Time.realtimeSinceStartup<until)
            {if(!StoryRadioCheck(PhysicalRadioTune(Float(Model.InteractionSnapshot(),"frequency")),"pointer tracks real drifting radio dial"))yield break;yield return new WaitForSecondsRealtime(.1f);}
            StoryRadioCheck(Float(Model.InteractionSnapshot(),"stability")>=targetProgress,"live ItemUpdate receives requested portion without direct simulation ticks");
        }
        GameModel StoryRadioControl(string save,string name)
        {
            var control=new GameModel(Model.Content,Path.Combine(storyRadioCaptureDirectory,"isolated-profile","control-"+name));control.NewGame();
            if(!StoryRadioCheck(control.LoadGame(save),"baseline control restores "+name))return null;
            Map(Get(control.State,"flags"))["story_radio_flow"]=false;return control;
        }
        bool StoryRadioBlocked(string action,Dictionary<string,object> payload=null)
        {string before=Json.Stringify(Model.State);var result=Model.Perform(action,payload);return StoryRadioCheck(!result.Ok&&Json.Stringify(Model.State)==before,"premature commit rejected atomically: "+action);}
        IEnumerator CaptureStoryRadio(string dir)
        {
            storyRadioCaptureDirectory=dir;storyRadioCaptureFailed=false;storyRadioCaptureFrames=0;Directory.CreateDirectory(dir);
            var stack=new Stack<IEnumerator>();stack.Push(StoryRadioCaptureSteps());
            while(stack.Count>0&&!storyRadioCaptureFailed)
            {
                bool next=false;object value=null;Exception failure=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){failure=e;}
                if(failure!=null){StoryRadioCheck(false,failure.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator StoryRadioCaptureSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyRadioWidth"),hi=Array.IndexOf(args,"-storyRadioHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=Mathf.Clamp(w,640,3840);if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=Mathf.Clamp(h,480,2160);
            if(!StoryRadioCheck(Array.IndexOf(args,"-captureDir")>=0,"capture has an isolated save profile"))yield break;
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            // Only earlier travel/inspections are fixtures. Both radio receptions and all decisions below use live UI.
            MainlinePresentationFixture.Opening(Model);var flags=Map(Get(Model.State,"flags"));
            flags["story_radio_flow"]=true;flags["opening_complete"]=false;flags["opening_arrival_reported"]=false;flags["opening_bunker_contact_count"]=0;flags["opening_bunker_contact_day"]=-1;
            flags["opening_prologue_finished"]=true;flags["opening_vera"]=true;flags["cycle_phase"]="evening";flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=1;
            Model.State["day"]=1;Model.State["minute"]=1000;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();
            List(Get(Model.State,"journal")).RemoveAll(x=>Str(Map(x),"id").StartsWith("opening_bunker_contact_",StringComparison.Ordinal));
            BeginGame();string economy=StoryRadioEconomy(Model);
            if(!StoryRadioCheck(StoryRadioSystem.Current(Model.State,Model.Content)=="opening_contact","arrival checkpoint reaches only first radio episode"))yield break;
            if(!StoryRadioCheck(Model.Perform("interaction_begin",AfterTheKnock.C.Obj("kind","radio")).Ok&&Str(Model.InteractionSnapshot(),"story_episode")=="opening_contact","ordinary receiver entry routes into the first story session"))yield break;
            yield return StoryRadioPoint();if(storyRadioCaptureFailed)yield break;yield return StoryRadioFrame("radio_opening_brief");
            if(!StoryRadioBlocked("opening_bunker_contact")||!StoryRadioCheck(!CaptureButton("Opening bunker contact").interactable,"original first report waits for reception"))yield break;
            if(!StoryRadioCheck(PhysicalRadioTune(0),"actual dial leaves the station"))yield break;yield return new WaitForSecondsRealtime(.5f);
            if(!StoryRadioCheck(Float(Model.InteractionSnapshot(),"stability")==0,"weak signal cannot receive episode")||!StoryRadioCheck(!radioBroadcast.text.Contains("Местная сводка"),"story channel never reveals the ordinary bulletin"))yield break;
            yield return StoryRadioFrame("radio_opening_noise");yield return StoryRadioReceive(.25f);if(storyRadioCaptureFailed)yield break;
            if(!StoryRadioCheck(PhysicalRadioTune(0),"pointer pauses reception at weak signal"))yield break;float heard=Float(Model.InteractionSnapshot(),"stability");yield return new WaitForSecondsRealtime(.5f);
            if(!StoryRadioCheck(Mathf.Abs(Float(Model.InteractionSnapshot(),"stability")-heard)<.00001f&&StoryRadioEconomy(Model)==economy,"lost signal retains heard words and preparation spends nothing"))yield break;yield return StoryRadioFrame("radio_opening_partial");
            CloseModal();string partial=Path.Combine(storyRadioCaptureDirectory,"isolated-profile","radio-opening-partial.json");if(!StoryRadioCheck(Model.SaveGame(partial)&&Model.LoadGame(partial),"partial reception roundtrips through real save/load"))yield break;
            yield return StoryRadioPoint();if(!StoryRadioCheck(Mathf.Abs(Float(Model.InteractionSnapshot(),"stability")-heard)<.00001f,"reopened spindle restores partial heard progress"))yield break;yield return StoryRadioFrame("radio_opening_reloaded");
            yield return StoryRadioReceive();if(storyRadioCaptureFailed)yield break;yield return StoryRadioFrame("radio_opening_ready");
            if(!StoryRadioCheck(!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported")&&StoryRadioEconomy(Model)==economy,"completed reception does not automatically commit first report"))yield break;
            string openingSave=Path.Combine(storyRadioCaptureDirectory,"isolated-profile","radio-opening-ready.json");if(!StoryRadioCheck(Model.SaveGame(openingSave),"ready first report saves"))yield break;
            var openingControl=StoryRadioControl(openingSave,"opening");if(openingControl==null||!StoryRadioCheck(openingControl.Perform("opening_bunker_contact").Ok,"legacy first report control commits"))yield break;
            if(!StoryRadioClick("Opening bunker contact"))yield break;yield return FinishFeedbackDialogue();
            if(!StoryRadioCheck(Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported")&&StoryRadioEconomy(Model)==StoryRadioEconomy(openingControl),"explicit first report preserves original time, economy and NPCs"))yield break;yield return StoryRadioFrame("radio_opening_reply");
            if(!StoryRadioClick("Choice: Закончить сеанс"))yield break;yield return null;
            // Day-two checkpoint retains prior radio scope: the new episode must start empty.
            MainlinePresentationFixture.Radio(Model);economy=StoryRadioEconomy(Model);yield return StoryRadioPoint();if(storyRadioCaptureFailed)yield break;
            if(!StoryRadioCheck(storyRadioContext=="bunker_windows"&&Float(Model.InteractionSnapshot(),"stability")==0,"second episode has independent empty reception"))yield break;yield return StoryRadioFrame("radio_second_brief");
            if(!StoryRadioBlocked("opening_bunker_contact"))yield break;
            var choices=List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).ToArray();
            if(!StoryRadioCheck(choices.SequenceEqual(new[]{"bunker_truth","bunker_admit_fear"}),"both original alternatives remain"))yield break;
            foreach(string choice in choices){if(!StoryRadioBlocked("mainline_action",AfterTheKnock.C.Obj("stage","bunker_windows","action",choice,"room","radio")))yield break;}
            yield return StoryRadioFrame("radio_second_choices_locked");yield return StoryRadioReceive(.3f);if(storyRadioCaptureFailed)yield break;
            if(!StoryRadioCheck(PhysicalRadioTune(0),"second report pauses with actual dial"))yield break;yield return StoryRadioFrame("radio_second_partial");
            float secondHeard=Float(Model.InteractionSnapshot(),"stability");CloseModal();string secondPartial=Path.Combine(storyRadioCaptureDirectory,"isolated-profile","radio-second-partial.json");if(!StoryRadioCheck(Model.SaveGame(secondPartial)&&Model.LoadGame(secondPartial),"second episode partial saves and reloads"))yield break;
            yield return StoryRadioPoint();if(!StoryRadioCheck(Mathf.Abs(secondHeard-Float(Model.InteractionSnapshot(),"stability"))<.00001f,"second episode resumes its own saved progress"))yield break;yield return StoryRadioFrame("radio_second_reloaded");
            yield return StoryRadioReceive();if(storyRadioCaptureFailed)yield break;yield return StoryRadioFrame("radio_second_ready");
            if(!StoryRadioBlocked("opening_bunker_contact"))yield break;
            if(!StoryRadioCheck(Str(Model.MainlineSnapshot(),"id")=="bunker_windows"&&StoryRadioEconomy(Model)==economy&&!Bool(Map(Get(Model.State,"flags")),"mainline_bunker_windows"),"second reception waits for player choice without time or facts"))yield break;
            string checkpoint=Path.Combine(storyRadioCaptureDirectory,"isolated-profile","radio-second-ready.json");CloseModal();if(!StoryRadioCheck(Model.SaveGame(checkpoint),"both alternatives share one unchanged saved checkpoint"))yield break;
            foreach(string choice in choices)
            {
                CloseModal();if(!StoryRadioCheck(Model.LoadGame(checkpoint),"restore same ready choice checkpoint"))yield break;var control=StoryRadioControl(checkpoint,choice);if(control==null)yield break;
                var payload=AfterTheKnock.C.Obj("stage","bunker_windows","action",choice,"room","radio");var expected=control.Perform("mainline_action",payload);if(!StoryRadioCheck(expected.Ok,"legacy authored choice baseline: "+choice))yield break;
                yield return StoryRadioPoint();if(!StoryRadioClick("Story radio choice: "+choice))yield break;yield return null;
                if(!StoryRadioCheck(Str(Model.MainlineSnapshot(),"id")=="early_facts"&&StoryRadioEconomy(Model)==StoryRadioEconomy(control)&&Str(Model.LastSceneResult,"text").StartsWith(expected.Message,StringComparison.Ordinal)&&Bool(Map(Get(Model.State,"flags")),"story_radio_committed_bunker_windows"),"original twenty-minute choice preserves authored consequences: "+choice))yield break;
                if(!StoryRadioCheck(Model.SaveGame(Path.Combine(storyRadioCaptureDirectory,"isolated-profile","radio-branch-"+choice+".json")),"separate branch result saves"))yield break;yield return StoryRadioFrame(choice=="bunker_truth"?"radio_truth_result":"radio_fear_result");
            }
            yield return StoryRadioPoint();if(storyRadioCaptureFailed)yield break;
            if(!StoryRadioCheck(storyRadioContext==""&&Float(Model.InteractionSnapshot(),"stability")==0&&CaptureButton("Equipment finish")!=null,"ordinary radio starts its independent bulletin"))yield break;yield return StoryRadioFrame("radio_ordinary_brief");
            yield return StoryRadioReceive();if(storyRadioCaptureFailed)yield break;
            if(!StoryRadioCheck(radioBroadcast.text.Contains("Местная сводка")&&radioBroadcast.text.Contains("затоплена"),"ordinary completed bulletin remains intact"))yield break;yield return StoryRadioFrame("radio_ordinary_ready");
            if(!StoryRadioClick("Equipment finish"))yield break;yield return null;yield return StoryRadioFrame("radio_ordinary_done");
            File.WriteAllText(Path.Combine(storyRadioCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyRadioCaptureFrames,"width",Screen.width,"height",Screen.height,"physicalRadio",true,"isolatedProfile",true,"partialReloads",2,"originalAlternatives",2,"legacyEquivalent",true,"ordinaryRadio",true,"noAutoCommit",true)));
            Debug.Log("STORY_RADIO_PLAYER_OK: actual spindle, cumulative drifting reception, two scoped partial reloads, explicit first report, both original decisions and legacy economy, independent ordinary bulletin");Application.Quit();
        }
    }
}
