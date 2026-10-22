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
        string storyToolboxDirectory;int storyToolboxFrames;bool storyToolboxFailed;
        bool StoryToolboxCheck(bool ok,string message)
        {
            if(ok)return true;
            if(storyToolboxFailed)return false;
            storyToolboxFailed=true;Debug.LogError("STORY_TOOLBOX_CAPTURE_FAIL: "+message);
            File.WriteAllText(Path.Combine(storyToolboxDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"modal",modalKind,"interaction",Model.InteractionSnapshot(),"state",Model.State)));
            CaptureBasementFrame(Path.Combine(storyToolboxDirectory,"failure.png"));Application.Quit(1);return false;
        }
        bool StoryToolboxClick(string name)
        {var button=CaptureButton(name);return StoryToolboxCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real pointer reaches "+name);}
        IEnumerator StoryToolboxFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.25f);Canvas.ForceUpdateCanvases();
            CaptureBasementFrame(Path.Combine(storyToolboxDirectory,name+".png"));storyToolboxFrames++;
        }
        IEnumerator StoryToolboxMove(string part,float amount)
        {
            if(!StoryToolboxCheck(ToolboxPointerMove(part,amount),"real mesh gesture: "+part))yield break;
            yield return new WaitForSecondsRealtime(.25f);
        }
        string StoryToolboxEconomy(GameModel model)=>Json.Stringify(AfterTheKnock.C.Obj("day",Int(model.State,"day"),"minute",Int(model.State,"minute"),"energy",model.Energy,"resources",Map(Get(model.State,"resources"))));
        // This checkpoint starts immediately after Lev's admission. Admission and
        // the preceding outage are covered by the complete first-hour capture.
        void StoryToolboxCheckpoint()
        {
            Model.NewGame();Model.Content["events"]=new List<object>();
            Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"night_preparation",true));
            var flags=Map(Get(Model.State,"flags"));
            foreach(string flag in new[]{"opening_prologue_finished","opening_prepared","opening_vera","opening_water_checked","opening_fuel_checked","opening_arrived","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed","opening_visitor_resolved","lev_guide_admitted","lev_generator_guidance_heard","basement_unlocked"})flags[flag]=true;
            Model.State["day"]=1;Model.State["minute"]=1320;Model.State["visitor"]="";flags["cycle_phase"]="night";flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=1;
            OpeningSystem.FirstNightFailure(Model.State);flags["lev_guide_admitted"]=true;
            var lev=AfterTheKnock.C.Npc(Model.State,"lev");lev["status"]="resident";lev["location"]="basement";lev["current_task"]="";
        }
        IEnumerator CaptureStoryToolbox(string dir)
        {
            storyToolboxDirectory=dir;Directory.CreateDirectory(dir);storyToolboxFrames=0;storyToolboxFailed=false;
            string[] args=Environment.GetCommandLineArgs();int width=1920,height=1080;
            int index=Array.IndexOf(args,"-captureWidth");if(index>=0&&index+1<args.Length)int.TryParse(args[index+1],out width);
            index=Array.IndexOf(args,"-captureHeight");if(index>=0&&index+1<args.Length)int.TryParse(args[index+1],out height);
            Screen.SetResolution(Mathf.Max(640,width),Mathf.Max(480,height),FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            StoryToolboxCheckpoint();BeginGame();ReturnToCorridor();World.FocusPointForCapture("generator");
            if(!StoryToolboxCheck(StoryToolboxSystem.Current(Model.State)&&OpeningSystem.NextStep(Model.State)=="repair","isolated checkpoint is the authored first-night repair after Lev's admission"))yield break;
            string checkpoint=Path.Combine(dir,"isolated-profile","before-story-toolbox.json");
            if(!StoryToolboxCheck(Model.SaveGame(checkpoint),"save isolated admission checkpoint"))yield break;
            var legacy=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(dir,"isolated-profile","legacy-control"));
            if(!StoryToolboxCheck(legacy.LoadGame(checkpoint),"legacy control loads identical checkpoint"))yield break;
            Map(Get(legacy.State,"flags"))["night_preparation_flow"]=false;
            string economy=StoryToolboxEconomy(Model);int before=AfterTheKnock.C.Now(Model.State);double energy=Model.Energy;
            OpenItemInteraction("generator");yield return null;yield return FirstHourReadGuide();
            if(modalKind!="item")OpenItemInteraction("generator");yield return null;
            if(!StoryToolboxCheck(Bool(Map(Get(Model.State,"flags")),"story_toolbox_briefed")&&storyGeneratorGuide!=null,"Lev's toolbox instruction appears in the real generator panel"))yield break;
            yield return StoryToolboxFrame("01_lev_generator_brief");
            if(!StoryToolboxClick("Choice: Проверить крепление"))yield break;yield return null;
            if(!StoryToolboxCheck(PhysicalBreakerPull(),"actual generator service switch isolates engine"))yield break;
            yield return StoryToolboxFrame("02_isolated_missing_key");
            if(!StoryToolboxClick("Story generator open toolbox"))yield break;yield return null;
            if(!StoryToolboxCheck(modalKind=="toolbox"&&activeToolbox==World.Basement.Toolbox,"generator opens the existing physical toolbox"))yield break;
            yield return StoryToolboxFrame("03_actual_toolbox_closed");
            foreach(string part in new[]{"left","right"}){yield return StoryToolboxMove(part,0);if(storyToolboxFailed)yield break;}
            yield return StoryToolboxMove("lid",.46f);if(storyToolboxFailed)yield break;
            string partial=Path.Combine(dir,"isolated-profile","story-toolbox-partial.json");
            if(!StoryToolboxCheck(Model.SaveGame(partial),"save partial lid plus paused generator"))yield break;CloseModal();
            if(!StoryToolboxCheck(Model.LoadGame(partial)&&Mathf.Abs(Float(Model.ToolboxSnapshot(),"lid")-.46f)<.01f,"partial toolbox reloads without losing lid position"))yield break;
            SelectObject("basement_tools");yield return null;yield return StoryToolboxFrame("04_partial_save_reload");
            yield return StoryToolboxMove("lid",1);if(storyToolboxFailed)yield break;yield return StoryToolboxFrame("05_lid_open");
            yield return StoryToolboxMove("tray",1);if(storyToolboxFailed)yield break;yield return StoryToolboxFrame("06_wrench_exposed");
            yield return StoryToolboxMove("wrench",0);if(storyToolboxFailed)yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!StoryToolboxCheck(Bool(Model.ToolboxSnapshot(),"owned")&&!StoryToolboxSystem.Secured(Model.State)&&storyToolboxReturn!=null&&!storyToolboxReturn.interactable,"owned key cannot return through unsafe toolbox shortcut"))yield break;
            yield return StoryToolboxFrame("07_key_taken_close_instruction");
            CloseModal();World.FocusPointForCapture("generator");OpenItemInteraction("generator");yield return null;
            var resumed=Model.InteractionSnapshot();string session=Str(resumed,"id");
            if(!StoryToolboxCheck(Bool(resumed,"diagnosed")&&Bool(resumed,"isolated")&&CaptureButton("Equipment finish")!=null&&!CaptureButton("Equipment finish").interactable,"resume retains diagnosis and isolation; unfinished repair cannot commit"))yield break;
            yield return StoryToolboxFrame("08_open_box_blocks_completion");
            for(int i=0;i<6&&Float(Model.InteractionSnapshot(),"tightening")<240;i++)yield return PhysicalWrenchStroke(true);
            if(!StoryToolboxCheck(Float(Model.InteractionSnapshot(),"tightening")>=240,"actual key strokes tighten the original generator mounting"))yield break;
            for(int i=0;i<5;i++){if(!StoryToolboxCheck(PhysicalPress("Physical primer input"),"actual primer press"))yield break;yield return new WaitForSecondsRealtime(.08f);}
            if(!StoryToolboxCheck(PhysicalPress("Physical starter input"),"actual starter press prepares original generator operation"))yield break;yield return null;
            if(!StoryToolboxCheck(Str(Model.InteractionSnapshot(),"status")=="ready"&&!CaptureButton("Equipment finish").interactable&&!Model.Perform("interaction_finish",Payload("session",session)).Ok,"even physically ready generator cannot commit while toolbox remains open"))yield break;
            if(!StoryToolboxClick("Story generator open toolbox"))yield break;yield return null;
            yield return StoryToolboxMove("tray",-1);if(storyToolboxFailed)yield break;yield return StoryToolboxFrame("09_tray_returned");
            yield return StoryToolboxMove("lid",-1);if(storyToolboxFailed)yield break;
            foreach(string part in new[]{"left","right"}){yield return StoryToolboxMove(part,0);if(storyToolboxFailed)yield break;}
            if(!StoryToolboxCheck(StoryToolboxSystem.Secured(Model.State)&&storyToolboxReturn.interactable,"tray, lid and both latches are secured in reverse order"))yield break;
            yield return StoryToolboxFrame("10_toolbox_secured");
            if(!StoryToolboxCheck(StoryToolboxEconomy(Model)==economy,"all movements, reloads and soft mistakes cost no hidden time, energy or supplies"))yield break;
            if(!StoryToolboxClick("Story toolbox return to generator"))yield break;yield return null;
            if(!StoryToolboxCheck(modalKind=="item"&&Str(Model.InteractionSnapshot(),"id")==session&&Bool(Model.InteractionSnapshot(),"isolated")&&Bool(Model.InteractionSnapshot(),"diagnosed"),"safe return reopens the same actual generator session"))yield break;
            yield return StoryToolboxFrame("11_resumed_generator");
            if(!StoryToolboxCheck(CaptureButton("Equipment finish").interactable&&StoryToolboxSystem.Problem(Model.State)=="","secured toolbox unlocks original repair commitment"))yield break;
            yield return StoryToolboxFrame("12_ready_to_commit");
            if(!StoryToolboxClick("Equipment finish"))yield break;yield return null;
            if(!StoryToolboxCheck(Bool(Map(Get(Model.State,"flags")),"first_night_generator_fixed")&&AfterTheKnock.C.Now(Model.State)-before==5&&energy-Model.Energy==3,"story repair keeps original five minutes and three energy"))yield break;
            var legacyResult=legacy.Perform("generator_sequence",AfterTheKnock.C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
            if(!StoryToolboxCheck(legacyResult.Ok&&StoryToolboxEconomy(legacy)==StoryToolboxEconomy(Model),"story and legacy controls finish with identical resources, clock and energy"))yield break;
            string committed=StoryToolboxEconomy(Model);
            Model.Perform("interaction_finish",Payload("session",session));
            if(!StoryToolboxCheck(StoryToolboxEconomy(Model)==committed,"repeated finish never spends another payment under the original phase rules"))yield break;
            string completed=Path.Combine(dir,"isolated-profile","story-toolbox-completed.json");
            if(!StoryToolboxCheck(Model.SaveGame(completed),"save original completed repair for power alternatives"))yield break;
            yield return StoryToolboxFrame("13_repaired_consequence");
            // Existing saves with the key need no second pickup. Work is untouched
            // until the story operation itself finishes.
            if(!StoryToolboxCheck(Model.LoadGame(checkpoint),"restore checkpoint for existing-key compatibility"))yield break;
            Map(Get(Model.State,"flags"))["generator_wrench_owned"]=true;World.FocusPointForCapture("generator");OpenItemInteraction("generator");yield return null;
            if(!StoryToolboxCheck(Bool(Model.ToolboxSnapshot(),"owned")&&StoryToolboxSystem.Secured(Model.State)&&CaptureButton("Story generator open toolbox")==null,"an existing story key is reused without opening or picking up again"))yield break;
            CloseModal();if(!StoryToolboxCheck(Model.LoadGame(completed),"restore completed original repair"))yield break;
            Map(Get(Model.State,"flags"))["opening_complete"]=true;Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Map(Get(Model.State,"flags"))["energy_day"]=2;Model.State["day"]=2;Model.State["minute"]=1100;Model.State["pending_event"]=new Dictionary<string,object>();Model.State["visitor"]="";
            string power=Path.Combine(dir,"isolated-profile","story-toolbox-power-choices.json");
            if(!StoryToolboxCheck(Model.SaveGame(power),"prepare independent original power-choice branches"))yield break;
            foreach(string route in new[]{"corridor","infirmary","pump"})
            {
                if(!StoryToolboxCheck(Model.LoadGame(power)&&Model.Perform("power_route",Payload("room",route)).Ok,"original power route remains available: "+route))yield break;
            }
            if(!StoryToolboxCheck(Model.LoadGame(power),"restore shared pre-choice snapshot for the power panel"))yield break;
            SelectObject("generator");generatorMenuPage="power";RenderObject("generator");yield return null;
            if(!StoryToolboxCheck(new[]{"Коридор · ярче путь и замки","Лазарет · лечение +3 здоровья","Насос · +1 вода при осмотре"}.All(label=>CaptureButton("Choice: "+label)!=null),"all original power-route alternatives remain visible"))yield break;
            yield return StoryToolboxFrame("14_original_power_choices");
            File.WriteAllText(Path.Combine(dir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyToolboxFrames,"width",Screen.width,"height",Screen.height,"isolatedProfile",true,"fixture","after-admission","repairMinutes",5,"repairEnergy",3,"legacyEconomyEqual",true)));
            Debug.Log("STORY_TOOLBOX_PLAYER_OK: actual generator and toolbox gestures, Lev guidance, partial reload, unsafe ready block, reverse securing, same-session return, original cost, legacy control, idempotence, existing key, original power routes; "+storyToolboxFrames+" frames");Application.Quit();
        }
    }
}
