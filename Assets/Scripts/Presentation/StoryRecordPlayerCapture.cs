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
        string storyRecordDirectory;bool storyRecordFailed;int storyRecordFrames;
        bool StoryRecordCheck(bool ok,string message)
        {
            if(ok)return true;if(storyRecordFailed)return false;storyRecordFailed=true;
            File.WriteAllText(Path.Combine(storyRecordDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"record",Model.RecordPlayerSnapshot())));
            CaptureBasementFrame(Path.Combine(storyRecordDirectory,"failure.png"));Debug.LogError("STORY_RECORD_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryRecordEconomy(GameModel m)=>StoryAlarmEconomy(m);
        string StoryRecordSave(string name)=>Path.Combine(storyRecordDirectory,"isolated-profile",name+".json");
        bool StoryRecordClick(string name)
        {var b=CaptureButton(name);return StoryRecordCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual pointer clicks "+name);}
        bool StoryRecordBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);var r=Model.Perform(action,p);return StoryRecordCheck(!r.Ok&&before==Json.Stringify(Model.State),"premature "+action+" rejected atomically");}
        IEnumerator StoryRecordFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.15f);Canvas.ForceUpdateCanvases();
            if(activeRecordPlayer!=null&&!StoryRecordCheck(RecordControlsVisible(),"real controls and text fit "+name))yield break;
            if(recordStoryGuide!=null&&!StoryRecordCheck(recordStoryGuide.preferredHeight<=((RectTransform)recordStoryGuide.transform.parent).rect.height+1,"source and transcript panel fits "+name))yield break;
            string path=Path.Combine(storyRecordDirectory,name+".png");CaptureBasementFrame(path);var t=new Texture2D(2,2);bool ok=t.LoadImage(File.ReadAllBytes(path))&&t.width==Screen.width&&t.height==Screen.height;Destroy(t);
            if(StoryRecordCheck(ok,"fresh Player frame "+name)){storyRecordFrames++;Debug.Log("STORY_RECORD_FRAME_OK: "+name);}
        }
        IEnumerator StoryRecordOpen(bool host)
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture(host?"radio":"music");yield return new WaitForSecondsRealtime(.15f);SelectObject(host?"radio":"music");yield return null;
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryRecordCheck(b!=null&&CaptureClick(b.gameObject),"acknowledge actual object introduction"))yield break;yield return null;}
            if(host&&modalKind=="mainline"){if(!StoryRecordClick("Mainline action: denis_recording:hear_denis_recording"))yield break;yield return null;}
            StoryRecordCheck(activeRecordPlayer!=null&&modalKind=="record_player","story opens actual platter, arm, needle, and motor");
        }
        IEnumerator StoryRecordSwapOut()
        {
            if(Float(Model.RecordPlayerSnapshot(),"needle")>.05f){if(!StoryRecordCheck(RecordPointerClick("needle"),"lift actual cue before changing disc"))yield break;yield return RecordSettle();}
            if(Float(Model.RecordPlayerSnapshot(),"arm")>.05f){if(!StoryRecordCheck(RecordPointerClick("arm"),"return actual tonearm to support"))yield break;yield return RecordSettle();}
            if(Float(Model.RecordPlayerSnapshot(),"power")>.05f){if(!StoryRecordCheck(RecordPointerClick("power"),"stop actual motor"))yield break;yield return RecordSettle();}
            if(!StoryRecordCheck(RecordPointerPlace(false),"carry actual record into its sleeve"))yield break;yield return RecordSettle();
        }
        GameModel StoryRecordControl(string save,string name)
        {
            var m=new GameModel(Model.Content,Path.Combine(storyRecordDirectory,"isolated-profile","control-"+name));m.NewGame();
            if(!StoryRecordCheck(m.LoadGame(save),"control loads "+name))return null;Map(Get(m.State,"flags"))["story_record_flow"]=false;return m;
        }
        IEnumerator CaptureStoryRecordPlayer(string directory)
        {
            storyRecordDirectory=directory;storyRecordFailed=false;storyRecordFrames=0;Directory.CreateDirectory(directory);
            var stack=new Stack<IEnumerator>();stack.Push(StoryRecordPlayerSteps());
            while(stack.Count>0&&!storyRecordFailed){bool next=false;object value=null;Exception failure=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){failure=e;}if(failure!=null){StoryRecordCheck(false,failure.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryRecordPlayerSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyRecordWidth"),hi=Array.IndexOf(args,"-storyRecordHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=Mathf.Clamp(w,640,3840);if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=Mathf.Clamp(h,480,2160);
            if(!StoryRecordCheck(Array.IndexOf(args,"-captureDir")>=0,"capture has isolated profile"))yield break;
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.LateHost(Model,"denis_recording");Model.Content["events"]=new List<object>();
            var f=Map(Get(Model.State,"flags"));f["story_record_flow"]=true;f["electric_lights_on"]=true;Model.State["sanity"]=65d;
            BeginGame();yield return StoryRecordOpen(true);if(storyRecordFailed)yield break;yield return StoryRecordFrame("record_host_brief");
            string free=StoryRecordEconomy(Model);var host=AfterTheKnock.C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio");
            if(!StoryRecordBlocked("mainline_action",host)||!StoryRecordCheck(!CaptureButton("Story record host confirm").interactable,"original host confirmation waits for hardware"))yield break;
            if(!StoryRecordCheck(RecordPointerClick("disc"),"pick up actual host record"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryRecordCheck(RecordPointerClick("platter"),"seat host record on actual platter"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(RecordPointerMove("power",.4f),"partially turn actual motor knob"))yield break;yield return RecordSettle();yield return StoryRecordFrame("record_host_partial");
            CloseModal();string partial=StoryRecordSave("record-host-partial");if(!StoryRecordCheck(Model.SaveGame(partial)&&Model.LoadGame(partial),"partial mechanism saves and reloads"))yield break;
            yield return StoryRecordOpen(true);yield return RecordSettle();if(!StoryRecordCheck(Mathf.Abs(Float(Model.RecordPlayerSnapshot(),"power")-.4f)<.02f,"partial motor restored"))yield break;yield return StoryRecordFrame("record_host_reloaded");
            if(!StoryRecordCheck(RecordPointerClick("power"),"finish real motor"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(RecordPointerClick("arm"),"carry actual tonearm to record edge"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(RecordPointerMove("volume",-1),"mute before listening"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(RecordPointerClick("needle"),"lower actual needle on host record"))yield break;yield return RecordSettle();yield return new WaitForSecondsRealtime(.3f);
            if(!StoryRecordCheck(Float(Model.RecordPlayerSnapshot(),"story_progress")==0&&StoryRecordEconomy(Model)==free,"muted host record gains no evidence, time, or rest benefit"))yield break;yield return StoryRecordFrame("record_host_muted");
            if(!StoryRecordCheck(RecordPointerMove("volume",.5f),"make actual host record audible"))yield break;yield return new WaitForSecondsRealtime(.4f);
            if(!StoryRecordCheck(RecordPointerMove("volume",-1),"pause actual listening with volume knob"))yield break;
            float progress=Float(Model.RecordPlayerSnapshot(),"story_progress");yield return new WaitForSecondsRealtime(.3f);
            if(!StoryRecordCheck(progress>0&&progress<1&&Float(Model.RecordPlayerSnapshot(),"story_progress")==progress,"partial host listening pauses and retains progress"))yield break;yield return StoryRecordFrame("record_host_listening_partial");
            CloseModal();string listen=StoryRecordSave("record-host-listening");if(!StoryRecordCheck(Model.SaveGame(listen)&&Model.LoadGame(listen),"partial heard track saves and reloads"))yield break;
            yield return StoryRecordOpen(true);yield return RecordSettle();
            if(!StoryRecordCheck(Float(Model.RecordPlayerSnapshot(),"story_progress")==progress&&RecordPointerMove("volume",.5f),"partial listening resumes through actual volume"))yield break;
            float deadline=Time.realtimeSinceStartup+6;while(!Bool(Model.RecordPlayerSnapshot(),"story_ready")&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!StoryRecordCheck(Bool(Model.RecordPlayerSnapshot(),"story_ready")&&StoryRecordEconomy(Model)==free&&Str(Model.MainlineSnapshot(),"id")=="denis_recording"&&!Bool(Model.RecordPlayerSnapshot(),"charged"),"listening prepares original decision without committing, music cost, or sanity"))yield break;
            if(!StoryRecordCheck(recordStoryGuide!=null&&recordStoryGuide.text.Contains("До нас никто не дошёл. Пока держимся")&&recordStoryGuide.text.Contains("пока не проверена"),"actual heard transcript and unverified date are visible before journal confirmation"))yield break;
            if(!StoryRecordCheck(activeRecordPlayer.MusicSource==null||activeRecordPlayer.MusicSource.volume<.001f||activeRecordPlayer.MusicSource.clip==null||activeRecordPlayer.MusicSource.clip.name!="almost-new-kevin-macleod","host record never plays the ordinary music"))yield break;
            yield return StoryRecordFrame("record_host_ready");string ready=StoryRecordSave("record-host-ready");if(!StoryRecordCheck(Model.SaveGame(ready),"ready host checkpoint saves"))yield break;
            var control=StoryRecordControl(ready,"host");if(control==null)yield break;
            // The legacy control performs its original generic reproduction preparation.
            if(!StoryRecordCheck(control.Perform("mainline_work_begin",host).Ok&&control.Perform("mainline_work_input",AfterTheKnock.C.Obj("stage","denis_recording","action","hear_denis_recording","input","tune","value",.68d)).Ok,"legacy host work prepares"))yield break;
            var expected=control.Perform("mainline_action",host);if(!StoryRecordCheck(expected.Ok,"legacy host action commits"))yield break;
            if(!StoryRecordClick("Story record host confirm"))yield break;yield return null;
            if(!StoryRecordCheck(Str(Model.MainlineSnapshot(),"id")=="recording_dispute"&&StoryRecordEconomy(Model)==StoryRecordEconomy(control),"host action retains original ten minutes and all economy consequences"))yield break;
            // Only the approved device/record medium wording differs from the legacy text.
            string expectedHost=StoryRecordPlayerSystem.ResultText(Model.State,expected.Message);
            if(!StoryRecordCheck(Str(Model.LastSceneResult,"text").StartsWith(expectedHost,StringComparison.Ordinal),"host transcript retains original words, source uncertainty, and date after approved medium wording"))yield break;yield return StoryRecordFrame("record_host_result");
            string dispute=StoryRecordSave("record-dispute-ready");CloseModal();if(!StoryRecordCheck(Model.SaveGame(dispute),"dispute checkpoint saves"))yield break;
            foreach(string branch in new[]{"cling_to_recording","agree_to_check_source"})
            {
                CloseModal();if(!StoryRecordCheck(Model.LoadGame(dispute),"restore same dispute checkpoint"))yield break;var branchControl=StoryRecordControl(dispute,branch);if(branchControl==null)yield break;
                var p=AfterTheKnock.C.Obj("stage","recording_dispute","action",branch,"room","kitchen");var original=branchControl.Perform("mainline_action",p);if(!StoryRecordCheck(original.Ok,"legacy dispute branch "+branch))yield break;
                OpenRoom("kitchen");OpenMainlinePoint("kitchen");yield return new WaitForSecondsRealtime(.15f);if(!StoryRecordClick("Mainline action: recording_dispute:"+branch))yield break;yield return null;
                if(!StoryRecordCheck(Str(Model.MainlineSnapshot(),"id")=="viktor_visit"&&StoryRecordEconomy(Model)==StoryRecordEconomy(branchControl)&&Str(Model.LastSceneResult,"text")==StoryRecordPlayerSystem.ResultText(Model.State,original.Message),"original dispute choice and authored effects remain: "+branch))yield break;
                if(!StoryRecordCheck(Model.SaveGame(StoryRecordSave("record-branch-"+branch)),"branch save "+branch))yield break;yield return StoryRecordFrame(branch=="cling_to_recording"?"record_choice_trust":"record_choice_check");
            }
            yield return StoryRecordOpen(false);yield return RecordSettle();
            if(!StoryRecordCheck(Str(Model.RecordPlayerSnapshot(),"story_source")=="host"&&CaptureButton("Story record source music")!=null,"installed host record remains explicitly labelled when returning for rest"))yield break;
            if(!StoryRecordBlocked("story_record_begin",AfterTheKnock.C.Obj("source","record_player","purpose","music")))yield break;yield return StoryRecordFrame("record_source_swap_required");
            yield return StoryRecordSwapOut();if(storyRecordFailed)yield break;yield return StoryRecordFrame("record_host_sleeved");
            if(!StoryRecordClick("Story record source music"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(Str(Model.RecordPlayerSnapshot(),"story_source")=="music"&&RecordPointerPlace(true),"explicit source switch and actual music record installation"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(RecordPointerClick("power"),"start music motor"))yield break;yield return RecordSettle();if(!StoryRecordCheck(RecordPointerClick("arm"),"move music tonearm"))yield break;yield return RecordSettle();
            string beforeMusic=StoryRecordEconomy(Model);int minute=Int(Model.State,"minute");double sanity=Float(Model.State,"sanity");double energy=Model.Energy;
            if(!StoryRecordCheck(RecordPointerClick("needle"),"lower music needle"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(Bool(Model.RecordPlayerSnapshot(),"ready")&&!Bool(Model.RecordPlayerSnapshot(),"charged")&&StoryRecordEconomy(Model)==beforeMusic,"music hardware waits for explicit rest without auto charge"))yield break;yield return StoryRecordFrame("record_music_ready");
            if(!StoryRecordClick("Story record rest"))yield break;yield return RecordSettle();
            if(!StoryRecordCheck(Int(Model.State,"minute")==minute+20&&Math.Abs(Float(Model.State,"sanity")-Math.Min(100,sanity+6))<.001&&Model.Energy==energy&&Bool(Model.RecordPlayerSnapshot(),"charged"),"explicit rest spends original twenty minutes and grants six sanity once"))yield break;
            if(!StoryRecordCheck(activeRecordPlayer.MusicSource!=null&&activeRecordPlayer.MusicSource.isPlaying&&activeRecordPlayer.MusicSource.volume>.001f,"ordinary physical music remains audible"))yield break;yield return StoryRecordFrame("record_music_rest");
            if(!StoryRecordBlocked("music")||!StoryRecordCheck(!CaptureButton("Story record rest").interactable,"charged disc cannot grant repeated rest"))yield break;
            CloseModal();string musicSave=StoryRecordSave("record-music-rest");if(!StoryRecordCheck(Model.SaveGame(musicSave)&&Model.LoadGame(musicSave),"music charge survives reload"))yield break;yield return StoryRecordOpen(false);yield return RecordSettle();yield return StoryRecordFrame("record_music_reloaded");
            File.WriteAllText(Path.Combine(storyRecordDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyRecordFrames,"width",Screen.width,"height",Screen.height,"physicalPlayer",true,"isolatedProfile",true,"partialReloads",2,"originalAlternatives",2,"legacyEquivalent",true,"explicitRest",true,"separateSources",true,"noAutoCommit",true)));
            Debug.Log("STORY_RECORD_PLAYER_OK: actual platter, arm and needle; partial hardware and listening reload; host source and original ten-minute commit; both original choices; safe source exchange; explicit original music rest");Application.Quit();
        }
    }
}
