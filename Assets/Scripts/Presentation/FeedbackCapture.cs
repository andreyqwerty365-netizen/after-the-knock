using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator FinishFeedbackDialogue()
        {
            // A question can rebuild its page list on the next frame. Re-evaluate the bound after layout.
            for(int i=0;i<System.Math.Max(30,(dialoguePages==null?0:dialoguePages.Count)*2+6)&&DialogueSpeechActive;i++)
            {if(typingActive)CompleteTyping();else AdvanceDialogue();yield return null;}
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
        }
        IEnumerator ReachCapturedVisitorQuestion(string question)
        {
            yield return FinishFeedbackDialogue();
            for(int attempt=0;attempt<20;attempt++)
            {
                if(CaptureButton("Door question: "+question)!=null)yield break;
                var next=CaptureButton("Visitor next topics")??CaptureButton("Choice: Другие темы");
                if(next==null||!CaptureClick(next.gameObject)){CaptureCheck(false,"visitor question page is reachable: "+question);yield break;}
                yield return null;yield return FinishFeedbackDialogue();
            }
            CaptureCheck(false,"visitor question pagination terminates: "+question);
        }
        bool FeedbackFits(string label)
        {
            Canvas.ForceUpdateCanvases();var scroll=modalBody.GetComponentInParent<ScrollRect>();
            return CaptureCheck(scroll==null||scroll.content.rect.height<=scroll.viewport.rect.height+3,label+" must fit without scrolling: "+scroll.content.rect.height+" / "+scroll.viewport.rect.height);
        }
        IEnumerator FeedbackFrame(string dir,string name)
        {yield return new WaitForSecondsRealtime(.25f);Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(dir,name+".png"));yield return null;}
        IEnumerator CaptureFeedback(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            GamePreferences.Set("camera_effects",.3f);GamePreferences.Set("image_brightness",.5f);GamePreferences.Set("text_scale",1);
            BeginGame();Model.NewGame();Model.Perform("tutorial_start");Model.State["pending_event"]=new System.Collections.Generic.Dictionary<string,object>();
            var deferredHouseEvent=D.Clone(ContentById("events","resource_issue"));
            Model.Content["events"]=D.List(D.Get(Model.Content,"events")).Where(e=>D.S(D.Map(e),"type")=="visitor"&&D.S(D.Map(e),"npc")=="lev").ToList();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            Model.State["visitor"]="";Model.State["minute"]=720;Refresh();
            SelectObject("map");if(!CaptureCheck(!modalBody.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("По радио усадьбы передали")),"unheard radio forecast stays hidden"))yield break;
            if(!FeedbackFits("Map"))yield break;yield return FeedbackFrame(dir,"map");ReturnToCorridor();
            SelectObject("generator");if(!FeedbackFits("Generator menu"))yield break;yield return FeedbackFrame(dir,"generator_menu");OpenGeneratorSequence();
            if(!FeedbackFits("Generator diagnosis"))yield break;yield return FeedbackFrame(dir,"generator_diagnosis");
            var s=Model.InteractionSnapshot();ItemInput("diagnose",Payload("fault",Str(s,"fault")));
            if(!FeedbackFits("Generator isolation"))yield break;ItemInput("isolate");yield return PhysicalFetchWrench();ItemInput("tool",Payload("tool","wrench"));
            if(!FeedbackFits("Generator fastening"))yield break;yield return FeedbackFrame(dir,"generator_wrench");
            for(int i=0;i<6;i++){ItemInput("turn",Payload("delta",45d));ItemInput("regrip");}
            if(!FeedbackFits("Generator start"))yield break;yield return FeedbackFrame(dir,"generator_start");
            for(int i=0;i<5;i++)ItemInput("pump");ItemInput("start");FinishItem();
            if(!CaptureCheck(FirstDaysSystem.PowerOn(Model.State),"manual sequence restores power"))yield break;
            ReturnToCorridor();DiagnosticTime(1,1320);Model.State["visitor"]="lev";Refresh();SelectObject("door");yield return new WaitForSecondsRealtime(.4f);
            if(!CaptureCheck(DialogueHasNext&&typingActive,"long visitor introduction types page by page"))yield break;
            if(!CaptureCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("В изоляцию")),"arrival has questions before admission decisions"))yield break;
            yield return FinishFeedbackDialogue();if(!FeedbackFits("Visitor questions"))yield break;yield return FeedbackFrame(dir,"visitor_questions");
            yield return ReachCapturedVisitorQuestion("route");if(!CaptureCheck(CaptureClick(CaptureButton("Door question: route")?.gameObject),"visitor answer uses the actual question control"))yield break;yield return FinishFeedbackDialogue();if(!FeedbackFits("Visitor answer"))yield break;yield return FeedbackFrame(dir,"visitor_answer");
            visitorDecisionPage=true;RenderExterior("door");yield return FinishFeedbackDialogue();if(!FeedbackFits("Visitor decision"))yield break;yield return FeedbackFrame(dir,"visitor_decision");
            GamePreferences.Set("text_scale",1.4f);visitorDecisionPage=false;RenderExterior("door");yield return FinishFeedbackDialogue();if(!FeedbackFits("Enlarged visitor dialogue"))yield break;yield return FeedbackFrame(dir,"visitor_large_text");GamePreferences.Set("text_scale",1);
            yield return ReachCapturedVisitorQuestion("weather");if(!CaptureCheck(CaptureClick(CaptureButton("Door question: weather")?.gameObject),"another visitor question is pointer reachable"))yield break;
            string interruptedAnswer=Str(Model.ExteriorSnapshot("door"),"last_answer");Model.State["pending_event"]=deferredHouseEvent;Refresh();
            if(!CaptureCheck(modalKind=="exterior"&&typingActive&&Str(Model.ExteriorSnapshot("door"),"last_answer")==interruptedAnswer,"house event waits for the unread visitor answer"))yield break;
            yield return FinishFeedbackDialogue();yield return null;
            if(!CaptureCheck(modalKind=="event"&&Str(Map(Get(Model.State,"pending_event")),"id")=="resource_issue","queued house event appears after every answer page is read"))yield break;
            yield return FeedbackFrame(dir,"deferred_house_event");
            ReturnToCorridor();Model.State["visitor"]="";DiagnosticTime(1,1320);
            World.PlacePlayer(new Vector3(0,.06f,-7.5f),90);SelectObject("mirror");yield return new WaitForSecondsRealtime(.2f);
            var probe=modalUI.GetComponent<MirrorProbe>();if(!CaptureCheck(probe!=null&&CaptureNode("Live mirror reflection").GetComponent<RawImage>().texture!=null,"mirror displays the reflected 3D scene"))yield break;
            probe.Test();if(!CaptureCheck(World.GetComponent<PlanarRoomMirror>().Frozen,"inspection delays the actual reflected scene"))yield break;
            float mirrorDeadline=Time.realtimeSinceStartup+4;while(!probe.Settled&&Time.realtimeSinceStartup<mirrorDeadline)yield return null;
            if(!CaptureCheck(probe.Settled&&!World.GetComponent<PlanarRoomMirror>().Frozen,"reflection catches up after the lamp motion"))yield break;
            yield return FeedbackFrame(dir,"mirror");ReturnToCorridor();
            World.PlacePlayer(new Vector3(0,.06f,2.4f),180);yield return FeedbackFrame(dir,"corridor_night");DiagnosticTime(2,1320);yield return FeedbackFrame(dir,"corridor_moon");
            DiagnosticTime(1,720);yield return FeedbackFrame(dir,"corridor_day");
            World.PlacePlayer(new Vector3(0,.06f,-8.86f),-90,-4);yield return FeedbackFrame(dir,"wall_map");
            World.PlacePlayer(new Vector3(.92f,.06f,-7.0f),90);yield return FeedbackFrame(dir,"hall_wall_occlusion");
            Model.State["generator"]=75;Map(Get(Model.State,"resources"))["fuel"]=8;Refresh();World.Basement.SetSwitch(true);yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(World.Basement.Bulb.enabled,"basement object inspection has working light"))yield break;
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);yield return FeedbackFrame(dir,"basement_objects");
            World.PlacePlayer(new Vector3(1.27f,BasementWorld.Floor+.03f,12.30f),-90,5);yield return FeedbackFrame(dir,"basement_wall_occlusion");
            World.PlacePlayer(new Vector3(0,.06f,2.4f),180);
            SelectObject("bedroom");yield return new WaitForSecondsRealtime(1);
            yield return FeedbackFrame(dir,"bedroom_day");DiagnosticTime(1,1320);Model.State["generator"]=0;Refresh();roomStage.SetState(Model.State);
            yield return FeedbackFrame(dir,"bedroom_candles");
            if(!CaptureCheck(roomStage.GetComponentsInChildren<Light>().Any(l=>l.name.Contains("candle")&&l.intensity>.15f),"emergency candles remain on after a generator failure"))yield break;
            Model.State["generator"]=75;Refresh();roomStage.SetState(Model.State);yield return FeedbackFrame(dir,"bedroom_powered");
            ReturnToCorridor();DiagnosticTime(1,720);
            foreach(string room in new[]{"kitchen","infirmary","storage"})
            {SelectObject(room);yield return new WaitForSecondsRealtime(1);yield return FeedbackFrame(dir,room+"_restored");ReturnToCorridor();}
            ReturnToCorridor();Model.State["pending_event"]=new System.Collections.Generic.Dictionary<string,object>();Model.State["visitor"]="";
            var ev=D.Clone(deferredHouseEvent);
            Model.State["pending_event"]=D.Clone(ev);ShowEvent(Map(Get(Model.State,"pending_event")));yield return FinishFeedbackDialogue();
            int choice=0;var options=List(Get(ev,"choices"));for(int i=0;i<options.Count;i++)if(List(Get(Map(options[i]),"requires")).All(key=>Bool(Map(Get(Model.State,"flags")),System.Convert.ToString(key)))){choice=i;break;}
            CloseModal(false);Act("choice",Payload("index",choice));yield return null;
            if(!CaptureCheck(modalKind!="outcome","event decisions do not open a confirmation dialog"))yield break;yield return FeedbackFrame(dir,"event_result");
            Debug.Log("FEEDBACK_PLAYER_OK: staged dialogues, gated decisions, compact map and four repair stages, live delayed mirror, day/night and power-independent candles, inline results");Application.Quit(0);
        }
    }
}
