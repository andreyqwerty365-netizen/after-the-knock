using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool OpeningNaturalCapture=>Array.IndexOf(Environment.GetCommandLineArgs(),"-openingNaturalCapture")>=0;

        // The menu and all gameplay continue to own their normal input and saves.
        void StartOpeningNaturalCapture(string directory)
        {
            var observer=gameObject.AddComponent<OpeningNaturalCaptureObserver>();
            observer.Configure(directory,()=>
            {
                var state=Model.State;
                var npcs=D.Map(D.Get(state,"npcs"));
                var dialogues=new Dictionary<string,object>();
                foreach(var pair in npcs)
                {
                    var current=D.Map(D.Get(D.Map(pair.Value),"current_dialogue"));
                    if(current.Count>0)dialogues[pair.Key]=current;
                }
                var reveals=modalUI!=null?modalUI.GetComponentsInChildren<PrologueTextReveal>():new PrologueTextReveal[0];
                bool textPending=typingActive||cinematicActive&&!cinematicRevealed||reveals.Any(reveal=>!reveal.IsComplete);
                return AfterTheKnock.C.Obj("playing",playing,"menu",menuUI!=null&&menuUI.activeInHierarchy,
                    "stage",OpeningSystem.NextStep(state),"goal",OpeningSystem.Goal(state),
                    "mainline_stage",D.S(D.Map(D.Get(state,"mainline_state")),"stage"),
                    "prologue_step",D.I(D.Map(D.Get(state,"flags")),"opening_prologue_step"),
                    "modal",modalKind,"room",currentRoomId,"focus",FocusId,
                    "dialogue_page",dialoguePage,"dialogue_typing",typingActive,
                    "dialogue_has_next",DialogueHasNext,"dialogue_speech_active",DialogueSpeechActive,"dialogue_speech_consumed",DialogueSpeechConsumed,"dialogue_visible",CurrentDialogueText,
                    "text_pending",textPending,"completed_text",textPending?"":CurrentDialogueText+"\n"+
                        (cinematicActive?cinematicFullText:"")+string.Join("\n",reveals.Select(reveal=>reveal.GetComponent<Text>()?.text??"")),
                    "dialogues",dialogues,"state",state,
                    "camera_position",World!=null?OpeningNaturalCaptureObserver.Vector(World.Eye.transform.position):null,
                    "camera_forward",World!=null?OpeningNaturalCaptureObserver.Vector(World.Eye.transform.forward):null);
            });
        }
    }

    // A separate Update avoids coupling evidence collection to gameplay early returns.
    public sealed class OpeningNaturalCaptureObserver:MonoBehaviour
    {
        Func<Dictionary<string,object>> read;
        string directory,pendingSignature="",capturedSignature="";
        StreamWriter events;
        DateTime lastSnapshotRequest;
        float started,pendingSince,nextPoll,nextProgress,nextPointer;
        int sequence,frames;
        bool finished;
        readonly KeyCode[] keys=Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>().Where(k=>(int)k>0&&(int)k<330).Distinct().ToArray();
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false);

        public static Dictionary<string,object> Vector(Vector3 value)=>C.Obj("x",value.x,"y",value.y,"z",value.z);
        public void Configure(string path,Func<Dictionary<string,object>> snapshot)
        {
            directory=Path.GetFullPath(path);Directory.CreateDirectory(directory);
            read=snapshot;started=Time.realtimeSinceStartup;
            events=new StreamWriter(Path.Combine(directory,"events.jsonl"),false,Utf8){AutoFlush=true};
            Record("session_started",C.Obj("process_id",System.Diagnostics.Process.GetCurrentProcess().Id,
                "profile",Path.Combine(directory,"isolated-profile"),"input_source","ordinary_player_input",
                "bindings",GamePreferences.Actions.ToDictionary(action=>action,action=>(object)GamePreferences.Key(action).ToString())));
            WriteProgress(false);
            Debug.Log("OPENING_NATURAL_CAPTURE_READY: ordinary menu; observer only; "+directory);
        }
        void Record(string kind,object data)
        {
            if(events==null)return;
            events.WriteLine(Json.Stringify(C.Obj("sequence",++sequence,"utc",DateTime.UtcNow.ToString("o"),
                "elapsed_seconds",Time.realtimeSinceStartup-started,"frame",Time.frameCount,"kind",kind,"data",data)));
        }
        Dictionary<string,object> Snapshot()
        {
            var value=read();
            value["screen"]=C.Obj("width",Screen.width,"height",Screen.height,"focused",Application.isFocused);
            value["audio_muted"]=CaptureAudioPolicy.Muted;
            value["visible_text"]=UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                .Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.text))
                .Select(t=>(object)C.Obj("name",t.name,"text",t.text)).ToList();
            value["buttons"]=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(b=>b.isActiveAndEnabled).Select(b=>
                {
                    var rect=b.transform as RectTransform;var bounds=new Vector3[4];rect.GetWorldCorners(bounds);
                    return (object)C.Obj("name",b.name,"interactable",b.IsInteractable(),
                        "text",string.Join(" ",b.GetComponentsInChildren<Text>().Select(t=>t.text)),
                        "bottom_left",Vector(bounds[0]),"top_right",Vector(bounds[2]));
                }).ToList();
            return value;
        }
        static string Signature(Dictionary<string,object> value)
        {
            return Json.Stringify(C.Obj("menu",D.Get(value,"menu"),"stage",D.Get(value,"stage"),
                "mainline_stage",D.Get(value,"mainline_stage"),"prologue_step",D.Get(value,"prologue_step"),
                "modal",D.Get(value,"modal"),"room",D.Get(value,"room"),
                "dialogue_page",D.Get(value,"dialogue_page"),"completed_text",D.Get(value,"completed_text"),"dialogues",D.Get(value,"dialogues")));
        }
        void ObserveInput(float now)
        {
            foreach(var key in keys)
            {
                if(Input.GetKeyDown(key))Record("key_down",C.Obj("key",key.ToString()));
                if(Input.GetKeyUp(key))Record("key_up",C.Obj("key",key.ToString()));
            }
            for(int button=0;button<3;button++)
            {
                if(Input.GetMouseButtonDown(button))Record("pointer_down",Pointer(button));
                if(Input.GetMouseButtonUp(button))Record("pointer_up",Pointer(button));
            }
            if(now<nextPointer)return;nextPointer=now+.1f;
            float x=Input.GetAxisRaw("Mouse X"),y=Input.GetAxisRaw("Mouse Y"),wheel=Input.mouseScrollDelta.y;
            if(x!=0||y!=0||wheel!=0)Record("pointer_motion",C.Obj("position",Vector(Input.mousePosition),
                "delta_x",x,"delta_y",y,"wheel",wheel,"left_held",Input.GetMouseButton(0),"right_held",Input.GetMouseButton(1)));
        }
        static Dictionary<string,object> Pointer(int button)
        {
            var data=C.Obj("button",button,"position",Vector(Input.mousePosition));
            var system=UnityEngine.EventSystems.EventSystem.current;
            if(system!=null)
            {
                var hits=new List<RaycastResult>();system.RaycastAll(new PointerEventData(system){position=Input.mousePosition},hits);
                data["ui_hit"]=hits.Count>0?hits[0].gameObject.name:"";
            }
            return data;
        }
        void Update()
        {
            if(read==null||finished)return;
            try
            {
                float now=Time.realtimeSinceStartup;ObserveInput(now);
                if(now<nextPoll)return;nextPoll=now+.2f;
                var snapshot=Snapshot();string signature=Signature(snapshot);
                if(signature!=pendingSignature){pendingSignature=signature;pendingSince=now;Record("view_changed",snapshot);}
                string request=Path.Combine(directory,"snapshot.request");
                bool requested=File.Exists(request)&&File.GetLastWriteTimeUtc(request)>lastSnapshotRequest;
                if(requested)lastSnapshotRequest=File.GetLastWriteTimeUtc(request);
                if(requested||signature!=capturedSignature&&now-pendingSince>=1f&&!D.B(snapshot,"text_pending"))
                {
                    capturedSignature=signature;string frame=(++frames).ToString("D4")+"_view.png";
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory,frame));
                    Record(requested?"requested_view":"stable_view",C.Obj("frame_file",frame,"snapshot",snapshot));
                }
                if(now>=nextProgress){nextProgress=now+1;WriteProgress(false,snapshot);}
            }
            catch(Exception error)
            {
                Record("observer_error",C.Obj("message",error.ToString()));
                Debug.LogError("OPENING_NATURAL_OBSERVER_FAILED: "+error.Message);Finish();
            }
        }
        void WriteProgress(bool closed,Dictionary<string,object> snapshot=null)
        {
            var elapsed=Time.realtimeSinceStartup-started;
            var value=C.Obj("schema_version",1,"session_closed",closed,"elapsed_seconds",elapsed,
                "session_ten_minutes_elapsed",elapsed>=600,
                "timing_note","Wall clock includes menus and tool delays; it does not establish novice playtime or pacing.",
                "events",sequence,"frames_requested",frames,
                "snapshot",snapshot??Snapshot());
            string destination=Path.Combine(directory,"progress.json"),temporary=destination+".tmp";
            File.WriteAllText(temporary,Json.Stringify(value),Utf8);
            if(File.Exists(destination))File.Replace(temporary,destination,null);else File.Move(temporary,destination);
        }
        void Finish()
        {
            if(finished||events==null)return;finished=true;
            try{Record("session_closed",C.Obj());WriteProgress(true);}finally{events.Dispose();events=null;}
        }
        void OnApplicationQuit(){Finish();}
        void OnDestroy(){Finish();}
    }
}
