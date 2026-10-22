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
        string storyMirrorDirectory;bool storyMirrorFailed;int storyMirrorFrames;
        bool StoryMirrorCheck(bool ok,string message)
        {
            if(ok)return true;if(storyMirrorFailed)return false;storyMirrorFailed=true;
            File.WriteAllText(Path.Combine(storyMirrorDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"snapshot",Model.MirrorSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyMirrorDirectory,"failure.png"));Debug.LogError("STORY_MIRROR_FAILED: "+message);Application.Quit(1);return false;
        }
        bool StoryMirrorClick(string name)
        {var b=CaptureButton(name);return StoryMirrorCheck(b!=null&&b.interactable&&CaptureClick(b.gameObject),"actual pointer reaches "+name);}
        bool StoryMirrorBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);var result=Model.Perform(action,p);return StoryMirrorCheck(!result.Ok&&before==Json.Stringify(Model.State),"unprepared action rejected without mutation: "+action);}
        string StoryMirrorSave(string name)=>Path.Combine(storyMirrorDirectory,"isolated-profile",name+".json");
        IEnumerator StoryMirrorConversation(string topic)
        {
            CloseModal();OpenRoom("kitchen");OpenNpc("vera");yield return FinishFeedbackDialogue();
            var context=CaptureButton("Choice: Вернуться к разговору");
            if(context!=null){if(!StoryMirrorCheck(CaptureClick(context.gameObject),"return from remembered other-topics page"))yield break;yield return FinishFeedbackDialogue();}
            for(int page=0;CaptureButton("Conversation question: "+topic)==null&&page<8;page++)
            {
                bool contextual=Model.ConversationOptions("vera").Any(t=>Str(t,"id")==topic&&Bool(t,"contextual"));
                var next=(!contextual?CaptureButton("Choice: Другие темы"):null)??CaptureButton("Conversation response next")??CaptureButton("Choice: Далее →");if(!StoryMirrorCheck(next!=null&&CaptureClick(next.gameObject),"actual conversation page reaches "+topic))yield break;yield return FinishFeedbackDialogue();
            }
            if(!StoryMirrorClick("Conversation question: "+topic))yield break;yield return FinishFeedbackDialogue();
        }
        IEnumerator StoryMirrorFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>())
            {
                if(b.name!="Mirror record observation"&&b.name!="Opening cover mirror"&&!b.name.StartsWith("Story mirror ",StringComparison.Ordinal)&&b.name!="Choice: Повести лампой")continue;
                var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);
                if(!StoryMirrorCheck(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"mirror action stays inside actual viewport: "+b.name))yield break;
            }
            string path=Path.Combine(storyMirrorDirectory,name+".png");CaptureBasementFrame(path);var image=new Texture2D(2,2);bool valid=image.LoadImage(File.ReadAllBytes(path))&&image.width==Screen.width&&image.height==Screen.height;Destroy(image);
            if(StoryMirrorCheck(valid,"fresh actual Player frame "+name)){storyMirrorFrames++;Debug.Log("STORY_MIRROR_FRAME_OK: "+name);}
        }
        IEnumerator StoryMirrorPoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("mirror");yield return new WaitForSecondsRealtime(.15f);Physics.SyncTransforms();var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryMirrorCheck(point!=null&&point.Id=="mirror","first-person ray reaches actual hallway mirror"))yield break;SelectObject(point.Id);yield return null;
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryMirrorCheck(b!=null&&CaptureClick(b.gameObject),"read mirror introduction"))yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.1f);StoryMirrorCheck(modalKind=="mirror","real mirror interaction opens");
        }
        IEnumerator CaptureStoryMirror(string directory)
        {
            storyMirrorDirectory=directory;storyMirrorFailed=false;storyMirrorFrames=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryMirrorSteps());
            while(stack.Count>0&&!storyMirrorFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryMirrorCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryMirrorSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyMirrorWidth"),hi=Array.IndexOf(args,"-storyMirrorHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryMirrorCheck(Array.IndexOf(args,"-captureDir")>=0,"capture requires isolated saves"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            MainlinePresentationFixture.Opening(Model);Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            var f=Map(Get(Model.State,"flags"));f["story_mirror_flow"]=true;f["opening_complete"]=true;f["opening_vera"]=true;f["opening_visitor_resolved"]=true;f["cycle_phase"]="morning";f["radio_checked"]=true;f["energy"]=10d;f["energy_limit"]=10d;f["energy_day"]=2;
            Model.State["day"]=2;Model.State["minute"]=520;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();EventSystem.Weather(Model.State,Model.Content);BeginGame();
            yield return StoryMirrorConversation("reflection_lead");if(storyMirrorFailed)yield break;
            if(!StoryMirrorCheck(OpeningSystem.ReflectionReady(Model.State),"actual Vera conversation introduces mirror checking"))yield break;yield return StoryMirrorFrame("mirror_vera_lead");
            CloseModal();string baseSave=StoryMirrorSave("mirror-before-proof");if(!StoryMirrorCheck(Model.SaveGame(baseSave),"uninspected common boundary saves"))yield break;
            yield return StoryMirrorPoint();if(storyMirrorFailed)yield break;
            if(!StoryMirrorBlocked("mirror")||!StoryMirrorBlocked("conversation_question",AfterTheKnock.C.Obj("npc","vera","topic","reflection")))yield break;
            if(!StoryMirrorCheck(CaptureButton("Opening cover mirror")!=null&&CaptureButton("Opening cover mirror").interactable,"cover remains available before proof"))yield break;
            if(!StoryMirrorClick("Opening cover mirror"))yield break;yield return null;yield return StoryMirrorPoint();
            if(!StoryMirrorCheck(Bool(Model.MirrorSnapshot(),"covered")&&!Bool(Model.MirrorSnapshot(),"recorded")&&World.GetComponent<PlanarRoomMirror>().Covered,"unverified cover hides actual silver without creating proof"))yield break;yield return StoryMirrorFrame("mirror_cover_unverified");
            CloseModal();string covered=StoryMirrorSave("mirror-covered-unverified");if(!StoryMirrorCheck(Model.SaveGame(covered)&&Model.LoadGame(covered),"unverified towel persists real save/load"))yield break;yield return StoryMirrorPoint();yield return StoryMirrorFrame("mirror_cover_reloaded");
            if(!StoryMirrorClick("Story mirror uncover"))yield break;yield return null;
            if(!StoryMirrorCheck(!World.GetComponent<PlanarRoomMirror>().Covered&&!Bool(Model.MirrorSnapshot(),"ready"),"uncover restores silver and still requires experiment"))yield break;yield return StoryMirrorFrame("mirror_uncovered");
            CloseModal();if(!StoryMirrorCheck(Model.LoadGame(baseSave),"restore independent defer decision"))yield break;yield return StoryMirrorPoint();
            if(!StoryMirrorClick("Story mirror defer"))yield break;yield return null;yield return StoryMirrorPoint();
            if(!StoryMirrorCheck(Bool(Model.MirrorSnapshot(),"deferred")&&!Bool(Model.MirrorSnapshot(),"covered")&&!Bool(Model.MirrorSnapshot(),"recorded"),"deferral leaves mirror visible and story proof unrecorded"))yield break;yield return StoryMirrorFrame("mirror_defer_unverified");
            CloseModal();if(!StoryMirrorCheck(Model.LoadGame(baseSave),"restore actual inspection boundary"))yield break;yield return StoryMirrorPoint();string free=StoryAlarmEconomy(Model);
            if(!StoryMirrorClick("Choice: Повести лампой"))yield break;yield return new WaitForSecondsRealtime(.3f);
            var probe=modalUI.GetComponent<MirrorProbe>();float partial=Float(Model.MirrorSnapshot(),"progress");
            if(!StoryMirrorCheck(probe!=null&&probe.Tested&&!probe.Settled&&World.GetComponent<PlanarRoomMirror>().Frozen&&partial>0&&partial<1.35f,"actual lamp sweep creates partial reflected delay")||!StoryMirrorBlocked("mirror"))yield break;
            // Capture immediately so the partial frame cannot complete the test while waiting for a screenshot.
            yield return StoryMirrorFrame("mirror_partial");if(!StoryMirrorClick("Story mirror close"))yield break;yield return null;
            string partialSave=StoryMirrorSave("mirror-partial");if(!StoryMirrorCheck(Model.SaveGame(partialSave)&&Model.LoadGame(partialSave),"partial observation roundtrips real save/load"))yield break;
            float saved=Float(Model.MirrorSnapshot(),"progress");yield return StoryMirrorPoint();probe=modalUI.GetComponent<MirrorProbe>();
            if(!StoryMirrorCheck(probe!=null&&probe.Tested&&!probe.Settled&&World.GetComponent<PlanarRoomMirror>().Frozen&&Float(Model.MirrorSnapshot(),"progress")>=saved,"partial reload restores actual lamp and frozen render texture"))yield break;yield return StoryMirrorFrame("mirror_partial_reloaded");
            float deadline=Time.realtimeSinceStartup+4;while(!Bool(Model.MirrorSnapshot(),"ready")&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!StoryMirrorCheck(probe.Settled&&!World.GetComponent<PlanarRoomMirror>().Frozen&&Bool(Model.MirrorSnapshot(),"ready")&&!Bool(Model.MirrorSnapshot(),"recorded")&&StoryAlarmEconomy(Model)==free,"completed live reflection remains a free unrecorded observation"))yield break;
            if(!StoryMirrorClick("Choice: Повести лампой"))yield break;yield return null;
            if(!StoryMirrorCheck(probe.Tested&&!probe.Settled&&World.GetComponent<PlanarRoomMirror>().Frozen&&!CaptureButton("Mirror record observation").interactable,"repeat choice performs actual delayed sweep and waits before recording"))yield break;
            deadline=Time.realtimeSinceStartup+4;while(!probe.Settled&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!StoryMirrorCheck(probe.Settled&&StoryAlarmEconomy(Model)==free&&!Bool(Model.MirrorSnapshot(),"recorded"),"repeat physical comparison remains free and does not record"))yield break;yield return StoryMirrorFrame("mirror_ready");
            CloseModal();string ready=StoryMirrorSave("mirror-ready");if(!StoryMirrorCheck(Model.SaveGame(ready),"ready observation saves"))yield break;
            var control=new GameModel(Model.Content,Path.Combine(storyMirrorDirectory,"isolated-profile","control-record"));control.NewGame();if(!StoryMirrorCheck(control.LoadGame(ready),"legacy mirror economy control loads"))yield break;Map(Get(control.State,"flags"))["story_mirror_flow"]=false;if(!StoryMirrorCheck(control.Perform("mirror").Ok,"legacy two-minute observation commits"))yield break;
            yield return StoryMirrorPoint();if(!StoryMirrorClick("Mirror record observation"))yield break;yield return null;
            if(!StoryMirrorCheck(Bool(Model.MirrorSnapshot(),"recorded")&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(control),"explicit record preserves original two minutes, sanity and all economy"))yield break;yield return StoryMirrorPoint();yield return StoryMirrorFrame("mirror_recorded");
            yield return StoryMirrorConversation("reflection");if(storyMirrorFailed)yield break;yield return StoryMirrorFrame("mirror_vera_result");
            yield return StoryMirrorPoint();if(!StoryMirrorClick("Opening cover mirror"))yield break;yield return null;
            if(!StoryMirrorCheck(World.GetComponent<PlanarRoomMirror>().Covered&&Bool(Model.MirrorSnapshot(),"recorded"),"cover after proof changes actual material while preserving observation"))yield break;
            string proofCover=StoryMirrorSave("mirror-covered-proof");if(!StoryMirrorCheck(Model.SaveGame(proofCover)&&Model.LoadGame(proofCover),"covered proof survives save/load"))yield break;yield return StoryMirrorPoint();yield return StoryMirrorFrame("mirror_cover_after_proof");
            if(!StoryMirrorClick("Story mirror uncover"))yield break;yield return null;CloseModal();OpenRoom("bedroom");var roomTarget=roomStage?.ObjectTarget("Зеркало");if(!StoryMirrorCheck(roomTarget!=null&&roomTarget.Activate!=null,"bedroom has real mirror target"))yield break;roomTarget.Click();yield return new WaitForSecondsRealtime(.2f);
            if(!StoryMirrorCheck(modalUI.GetComponent<MirrorProbe>()!=null&&CaptureNode("Live mirror reflection").GetComponent<RawImage>().texture!=null,"bedroom mirror keeps actual reflected camera texture"))yield break;yield return StoryMirrorFrame("mirror_bedroom");
            File.WriteAllText(Path.Combine(storyMirrorDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyMirrorFrames,"width",Screen.width,"height",Screen.height,"physicalMirror",true,"isolatedProfile",true,"partialReloads",1,"originalAlternatives",3,"legacyEquivalent",true,"actualConversation",true,"coveredMaterial",true,"bedroomMirror",true,"noAutoCommit",true)));
            Debug.Log("STORY_MIRROR_PLAYER_OK: real Vera guidance, actual lamp and delayed reflection, partial restore, explicit original record cost, early cover and defer, real towel material, actual follow-up conversation and bedroom reflection");Application.Quit();
        }
    }
}
