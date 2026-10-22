#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class InteractionFeedbackUsabilitySmoke
    {
        [InitializeOnLoadMethod]
        static void SilenceBatchVerification(){if(Application.isBatchMode){AudioListener.volume=0;AudioListener.pause=true;}}
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException("INTERACTION_FEEDBACK_FAIL: "+message);}
        public static void RunCapture()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Hold capture regression",typeof(RectTransform),typeof(EventSystem));
                var hold=root.AddComponent<ItemHoldInput>();int releases=0;hold.Released=seconds=>releases++;
                var pointer=new PointerEventData(root.GetComponent<EventSystem>()){button=PointerEventData.InputButton.Left};
                hold.OnPointerDown(pointer);hold.OnPointerExit(pointer);
                Need(releases==0,"leaving a held control must not release the captured gesture");
                hold.OnPointerUp(pointer);Need(releases==1,"physical release ends a hold exactly once");
                hold.OnPointerDown(pointer);typeof(ItemHoldInput).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(hold,null);hold.enabled=false;
                Need(releases==2,"closing or disabling a hold releases it without leaving a stuck action");
                Debug.Log("INTERACTION_CAPTURE_USABILITY_OK: stable hold outside target, release once, disable cleanup");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunGuide()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Physical feedback regression",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(EventSystem));
                root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var eye=new GameObject("Eye").AddComponent<Camera>();eye.transform.position=new Vector3(0,0,-3);
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.transform.localScale=Vector3.one*.5f;Physics.SyncTransforms();
                var node=new GameObject("Working handle",typeof(RectTransform),typeof(Image));node.transform.SetParent(root.transform,false);
                var input=node.AddComponent<PhysicalEquipmentInput>();input.Target=part.transform;input.Eye=eye;input.HitShape=part.GetComponent<Collider>();input.Mode="rotate";
                typeof(PhysicalEquipmentInput).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(input,null);
                var type=typeof(ShelterView).Assembly.GetType("AfterTheKnock.PhysicalInteractionGuide");Need(type!=null,"all physical scenes need discoverable control labels and gesture hints");
                var guide=(Component)type.GetMethod("Install").Invoke(null,new object[]{root,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")});
                type.GetMethod("RefreshControls").Invoke(guide,null);
                var bar=(RectTransform)guide.transform.Find("Physical control guidance/Current gesture");var edge=RectTransformUtility.WorldToScreenPoint(null,bar.TransformPoint(bar.rect.max));
                Need(edge.x<=Screen.width*.60f,"gesture hint stays over the object area and cannot cover the right reading heading");
                var cueType=typeof(ShelterView).Assembly.GetType("AfterTheKnock.PhysicalControlCue");var cue=node.GetComponent(cueType);
                Need(cue!=null,"guide attaches to a working physical control");
                var pointer=new PointerEventData(root.GetComponent<EventSystem>()){position=eye.WorldToScreenPoint(part.transform.position),button=PointerEventData.InputButton.Left};
                ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerEnterHandler);ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerExitHandler);
                Need((bool)cueType.GetProperty("Held").GetValue(cue),"cue stays captured outside moving target");
                ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerEnterHandler);ExecuteEvents.Execute(node,pointer,ExecuteEvents.pointerUpHandler);
                cueType.GetMethod("RefreshVisual").Invoke(cue,null);
                Need(!(bool)cueType.GetProperty("Held").GetValue(cue),"cue releases with pointer");
                Need(part.GetComponent<ObjectContour>()!=null&&Array.Exists(part.GetComponentsInChildren<MeshRenderer>(),r=>r.name.StartsWith("Object contour")&&r.enabled),"hover outline remains visible after release under stationary pointer");
                var locked=new GameObject("Unavailable rotation",typeof(RectTransform));locked.transform.SetParent(root.transform,false);var rotation=locked.AddComponent<ItemRotationInput>();rotation.Allowed=()=>false;
                type.GetMethod("RefreshControls").Invoke(guide,null);var lockedCue=locked.GetComponent(cueType);
                ExecuteEvents.Execute(locked,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(locked,pointer,ExecuteEvents.beginDragHandler);
                Need(!(bool)cueType.GetProperty("Held").GetValue(lockedCue),"an unavailable rotation never pretends that it was grabbed");
                foreach(var graphic in guide.transform.Find("Physical control guidance").GetComponentsInChildren<Graphic>())Need(!graphic.raycastTarget,"guide graphics never steal real clicks");
                cueType.GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(cue,null);
                UnityEngine.Object.DestroyImmediate(root);Need(!Array.Exists(part.GetComponentsInChildren<MeshRenderer>(),r=>r.name.StartsWith("Object contour")&&r.enabled),"closing scene clears guide emphasis");
                Debug.Log("INTERACTION_GUIDE_USABILITY_OK: discoverability, captured feedback, stable release outline, nonblocking graphics, cleanup");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunRing()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Radio ring capture",typeof(RectTransform),typeof(Canvas),typeof(EventSystem));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var node=new GameObject("Radio dial",typeof(RectTransform));node.transform.SetParent(root.transform,false);((RectTransform)node.transform).sizeDelta=Vector2.one*100;
                var ring=node.AddComponent<PrologueDialTarget>();node.AddComponent<ItemRotationInput>();
                var guideType=typeof(ShelterView).Assembly.GetType("AfterTheKnock.PhysicalInteractionGuide");var guide=(Component)guideType.GetMethod("Install").Invoke(null,new object[]{root,null});guideType.GetMethod("RefreshControls").Invoke(guide,null);
                var p=new PointerEventData(root.GetComponent<EventSystem>()){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(node,p,ExecuteEvents.pointerEnterHandler);ExecuteEvents.Execute(node,p,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(node,p,ExecuteEvents.pointerExitHandler);
                using(var mesh=new VertexHelper()){typeof(PrologueDialTarget).GetMethod("OnPopulateMesh",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(VertexHelper)},null).Invoke(ring,new object[]{mesh});Need(mesh.currentVertCount>0,"radio ring remains visible while its dial is captured outside its small circle");}
                ExecuteEvents.Execute(node,p,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(node,p,ExecuteEvents.pointerExitHandler);
                using(var mesh=new VertexHelper()){typeof(PrologueDialTarget).GetMethod("OnPopulateMesh",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(VertexHelper)},null).Invoke(ring,new object[]{mesh});Need(mesh.currentVertCount==0,"ring stops after release outside dial");}
                Debug.Log("INTERACTION_RING_USABILITY_OK: captured ring survives exit and clears after release");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunPause()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Paused physical gesture",typeof(RectTransform),typeof(EventSystem));var view=root.AddComponent<ShelterView>();var feedback=new GameObject("F2 overlay");
                typeof(ShelterView).GetField("testerFeedbackUI",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(view,feedback);
                var draft=typeof(ShelterView).GetField("testerFeedbackDraft",BindingFlags.Instance|BindingFlags.NonPublic);draft.SetValue(view,Activator.CreateInstance(draft.FieldType,true));
                var node=new GameObject("Door grip",typeof(RectTransform));node.transform.SetParent(root.transform,false);var input=node.AddComponent<PrologueDoorInput>();var grabbed=typeof(PrologueDoorInput).GetField("grabbed",BindingFlags.Instance|BindingFlags.NonPublic);grabbed.SetValue(input,1);
                typeof(PrologueDoorInput).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(input,null);
                Need((int)grabbed.GetValue(input)==1,"F2 pause preserves the real prologue door grip");
                var resume=typeof(PrologueDoorInput).GetMethod("ResumeTesterInput");Need(resume!=null,"released prologue grip has a resume cleanup path");resume.Invoke(input,null);Need((int)grabbed.GetValue(input)==-1,"mouse released during feedback cannot leave a stuck door grip");
                Debug.Log("INTERACTION_PAUSE_USABILITY_OK: door grip survives pause and released mouse clears on resume");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunStoryWatch()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("First-night story watch warning");var view=root.AddComponent<ShelterView>();typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                view.Model.NewGame();var flags=D.Map(D.Get(view.Model.State,"flags"));
                flags["story_progression"]=true;flags["manual_cycle"]=true;flags["cycle_phase"]="night";flags["opening_profile"]=true;flags["opening_player_watch"]=true;
                view.Model.State["tasks"]=new System.Collections.Generic.List<object>();
                typeof(ShelterView).GetMethod("OpenStoryProgression",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                string warning=OpeningSystem.SleepWatchWarning(view.Model.State);
                Need(warning.Length>0&&Array.Exists(root.GetComponentsInChildren<Text>(),t=>t.text.Contains(warning)),"story transition must explain abandoning a personal watch before morning");
                Need(Array.Exists(root.GetComponentsInChildren<Button>(),b=>b.name=="Story progression advance"&&b.GetComponentInChildren<Text>().text.Contains("без дежурного")),"morning transition labels the unguarded choice");
                var blocked=view.Model.StoryProgressionSnapshot();
                Need(!D.B(blocked,"can_advance")&&D.S(blocked,"problem")!=""&&Array.Exists(root.GetComponentsInChildren<Text>(),t=>t.text.Contains(D.S(blocked,"problem"))),"watch warning must preserve the reason a morning transition is blocked");
                flags["opening_player_watch"]=false;
                typeof(ShelterView).GetMethod("OpenStoryProgression",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Need(!Array.Exists(root.GetComponentsInChildren<Button>(),b=>b.name=="Story progression advance"&&b.GetComponentInChildren<Text>().text.Contains("без дежурного")),"restoring the companion's watch clears the warning label");
                Debug.Log("INTERACTION_STORY_WATCH_OK: personal watch warning and explicit morning choice");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunStoryClock()
        {
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Optional story-mode physical clock");var view=root.AddComponent<ShelterView>();typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                view.Model.NewGame();var flags=D.Map(D.Get(view.Model.State,"flags"));flags["story_progression"]=true;flags["story_alarm_flow"]=true;flags["opening_profile"]=true;flags["mainline_enabled"]=true;
                typeof(ShelterView).GetMethod("OpenAlarmClock",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Need(root.GetComponentsInChildren<AlarmClockInput>().Length==4,"story mode must keep all four physical clock controls accessible");
                Need(view.Model.StoryProgressionEnabled,"clock interaction does not disable story mode or restore the calendar gate");
                Debug.Log("INTERACTION_STORY_CLOCK_OK: optional physical clock remains usable in story mode");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
