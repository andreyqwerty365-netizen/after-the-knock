using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        GamePreferences.Snapshot capturePreferences;
        void RememberCapturePreferences(){capturePreferences=GamePreferences.Capture();}
        void RestoreCapturePreferences(){if(capturePreferences==null)return;GamePreferences.Restore(capturePreferences);capturePreferences=null;}
        IEnumerator CaptureDevelopment(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(Screen.width>=2500?2560:1920,Screen.width>=2500?1440:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1.2f);
            BeginGame();Model.NewGame();atmosphere.SetVolumes(.8f,.42f,.72f);
            if(!CaptureCheck(atmosphere.ImportedClipCount==16,"all supplied recordings loaded in Windows Player"))yield break;
            foreach(string cue in new[]{"breath","glass","radio","whisper","climax"})
            {
                atmosphere.SetVolumes(.8f,0,.72f);
                if(cue=="climax")atmosphere.PlayHorrorPeak(4,World.Eye.transform.position);else atmosphere.PlayHorrorCue(cue,World.Eye.transform.position);
                string recording=atmosphere.LastImportedRecording;var clip=Resources.Load<AudioClip>("Audio/HorrorImported/"+recording);
                var source=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault(s=>s.clip==clip&&s.isPlaying);
                if(!CaptureCheck(clip!=null&&source!=null,"actual imported playback for "+cue+": "+recording))yield break;
                float[] importedSamples=new float[512];double importedRms=0;
                for(int sample=0;sample<14;sample++){yield return new WaitForSecondsRealtime(.08f);source.GetOutputData(importedSamples,0);importedRms=Math.Max(importedRms,Math.Sqrt(importedSamples.Sum(v=>(double)v*v)/importedSamples.Length));}
                if(!CaptureCheck(importedRms>.00001,"decoded imported audio reaches source output: "+recording))yield break;
                atmosphere.SetVolumes(.8f,0,0);if(!CaptureCheck(source.volume==0,"effects control mutes imported source immediately"))yield break;
                atmosphere.SetVolumes(0,1,1);if(!CaptureCheck(source.volume==0,"master control mutes imported source immediately"))yield break;
                source.Stop();Debug.Log("IMPORTED_AUDIO_PLAYER_OK: "+cue+" "+recording+" rms="+importedRms.ToString("F6"));
            }
            atmosphere.SetVolumes(.8f,.42f,.72f);
            for(int pass=0;pass<2;pass++)
            {
                int width=pass==0?1920:2560,height=pass==0?1080:1440;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
                ReturnToCorridor();Model.NewGame();foreach(var e in List(Get(Model.Content,"events")))Map(Get(Model.State,"flags"))["event_"+Str(Map(e),"id")]=true;
                DiagnosticTime(1,1200);Model.State["visitor"]="lev";Map(Get(Model.State,"flags"))["visitor_until"]=AfterTheKnock.C.Now(Model.State)+180;Refresh();SelectObject("door");yield return new WaitForSecondsRealtime(.4f);CompleteTyping();yield return null;yield return null;
                if(!CaptureCheck(ExteriorVisitorId=="lev"&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.DoorPath("lev")),"arrival keeps the supplied image"))yield break;
                Capture(Path.Combine(dir,"door_"+width+".png"));
                yield return new WaitForEndOfFrame();yield return null;
                if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Впустить")?.gameObject),"real admission pointer"))yield break;yield return new WaitForSecondsRealtime(.65f);
                if(!CaptureCheck(Model.State["visitor"].ToString()==""&&Npc("lev")["status"].ToString()=="resident","admission is reflected in core state"))yield break;
                foreach(string id in new[]{"nina","mark","asya","tamara","ilya","pavel","arkady"}){Model.State["visitor"]=id;Map(Get(Model.State,"flags"))["visitor_until"]=AfterTheKnock.C.Now(Model.State)+180;if(!CaptureCheck(Model.Perform("door_admit").Ok,"admit nine-person fixture "+id))yield break;}
                ReturnToCorridor();DiagnosticTime(4,480);if(!CaptureCheck(Model.Perform("basement_unlock").Ok,"pump unlock without named resident"))yield break;Refresh();ReturnToCorridor();
                foreach(string room in new[]{"kitchen","bedroom","infirmary","storage","basement"})
                {
                    OpenRoom(room);yield return new WaitForSecondsRealtime(.9f);
                    if(room=="basement"){World.FocusPointForCapture("generator");yield return new WaitForSecondsRealtime(.6f);if(!CaptureCheck(!RoomOverlayActive&&MovementEnabled&&World.Basement.Bulb!=null,"connected walking basement"))yield break;Capture(Path.Combine(dir,room+"_"+width+".png"));yield return new WaitForSecondsRealtime(.3f);ReturnToCorridor();continue;}
                    if(!CaptureCheck(roomStage.Texture.width==width&&roomStage.Texture.height==height,"physical rendering resolution "+room))yield break;
                    foreach(string id in ResidentsInRoom(room).ToArray())
                    {
                        var target=CaptureNode("Resident in room: "+id);if(!CaptureCheck(target!=null&&CaptureClick(target),"occlusion-aware resident pointer "+id+" in "+room))yield break;yield return null;
                        if(!CaptureCheck(FocusId=="npc:"+id,"correct dialogue "+id))yield break;CloseModal();yield return new WaitForEndOfFrame();
                    }
                    if(room=="kitchen"&&!CaptureCheck(roomStage.GetComponentsInChildren<RoomCharacterMotion>().Length==1,"existing Lev model has independent 3D motion"))yield break;
                    yield return new WaitForSecondsRealtime(.4f);float total=0,maxFrame=0;int frames=0;var frameTimes=new List<float>();float deadline=Time.realtimeSinceStartup+3;
                    while(Time.realtimeSinceStartup<deadline){yield return null;float frame=Time.unscaledDeltaTime;total+=frame;maxFrame=Mathf.Max(maxFrame,frame);frameTimes.Add(frame);frames++;}
                    frameTimes.Sort();Debug.Log("DEVELOPMENT_PERFORMANCE: "+room+" "+width+"x"+height+" averageFPS="+(frames/Mathf.Max(.001f,total)).ToString("F1")+" p95FrameMs="+(frameTimes[(int)(frameTimes.Count*.95f)]*1000).ToString("F1")+" maxFrameMs="+(maxFrame*1000).ToString("F1")+" memoryMB="+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576));
                    Capture(Path.Combine(dir,room+"_"+width+".png"));yield return new WaitForSecondsRealtime(.3f);if(room=="bedroom"){roomStage.SwitchView();yield return new WaitForEndOfFrame();Capture(Path.Combine(dir,"bedroom_second_"+width+".png"));yield return new WaitForSecondsRealtime(.3f);}ReturnToCorridor();
                }
                string save=Path.Combine(dir,"development_"+width+".save.json");var slots=Map(Get(Model.State,"npcs")).Where(p=>AfterTheKnock.C.IsResident(Map(p.Value))).ToDictionary(p=>p.Key,p=>Str(Map(p.Value),"room_slot"));if(!CaptureCheck(slots.Count==9&&Model.SaveGame(save),"save nine residents"))yield break;
                foreach(string id in new[]{"vera","lev","nina","mark","asya","tamara"}){Npc(id)["location"]="bedroom";Npc(id)["room_slot"]="";}RoomPlacementSystem.Normalize(Model.State,Model.Content);OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.6f);
                for(int angle=0;angle<2;angle++){foreach(string id in ResidentsInRoom("bedroom").ToArray()){if(!CaptureCheck(CaptureClick(CaptureNode("Resident in room: "+id)),"six-person bedroom angle "+angle+" selects "+id))yield break;yield return null;if(!CaptureCheck(FocusId=="npc:"+id,"six-person selection identity "+id))yield break;CloseModal();yield return new WaitForEndOfFrame();}Capture(Path.Combine(dir,"bedroom_full_"+angle+"_"+width+".png"));yield return new WaitForSecondsRealtime(.3f);if(!CaptureCheck(CaptureClick(CaptureNode("Choice: Другой ракурс")),"room view control remains clickable with six overlapping residents"))yield break;yield return new WaitForEndOfFrame();}ReturnToCorridor();
                Model.NewGame();if(!CaptureCheck(Model.LoadGame(save)&&slots.All(p=>Str(Npc(p.Key),"room_slot")==p.Value),"load preserves nine residents and their slots"))yield break;Refresh();ReturnToCorridor();
                ShowSettings("sound");yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();var master=modalUI.GetComponentsInChildren<Slider>().Single(s=>s.name.Contains("volume_master"));var viewport=master.GetComponentInParent<ScrollRect>();viewport.verticalNormalizedPosition=1;yield return null;Canvas.ForceUpdateCanvases();
                if(!CaptureCheck(master.GetComponent<RectTransform>().rect.height>=28,"sound slider has visible click area"))yield break;
                float previousVolume=master.value,targetFraction=master.value>.5f?.3f:.7f;var sliderRect=master.GetComponent<RectTransform>();var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,sliderRect.TransformPoint(new Vector2(sliderRect.rect.xMin+sliderRect.rect.width*targetFraction,0))),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
                if(!CaptureCheck(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(master.transform),"pointer reaches actual sound control"))yield break;
                ExecuteEvents.Execute(master.gameObject,pointer,ExecuteEvents.pointerDownHandler);yield return null;
                if(!CaptureCheck(Mathf.Abs(master.value-previousVolume)>.1f&&Mathf.Abs(PlayerPrefs.GetFloat("volume_master")-master.value)<.02f&&Mathf.Abs(atmosphere.MasterVolume-master.value)<.02f,"pointer changes persisted master sound setting"))yield break;
                Capture(Path.Combine(dir,"sound_settings_"+width+".png"));yield return new WaitForEndOfFrame();yield return null;CloseModal();atmosphere.SetVolumes(.8f,.42f,.72f);atmosphere.TestSound();
                float[] samples=new float[512];double rms=0;float effects=0;
                for(int sample=0;sample<12;sample++){yield return new WaitForSecondsRealtime(.08f);AudioListener.GetOutputData(samples,0);rms=Math.Max(rms,Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length));effects=Mathf.Max(effects,atmosphere.EffectSpeechSignalLevel);}
                Debug.Log("DEVELOPMENT_AUDIO_PROBE: listener="+rms+" effects="+effects+" dsp="+AudioSettings.dspTime+" listenerVolume="+AudioListener.volume+" pause="+AudioListener.pause);
                if(!CaptureCheck(rms>.00001&&effects>.00001f,"listener and effects have live audible output"))yield break;
                Debug.Log("DEVELOPMENT_AUDIO: "+width+" listenerRMS="+rms.ToString("F6"));atmosphere.SetVolumes(0,.42f,.72f);yield return new WaitForSecondsRealtime(.3f);AudioListener.GetOutputData(samples,0);rms=Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length);
                if(!CaptureCheck(rms<.00001&&atmosphere.AudibleSignalLevel<.00001f,"master zero mutes listener output"))yield break;atmosphere.SetVolumes(.8f,.42f,.72f);
                OpenRoom("kitchen");yield return null;Model.Perform("inspect_clue",Payload("source","radio"));Model.State["day"]=5;Model.Perform("inspect_clue",Payload("source","radio"));var clues=List(Get(Model.State,"journal")).Select(Map).Where(e=>Str(e,"id").StartsWith("evidence_radio")).ToList();Model.Perform("compare_evidence",new Dictionary<string,object>{{"first",Str(clues[0],"id")},{"second",Str(clues[1],"id")}});selectedJournalId=Str(clues[0],"id");OpenJournal();yield return new WaitForSecondsRealtime(.3f);Capture(Path.Combine(dir,"evidence_"+width+".png"));yield return new WaitForEndOfFrame();yield return null;ReturnToCorridor();
            }
            RestoreCapturePreferences();Debug.Log("DEVELOPMENT_CAPTURE_OK: original arrival art, nine saved residents, five expanded rooms, model picking, views, actual slider pointer and listener sound at 1080p and 1440p");Application.Quit(0);
        }
    }
}

