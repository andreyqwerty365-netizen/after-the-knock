using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock.EditorTools
{
    public static class TesterFeedbackSmoke
    {
        static void Need(bool value,string reason){if(!value)throw new Exception("TESTER_FEEDBACK_SMOKE_FAIL: "+reason);}
        public static void Run()
        {
            GameObject root=null;Texture2D original=null,annotated=null;
            try
            {
                var open=typeof(ShelterView).GetMethod("OpenTesterFeedback");
                var save=typeof(ShelterView).GetMethod("SaveTesterFeedback");
                var last=typeof(ShelterView).GetProperty("TesterLastFeedbackPath");
                Need(open!=null&&save!=null&&last!=null,"feedback API must exist before the tester can save a note");
                root=new GameObject("Tester feedback smoke");root.AddComponent<TesterBuildMarker>();
                var view=root.AddComponent<ShelterView>();
                typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                view.LaunchTesterScenario("mechanics","generator");
                Need(view.TesterCurrentPanel=="item","generator fixture opens actual equipment UI");
                var modalField=typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic);
                var originalPanel=(GameObject)modalField.GetValue(view);
                var originalCamera=view.World.Eye.transform.position;
                var originalRotation=view.World.Eye.transform.rotation;
                var originalFov=view.World.Eye.fieldOfView;
                string before=Json.Stringify(view.Model.State);
                open.Invoke(view,null);
                Need(view.TesterCurrentPanel=="tester_feedback"&&!view.enabled,"feedback stops base keyboard and item input");
                Need(before==Json.Stringify(view.Model.State),"opening note preserves the base state");
                var image=view.GetComponentsInChildren<RawImage>().FirstOrDefault(i=>i.name=="Tester feedback screenshot");
                Need(image!=null&&image.texture!=null,"note displays the original screenshot");
                Canvas.ForceUpdateCanvases();
                var selection=image.GetComponents<MonoBehaviour>().FirstOrDefault(c=>c.GetType().Name=="TesterFeedbackRegion");
                Need(selection!=null,"screenshot accepts a dragged region");
                var rect=image.rectTransform.rect;
                var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
                pointer.position=RectTransformUtility.WorldToScreenPoint(null,image.rectTransform.TransformPoint(new Vector3(rect.xMin+rect.width*.2f,rect.yMin+rect.height*.25f)));
                ExecuteEvents.Execute(image.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                pointer.position=RectTransformUtility.WorldToScreenPoint(null,image.rectTransform.TransformPoint(new Vector3(rect.xMin+rect.width*.6f,rect.yMin+rect.height*.7f)));
                ExecuteEvents.Execute(image.gameObject,pointer,ExecuteEvents.dragHandler);
                ExecuteEvents.Execute(image.gameObject,pointer,ExecuteEvents.pointerUpHandler);
                var area=(Rect)selection.GetType().GetProperty("NormalizedRect").GetValue(selection);
                Need(Mathf.Abs(area.x-.2f)<.005f&&Mathf.Abs(area.y-.25f)<.005f&&Mathf.Abs(area.width-.4f)<.005f&&Mathf.Abs(area.height-.45f)<.005f,"drag uses screenshot coordinates with bottom-left origin");
                const string comment="Проверочная заметка: генератор — дрожит крепление.";
                string path=(string)save.Invoke(view,new object[]{comment,area});
                Need(File.Exists(path)&&(string)last.GetValue(view)==path,"saved report path is exposed for the chat");
                Need(path.Contains("editor-smoke-profiles")&&path.Contains("tester-profile")&&path.Contains("Feedback"),"editor note stays in its isolated tester profile");
                var report=D.Map(Json.Parse(File.ReadAllText(path)));
                Need(D.S(report,"comment")==comment&&D.S(report,"selected_id")=="generator","report preserves the note and selected test");
                Need(D.S(D.Map(D.Get(report,"context")),"modal_kind")=="item","report describes original equipment rather than feedback UI");
                Need(Json.Stringify(D.Map(D.Get(report,"state_snapshot")))==before&&Json.Stringify(view.Model.State)==before,"snapshot and base state are unchanged by the overlay and save");
                Need(D.List(D.Get(report,"visible_texts")).Count>0&&D.S(report,"utc_time").Length>0,"visible text and capture time accompany the screenshot");
                string directory=Path.GetDirectoryName(path);
                byte[] originalBytes=File.ReadAllBytes(Path.Combine(directory,"screenshot.png")),annotatedBytes=File.ReadAllBytes(Path.Combine(directory,"annotated.png"));
                Need(!originalBytes.SequenceEqual(annotatedBytes)&&File.Exists(Path.Combine(directory,"report.txt")),"annotation and readable companion are written");
                original=new Texture2D(2,2);annotated=new Texture2D(2,2);
                Need(ImageConversion.LoadImage(original,originalBytes)&&ImageConversion.LoadImage(annotated,annotatedBytes),"both PNGs decode");
                Need(original.width==Screen.width&&original.height==Screen.height&&annotated.width==original.width&&annotated.height==original.height,"captures keep the original screen size");
                int x=Mathf.FloorToInt(area.xMin*annotated.width),bottom=Mathf.FloorToInt(area.yMin*annotated.height),top=Mathf.CeilToInt(area.yMax*annotated.height)-1;
                var low=annotated.GetPixel(x,bottom);var high=annotated.GetPixel(x,top);
                Need(low.r>.9f&&low.g<.2f&&high.r>.9f&&high.g<.2f,"red frame is at both correct screenshot Y coordinates");
                Need(annotated.GetPixel(5,5)==original.GetPixel(5,5),"annotation leaves unrelated pixels intact");
                string optionalPath=(string)save.Invoke(view,new object[]{"",area});
                Need(D.S(D.Map(Json.Parse(File.ReadAllText(optionalPath))),"comment")=="Замечание к выделенной области","selected region can be submitted without a typed explanation");
                typeof(ShelterView).GetMethod("CloseTesterFeedback",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Need(view.enabled&&view.TesterCurrentPanel=="item","closing note returns to the interactive test");
                Need(originalPanel!=null&&ReferenceEquals(originalPanel,modalField.GetValue(view)),"closing note keeps the original live equipment panel instead of restarting it");
                Need(before==Json.Stringify(view.Model.State),"closing note preserves the exact operation state and resources");
                Need(view.World.Eye.transform.position==originalCamera&&view.World.Eye.transform.rotation==originalRotation&&view.World.Eye.fieldOfView==originalFov,"closing note preserves the focused camera");
                open.Invoke(view,null);
                var copy=view.GetComponentsInChildren<Button>().First(b=>b.name=="Choice: Скопировать для чата");
                Need(!copy.interactable,"a new note cannot copy the previous report before it is saved");
                typeof(ShelterView).GetMethod("CloseTesterFeedback",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Debug.Log("TESTER_FEEDBACK_SMOKE_OK: real capture, drag mapping, original context/state, isolated files, red annotation, scene return; "+path);
                UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(annotated);UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(original!=null)UnityEngine.Object.DestroyImmediate(original);if(annotated!=null)UnityEngine.Object.DestroyImmediate(annotated);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
