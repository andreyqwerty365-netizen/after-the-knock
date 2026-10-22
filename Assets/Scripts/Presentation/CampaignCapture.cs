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
        IEnumerator CaptureCampaign(string dir)
        {
            var args=Environment.GetCommandLineArgs();int width=1280,height=800;
            for(int i=0;i<args.Length-1;i++){if(args[i]=="-screen-width")int.TryParse(args[i+1],out width);if(args[i]=="-screen-height")int.TryParse(args[i+1],out height);}
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            if(!CaptureCheck(Model.CampaignEnabled&&Screen.width==width&&Screen.height==height,"Expanded campaign/resolution not loaded"))yield break;
            Directory.CreateDirectory(dir);var images=new List<string>();Model.NewGame();BeginGame();OpenDayPlan();yield return new WaitForSecondsRealtime(.4f);
            Capture(Path.Combine(dir,"day_plan.png"));images.Add("day_plan");yield return new WaitForSecondsRealtime(.4f);
            var job=Model.DayJobs()[0];int before=Int(Model.State,"minute");Act("day_job",Payload("id",Str(job,"id")));yield return null;CompleteTyping();yield return null;yield return null;yield return new WaitForSecondsRealtime(.25f);
            if(!CaptureCheck(modalUI==null&&Str(Model.LastSceneResult,"text").Length>0&&noticeText.text.Length>0&&Int(Model.State,"minute")==before+Int(job,"duration"),"House job spends time and presents its authored completion in the current interface"))yield break;
            Capture(Path.Combine(dir,"day_result.png"));images.Add("day_result");yield return new WaitForSecondsRealtime(.4f);showingCampaignOutcome=false;ReturnToCorridor();OpenNpc("vera");yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
            var storyTab=CaptureButton("Choice: Личная история");before=AfterTheKnock.C.Now(Model.State);
            if(!CaptureCheck(storyTab!=null&&storyTab.IsInteractable()&&CaptureClick(storyTab.gameObject),"Personal story tab must receive a real pointer click"))yield break;yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
            if(!CaptureCheck(AfterTheKnock.C.Now(Model.State)==before,"opening personal story topics spends no game time"))yield break;
            var begin=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Обсудить: ",StringComparison.Ordinal));
            if(!CaptureCheck(begin!=null&&begin.IsInteractable()&&CaptureClick(begin.gameObject),"Available personal scene must start through a real pointer click"))yield break;yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
            string active=Str(Map(Get(Model.State,"flags")),"story_active_vera");if(!CaptureCheck(active.Length>0,"personal scene is active after the chosen topic"))yield break;
            var scene=CharacterStorySystem.Begin(Model.State,Model.Content,"vera");
            if(!CaptureCheck(Str(scene,"id")==active&&CurrentDialogueText==dialoguePages.Last()&&Str(scene,"opening").Contains(CurrentDialogueText),"Resident must show the final page of the scene resolved by the current story runner"))yield break;
            Capture(Path.Combine(dir,"vera_story.png"));images.Add("vera_story");yield return new WaitForSecondsRealtime(.4f);
            var first=Map(List(Get(scene,"choices"))[0]);var button=CaptureButton("Story answer: "+Str(first,"id"));before=AfterTheKnock.C.Now(Model.State);
            if(!CaptureCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"Personal choice must receive its real pointer click"))yield break;yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
            if(!CaptureCheck(modalUI!=null&&modalKind=="npc"&&CurrentDialogueText==dialoguePages.Last()&&Str(first,"npc_reply").Contains(CurrentDialogueText)&&Str(Model.LastSceneResult,"text").Contains(Str(first,"npc_reply"))&&Str(Map(Get(Npc("vera"),"current_dialogue")),"text")==Str(first,"npc_reply")&&AfterTheKnock.C.Now(Model.State)==before+Int(first,"time_cost",55),"Personal response stays in the conversation, matches the actual choice, remains recorded and spends its authored time"))yield break;
            Capture(Path.Combine(dir,"vera_reply.png"));images.Add("vera_reply");yield return new WaitForSecondsRealtime(.4f);
            string save=Path.Combine(dir,"campaign-story.save.json");if(!CaptureCheck(Model.SaveGame(save)&&Model.LoadGame(save)&&Bool(Map(Get(Model.State,"flags")),"story_done_vera_"+active),"Story/campaign progress must survive save/load"))yield break;
            Debug.Log("CAMPAIGN_STORY_RUNTIME_OK: pointer choices, authored reply, action duration, save/load");
            showingCampaignOutcome=false;ReturnToCorridor();before=Int(Model.State,"minute");Act("next_night");yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(Int(Model.State,"minute")>=before&&Str(Model.State,"visitor")=="","Day rest must not fabricate daytime visitors"))yield break;
            Debug.Log("CAMPAIGN_DAY_RUNTIME_OK: household work, time budget, interrupted rest");
            // Visual fixtures isolate artwork and each of the four existing encounter records.
            // Full survival paths are separately exercised through GameModel.Perform in playthrough tests.
            Model.NewGame();foreach(var ev in List(Get(Model.Content,"events")).Select(Map))Map(Get(Model.State,"flags"))["event_"+Str(ev,"id")]=true;
            foreach(string path in new[]{"Art/Exterior/garden_laundry","Art/Exterior/garden_cart","Art/Exterior/neighbor_wrong_code","Art/Events/water_backflow","Art/Events/grain_names","Art/Exterior/garden_procession"})
            {
                ReturnToCorridor();var ev=List(Get(Model.Content,"events")).Select(Map).First(e=>Str(e,"artwork")==path);DiagnosticTime(Int(ev,"day"),Int(ev,"minute"));ShowEvent(ev);yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(EventIllustrationPath==path&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(path),"Expanded event must use its actual illustration "+path))yield break;
                string name="event_"+Path.GetFileName(path);Capture(Path.Combine(dir,name+".png"));images.Add(name);yield return new WaitForSecondsRealtime(.4f);
            }
            Debug.Log("CAMPAIGN_EVENT_ART_RUNTIME_OK: six actual expanded illustrations");
            foreach(var visit in List(Get(Map(Get(Model.Campaign,"host_arc")),"visits")).Select(Map))
            {
                ReturnToCorridor();int meeting=Int(visit,"meeting"),day=Int(visit,"day");DiagnosticTime(day,1420);Map(Get(Model.State,"flags"))["campaign_meeting"]=meeting;
                var host=Npc("host");host["status"]="outside";host["location"]="outside";host["door_text"]="В глазке снова возникает его улыбка.";Model.State["visitor"]="host";
                Map(Get(Model.State,"flags"))["visitor_until"]=(day-1)*1440+1420+240;Map(Get(Model.State,"flags"))["door_questions"]=0;Map(Get(Model.State,"visitor_questions"))["host"]=new Dictionary<string,object>{{"asked",new List<object>()},{"last_question",""},{"last_answer",""}};
                RenderExterior("door");yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
                if(!CaptureCheck(activePortrait!=null&&activePortrait.ActiveHostPose==meeting*2-1,"Host arrival must use only this visit's first pose"))yield break;
                string name="host_visit_"+meeting+"_arrival";Capture(Path.Combine(dir,name+".png"));images.Add(name);yield return new WaitForSecondsRealtime(.4f);
                var option=Model.QuestionOptions()[0];Act("door_question",Payload("question",Str(option,"id")));yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
                if(!CaptureCheck(activePortrait!=null&&activePortrait.ActiveHostPose==meeting*2-1&&CurrentDialogueText.Length>0,"Questions must retain the current encounter pose"))yield break;
                string answeredQuestion=Str(option,"id"),savedAnswer=Str(Model.ExteriorSnapshot("door"),"last_answer");
                string doorSave=Path.Combine(dir,"host-visit-"+meeting+".save.json");if(!CaptureCheck(Model.SaveGame(doorSave)&&Model.LoadGame(doorSave),"Visit-specific Host question must save/load"))yield break;
                var restoredMemory=Map(Get(Map(Get(Model.State,"visitor_questions")),"host"));
                if(!CaptureCheck(List(Get(restoredMemory,"asked")).Any(q=>Convert.ToString(q)==answeredQuestion)&&Str(restoredMemory,"last_answer")==savedAnswer&&!Model.QuestionOptions().Any(q=>Str(q,"id")==answeredQuestion),"answered Host question survives restore without being offered again"))yield break;
                ReturnToCorridor();RenderExterior("door");
                yield return FinishFeedbackDialogue();yield return new WaitForSecondsRealtime(.25f);
                if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Решить у порога")?.gameObject),"Host decision page must receive pointer"))yield break;yield return FinishFeedbackDialogue();
                var refuse=CaptureButton("Choice: Отказать");if(!CaptureCheck(refuse!=null&&CaptureClick(refuse.gameObject),"Host refusal must receive pointer"))yield break;
                yield return new WaitForSecondsRealtime(.07f);CompleteTyping();yield return null;
                if(!CaptureCheck(activePortrait!=null&&activePortrait.ActiveHostPose==meeting*2,"Host refusal must use only this encounter's second pose"))yield break;
                name="host_visit_"+meeting+"_refusal";Capture(Path.Combine(dir,name+".png"));images.Add(name);yield return new WaitForSecondsRealtime(1.2f);while(transitioning)yield return null;
                if(!CaptureCheck(Str(Model.State,"visitor")==""&&Str(Npc("host"),"status")=="refused","Host must leave after refusal"))yield break;
            }
            Debug.Log("CAMPAIGN_HOST_RUNTIME_OK: four separate visits, two poses each, fresh questions, saved decisions");
            showingCampaignOutcome=false;ReturnToCorridor();DiagnosticTime(16,800);OpenDayPlan();yield return new WaitForSecondsRealtime(.3f);Capture(Path.Combine(dir,"final_chapter.png"));images.Add("final_chapter");yield return new WaitForSecondsRealtime(.5f);
            if(!ValidateCaptures(dir,images.ToArray())){Application.Quit(1);yield break;}
            Debug.Log("CAMPAIGN_CAPTURE_OK: "+images.Count+" images at "+Screen.width+"x"+Screen.height);Application.Quit(0);
        }
    }
}
