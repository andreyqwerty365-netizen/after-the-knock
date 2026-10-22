using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string recordCaptureDirectory;
        RecordPartInput RecordInput(string part) => modalUI?.GetComponentsInChildren<RecordPartInput>().FirstOrDefault(i => i.Part == part);
        bool RecordPointerClick(string part)
        {
            var input = RecordInput(part); var pointer = RecordPointer(input); if (pointer == null) return false;
            var hits = new List<RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0 || hits[0].gameObject != input.gameObject) return false;
            ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            return input.PointerActivated;
        }
        bool RecordPointerDropAway()
        {
            var input=RecordInput("disc");var pointer=RecordPointer(input);if(pointer==null)return false;float before=Float(Model.RecordPlayerSnapshot(),"disc");
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            pointer.position=new Vector2(12,Screen.height-12);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            return !activeRecordPlayer.DiscHeld&&Float(Model.RecordPlayerSnapshot(),"disc")==before;
        }
        bool RecordControlsVisible()
        {
            Canvas.ForceUpdateCanvases();var panel=modalUI.transform.Find("Record player instructions") as RectTransform;var corners=new Vector3[4];panel.GetWorldCorners(corners);
            foreach(var text in panel.GetComponentsInChildren<UnityEngine.UI.Text>()) if(text.preferredHeight>text.rectTransform.rect.height+1){Debug.Log("RECORD_TEXT_OVERFLOW: "+text.text+" required="+text.preferredHeight+" actual="+text.rectTransform.rect.height);return false;}
            Vector2 panelMin=RectTransformUtility.WorldToScreenPoint(null,corners[0]),panelMax=RectTransformUtility.WorldToScreenPoint(null,corners[2]);var panelRect=Rect.MinMaxRect(panelMin.x,panelMin.y,panelMax.x,panelMax.y);
            foreach(string part in new[]{"disc","platter","tray","power","volume","arm","needle"})
            {
                var shapes=activeRecordPlayer.PartShapes(part);if(shapes.Length==0)return false;var b=shapes[0].bounds;foreach(var shape in shapes)b.Encapsulate(shape.bounds);Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
                for(int i=0;i<8;i++){Vector3 p=World.Eye.WorldToScreenPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)return false;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
                bool clear=min.x>=0&&min.y>=0&&max.x<=Screen.width&&max.y<=Screen.height&&!panelRect.Overlaps(Rect.MinMaxRect(min.x,min.y,max.x,max.y));
                Debug.Log("RECORD_VISIBILITY: "+part+" bounds="+min+".."+max+" panel="+panelRect+" clear="+clear);if(!clear)return false;
            }
            return true;
        }
        PointerEventData RecordPointer(RecordPartInput input)
        {
            if (input == null) return null; Physics.SyncTransforms();foreach(var control in modalUI.GetComponentsInChildren<RecordPartInput>())control.UpdateProjection();Canvas.ForceUpdateCanvases();var b = input.HitShape.bounds;
            int candidates=0;for (int y = 0; y < 15; y++) for (int x = 0; x < 15; x++)
            {
                var position = b.center + input.Eye.transform.right * b.extents.magnitude * (x - 7) * .09f + input.Eye.transform.up * b.extents.magnitude * (y - 7) * .09f;
                var p = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = input.Eye.WorldToScreenPoint(position), button = PointerEventData.InputButton.Left };
                if (!input.IsRaycastLocationValid(p.position, null)) continue;
                var hits = new List<RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(p, hits); if (hits.Count > 0 && hits[0].gameObject == input.gameObject) return p;
                if(candidates++<2)Debug.Log("RECORD_RAY_DIAGNOSTIC: "+input.Part+" at="+p.position+" hits="+string.Join(",",hits.Select(h=>h.gameObject.name))+" rect="+((RectTransform)input.transform).rect+" depth="+input.GetComponent<UnityEngine.UI.Graphic>().depth+" canvas="+input.GetComponentInParent<Canvas>().enabled+" raycasters="+UnityEngine.Object.FindObjectsByType<UnityEngine.UI.GraphicRaycaster>(FindObjectsSortMode.None).Length);
            }
            if(candidates==0){var ray=input.Eye.ScreenPointToRay(input.Eye.WorldToScreenPoint(b.center+input.Target.right*.05f));var diagnostics=new List<string>();foreach(var shape in input.Mechanism.Surfaces)if(shape!=null&&shape.Raycast(ray,out var hit,4))diagnostics.Add(shape.name+":"+hit.distance);Debug.Log("RECORD_PHYSICS_DIAGNOSTIC: "+string.Join(",",diagnostics));}
            Debug.Log("RECORD_POINTER_MISS: " + input.Part + " bounds=" + b); return null;
        }
        bool RecordPointerMove(string part, float amount)
        {
            var input = RecordInput(part); var pointer = RecordPointer(input); if (pointer == null) return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerDownHandler); if (!input.PointerActivated) return false;
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.beginDragHandler); Vector2 origin = pointer.position;
                for (int i = 1; i <= 16; i++)
                {
                    pointer.position = origin + (part == "needle" ? Vector2.down : Vector2.right) * amount * Mathf.Max(80, Screen.height * .18f) * i / 16;
                    ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.dragHandler);
                }
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.endDragHandler); return true;
            }
            finally { if (input != null) ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerUpHandler); }
        }
        bool RecordPointerPlace(bool install)
        {
            var input = RecordInput("disc"); var pointer = RecordPointer(input); if (pointer == null) return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerDownHandler); if (!input.PointerActivated) return false;
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.beginDragHandler); Vector2 origin = pointer.position;
                Vector2 grabOffset=origin-(Vector2)input.Eye.WorldToScreenPoint(input.Target.position);
                Vector3 dest = install ? activeRecordPlayer.SeatPosition : activeRecordPlayer.TrayPosition; Vector2 target = (Vector2)input.Eye.WorldToScreenPoint(activeRecordPlayer.transform.TransformPoint(dest))+grabOffset;
                for (int i = 1; i <= 16; i++) { pointer.position = Vector2.Lerp(origin, target, i / 16f); ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.dragHandler); }
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.endDragHandler); return (Float(Model.RecordPlayerSnapshot(), "disc") > .5f) == install;
            }
            finally { if (input != null) ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerUpHandler); }
        }
        bool RecordCheck(bool ok, string why)
        {
            if (ok) return true; Debug.LogError("RECORD_PLAYER_FAILED: " + why); CaptureBasementFrame(Path.Combine(recordCaptureDirectory, "failure.png")); File.WriteAllText(Path.Combine(recordCaptureDirectory, "result.json"), Json.Stringify(AfterTheKnock.C.Obj("ok", false, "message", why))); Application.Quit(1); return false;
        }
        IEnumerator RecordSettle() { float deadline = Time.realtimeSinceStartup + 6; while (!activeRecordPlayer.IsSettled && Time.realtimeSinceStartup < deadline) yield return null; yield return new WaitForSecondsRealtime(.15f); }
        IEnumerator RecordFrame(string name) { yield return RecordSettle(); if(!RecordCheck(RecordControlsVisible(),"physical controls and all instruction text fit: "+name))yield break; CaptureBasementFrame(Path.Combine(recordCaptureDirectory, name + ".png")); }
        IEnumerator CaptureRecordPlayer(string directory)
        {
            recordCaptureDirectory = directory; Directory.CreateDirectory(directory); var stack = new Stack<IEnumerator>(); stack.Push(CaptureRecordSteps());
            while (stack.Count > 0)
            {
                bool next = false; object value = null; Exception error = null; try { next = stack.Peek().MoveNext(); if (next) value = stack.Peek().Current; } catch (Exception e) { error = e; }
                if (error != null) { RecordCheck(false, error.ToString()); yield break; } if (!next) { stack.Pop(); continue; } if (value is IEnumerator nested) stack.Push(nested); else yield return value;
            }
        }
        IEnumerator CaptureRecordSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-recordCaptureWidth"),hi=Array.IndexOf(args,"-recordCaptureHeight");if(wi>=0&&wi+1<args.Length)int.TryParse(args[wi+1],out width);if(hi>=0&&hi+1<args.Length)int.TryParse(args[hi+1],out height);
            Screen.SetResolution(width, height, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f); if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>(); Model.NewGame(); Model.State["day"] = 14; Model.State["minute"] = 1000; Model.State["generator"] = 90d; Model.State["sanity"] = 70d;
            Map(Get(Model.State, "resources"))["fuel"] = 20d; Map(Get(Model.State, "flags"))["electric_lights_on"] = true; BeginGame(); ReturnToCorridor(); yield return null; SelectObject("music"); yield return RecordFrame("01_empty_player");
            Model.Content["events"]=new List<object>();
            if(!RecordCheck(RecordControlsVisible(),"whole record, platter, sleeve and every control are visible outside instructions"))yield break;
            int minute = Int(Model.State, "minute"); double energy = Model.Energy;
            if (!RecordCheck(!RecordPointerMove("needle", 1) && RecordPointerClick("disc") && activeRecordPlayer.DiscHeld && Float(Model.RecordPlayerSnapshot(),"disc")==0, "empty disc blocks needle; ordinary whole-record click lifts without charging the model")) yield break;
            yield return new WaitForSecondsRealtime(.55f); CaptureBasementFrame(Path.Combine(recordCaptureDirectory,"08_held_record_destination.png"));
            if(!RecordCheck(RecordControlsVisible(),"held record and both broad destinations stay clear of instructions"))yield break;
            if(!RecordCheck(RecordPointerClick("platter")&&Float(Model.RecordPlayerSnapshot(),"disc")==1,"ordinary broad platter click seats held record"))yield break;
            yield return null; var discPose=activeRecordPlayer.Part("disc").position; string pausedState=Json.Stringify(Model.State); var source=modalUI; OpenTesterFeedback(); yield return new WaitForSecondsRealtime(.25f);
            if(!RecordCheck(TesterFeedbackActive&&ReferenceEquals(source,modalUI)&&Vector3.Distance(discPose,activeRecordPlayer.Part("disc").position)<.00001f&&pausedState==Json.Stringify(Model.State),"F2 freezes moving record and model"))yield break; CloseTesterFeedback(); yield return RecordFrame("02_disc_seated");
            if (!RecordCheck(RecordPointerMove("power", .40f), "partial motor knob")) yield break; yield return RecordSettle();
            string save=Path.Combine(recordCaptureDirectory,"isolated-profile","record-progress.json"); if(!RecordCheck(Model.SaveGame(save),"partial hardware saves"))yield break;
            var oldActor=recordPlayer; CloseModal(); Destroy(oldActor.gameObject); yield return null;
            if(!RecordCheck(Model.LoadGame(save),"hardware loads into fresh actor"))yield break; Model.Content["events"]=new List<object>(); SelectObject("music"); yield return RecordSettle();
            if(!RecordCheck(Mathf.Abs(Float(Model.RecordPlayerSnapshot(),"power")-.4f)<.025f&&Float(Model.RecordPlayerSnapshot(),"disc")==1&&RecordPointerMove("power", 1),"fresh partial knob restored and completes"))yield break; yield return RecordSettle();
            if (!RecordCheck(RecordPointerClick("arm"), "ordinary headshell click moves raised arm over vinyl")) yield break; yield return RecordFrame("03_raised_arm");
            if (!RecordCheck(RecordPointerClick("needle") && Bool(Model.RecordPlayerSnapshot(), "charged"), "ordinary cue click charges original music")) yield break; yield return RecordFrame("04_playing");
            if(!RecordCheck(activeRecordPlayer.MusicSource.clip!=null&&activeRecordPlayer.MusicSource.isPlaying&&activeRecordPlayer.MusicSource.volume>.001f,"real licensed recording plays after physical contact"))yield break;
            activeRecordPlayer.SetAudioGain(0,.42f); if(!RecordCheck(activeRecordPlayer.MusicSource.volume==0,"global master mute is immediate"))yield break; activeRecordPlayer.SetAudioGain(.8f,.42f);
            double sanity = Float(Model.State, "sanity"); int chargedMinute = Int(Model.State, "minute");
            if (!RecordCheck(!RecordPointerMove("arm", -1) && !RecordPointerPlace(false), "needle down blocks sweep/removal")) yield break;
            if (!RecordCheck(RecordPointerMove("volume", -1) && !Bool(Model.RecordPlayerSnapshot(), "playing"), "mute knob")) yield break; yield return RecordFrame("05_muted");
            if (!RecordCheck(RecordPointerMove("volume", .65f) && Bool(Model.RecordPlayerSnapshot(), "playing") && sanity == Float(Model.State, "sanity") && chargedMinute == Int(Model.State, "minute"), "resume has no repeated effects")) yield break; yield return RecordSettle();
            if (!RecordCheck(RecordPointerClick("needle"), "cue lift click")) yield break; yield return RecordSettle();
            if (!RecordCheck(RecordPointerClick("arm"), "arm parks after lift click")) yield break; yield return RecordSettle();
            if (!RecordCheck(RecordPointerClick("power"), "motor stops by click")) yield break; yield return RecordSettle();
            if (!RecordCheck(RecordPointerPlace(false), "stationary disc removes")) yield break; yield return RecordFrame("06_returned_disc");
            if(!RecordCheck(RecordPointerDropAway(),"wrong drop cancels softly without changing disc state"))yield break;yield return RecordSettle();
            if(!RecordCheck(RecordPointerPlace(true),"off-centre grab drags record onto broad platter"))yield break;yield return RecordSettle();
            if(!RecordCheck(RecordPointerClick("disc"),"installed record can be lifted by ordinary click"))yield break;yield return new WaitForSecondsRealtime(.55f);
            if(!RecordCheck(RecordPointerClick("tray"),"ordinary sleeve click returns held record"))yield break;yield return RecordSettle();
            if (!RecordCheck(activeRecordPlayer.CheckClearances()&&activeRecordPlayer.CheckEnvironmentClearance() && energy == Model.Energy && chargedMinute - minute == 20, "sampled clearances, free gestures, original20minutes, table on floor and clear of room doors")) yield break;
            CloseModal(); World.PlacePlayer(new Vector3(0,.06f,-3.1f),130,25); yield return null; CaptureBasementFrame(Path.Combine(recordCaptureDirectory, "07_corridor.png"));
            File.WriteAllText(Path.Combine(recordCaptureDirectory, "result.json"), Json.Stringify(AfterTheKnock.C.Obj("ok", true, "captures", 8))); Debug.Log("RECORD_PLAYER_PLAYER_OK: ordinary record/platter/sleeve clicks, off-centre drag, wrong-drop return, toggle controls, horizontal volume, cue, mute/resume, safe removal and clearance"); Application.Quit();
        }
    }
}

