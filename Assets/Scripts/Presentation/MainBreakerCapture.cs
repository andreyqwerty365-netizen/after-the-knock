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
        string breakerCaptureDirectory;bool breakerCaptureFailed;
        MainBreakerPartInput BreakerInput(string part)=>modalUI?.GetComponentsInChildren<MainBreakerPartInput>().FirstOrDefault(i=>i.name=="Main breaker input: "+part);
        PointerEventData BreakerPointer(MainBreakerPartInput input)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var b=input.HitShape.bounds;
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)
            {
                var p=b.center+input.Eye.transform.right*b.extents.magnitude*(x-4)*.1f+input.Eye.transform.up*b.extents.magnitude*(y-4)*.1f;
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.ScreenPoint(p),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(pointer.position,null))continue;if(!Application.isPlaying)return pointer;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return pointer;
            }
            var ray=input.PointerRay(input.ScreenPoint(b.center));var centerPointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.ScreenPoint(b.center)};var uiHits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(centerPointer,uiHits);
            Debug.Log("MAIN_BREAKER_POINTER_MISS: "+input.name+" bounds="+b+" eye="+input.Eye.transform.position+" valid="+input.IsRaycastLocationValid(centerPointer.position,null)+" UI="+string.Join(",",uiHits.Select(h=>h.gameObject.name))+" surfaces="+string.Join(",",input.Mechanism.Surfaces.Where(s=>s!=null&&s.enabled).Select(s=>s.Raycast(ray,out var hit,3)?s.name+":"+hit.distance.ToString("F3"):"").Where(v=>v.Length>0)));return null;
        }
        bool BreakerPointerMove(string part,float amount)
        {
            var input=BreakerInput(part);if(input==null)return false;var pointer=BreakerPointer(input);if(pointer==null)return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);var start=pointer.position;
            for(int i=1;i<=8;i++){pointer.position=start+input.Direction*amount*Mathf.Max(70,Screen.height*.18f)*i/8;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return true;
        }
        bool BreakerCheck(bool ok,string message)
        {
            if(ok)return true;breakerCaptureFailed=true;
            if(!string.IsNullOrEmpty(breakerCaptureDirectory)){CaptureBasementFrame(Path.Combine(breakerCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(breakerCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State)));}
            return CaptureCheck(false,message);
        }
        IEnumerator BreakerFrame(string name)
        {
            if(modalUI!=null)foreach(var reveal in modalUI.GetComponentsInChildren<PrologueTextReveal>())reveal.Complete();if(modalKind=="intro")UpdateAuthoredPrologue();
            yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(breakerCaptureDirectory,name+".png"));
        }
        IEnumerator CaptureMainBreaker(string dir)
        {
            breakerCaptureDirectory=dir;breakerCaptureFailed=false;Directory.CreateDirectory(dir);
            var routines=new Stack<IEnumerator>();routines.Push(CaptureMainBreakerSteps());
            while(routines.Count>0)
            {
                bool next=false;object current=null;Exception failure=null;
                try{next=routines.Peek().MoveNext();if(next)current=routines.Peek().Current;}catch(Exception error){failure=error;}
                if(failure!=null){BreakerCheck(false,"breaker coroutine: "+failure);yield break;}
                if(!next){routines.Pop();continue;}if(current is IEnumerator child)routines.Push(child);else yield return current;
            }
        }
        IEnumerator CaptureMainBreakerSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080;
            int widthAt=Array.IndexOf(args,"-breakerWidth"),heightAt=Array.IndexOf(args,"-breakerHeight");
            if(widthAt>=0&&widthAt+1<args.Length&&int.TryParse(args[widthAt+1],out var requestedWidth))width=Mathf.Max(640,requestedWidth);
            if(heightAt>=0&&heightAt+1<args.Length&&int.TryParse(args[heightAt+1],out var requestedHeight))height=Mathf.Max(360,requestedHeight);
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.7f);
            Debug.Log("MAIN_BREAKER_CAPTURE_RESOLUTION: "+Screen.width+"x"+Screen.height);
            PrepareAuthoredPrologue();ShowPrologueScene(3);yield return null;
            var box=World.MainBreaker;
            if(!BreakerCheck(Bool(Model.MainBreakerSnapshot(),"enabled")&&box!=null&&BreakerInput("cover")!=null&&prologueArrivalSwitch==null,"fresh arrival uses real enclosure and two drag controls"))yield break;
            if(!BreakerCheck(protagonistVoice!=null&&protagonistVoice.ActiveClipId=="","changed arrival never plays the obsolete generator-start narration"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            yield return BreakerFrame("01_closed");
            var blank=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=Vector2.zero,button=PointerEventData.InputButton.Left};BreakerInput("cover").OnPointerDown(blank);
            if(!BreakerCheck(!BreakerInput("cover").PointerActivated&&!Model.Perform("main_breaker_move",AfterTheKnock.C.Obj("source","main_breaker","part","lever","value",1d)).Ok,"blank screen and covered lever reject gestures without a penalty"))yield break;
            if(!BreakerCheck(BreakerPointerMove("cover",.46f),"actual pointer opens cover partially"))yield break;yield return new WaitForSecondsRealtime(.2f);
            string save=Path.Combine(breakerCaptureDirectory,"isolated-profile","breaker-progress.json");
            if(!BreakerCheck(Model.SaveGame(save),"partial cover saves"))yield break;CloseModal();Model.NewGame();
            if(!BreakerCheck(Model.LoadGame(save)&&Mathf.Abs(Float(Model.MainBreakerSnapshot(),"cover")-.46f)<.01f,"partial cover reloads"))yield break;BeginGame();yield return null;yield return BreakerFrame("02_partial_reload");
            if(!BreakerCheck(BreakerPointerMove("cover",1),"actual pointer continues saved hinge"))yield break;yield return BreakerFrame("03_cover_open");
            if(!BreakerCheck(BreakerPointerMove("lever",.4f)&&!FirstDaysSystem.PowerOn(Model.State),"partial lever follows drag before electrical contact"))yield break;yield return BreakerFrame("04_lever_partial");
            if(!BreakerCheck(BreakerPointerMove("lever",1),"actual pointer raises insulated grip"))yield break;yield return BreakerFrame("05_connected");yield return new WaitForSecondsRealtime(.6f);
            if(!BreakerCheck(ActualGeneratorPower()>.5f&&World.Lighting.GeneratorLightLevel>.5f&&World.Basement.HasPower&&prologueNext.interactable,"full lever illuminates real house and enables entry"))yield break;
            if(!BreakerCheck(BreakerPointerMove("lever",-1)&&!prologueNext.interactable&&Bool(Map(Get(Model.State,"flags")),"generator_started"),"off before entry keeps engine running and asks to reconnect"))yield break;
            if(!BreakerCheck(BreakerPointerMove("lever",1),"lever reconnects before entry"))yield break;foreach(var reveal in modalUI.GetComponentsInChildren<PrologueTextReveal>())reveal.Complete();UpdateAuthoredPrologue();
            if(!BreakerCheck(prologueNext.interactable,"read caption permits entry after reconnection"))yield break;
            if(!BreakerCheck(minute==Int(Model.State,"minute")&&energy==Model.Energy&&stock==Json.Stringify(Map(Get(Model.State,"resources"))),"physical gestures cost no time energy or supplies"))yield break;
            if(!BreakerCheck(BreakerPointerMove("cover",-1),"cover closes with reverse gesture"))yield break;yield return BreakerFrame("06_closed_connected");
            prologueNext.onClick.Invoke();yield return null;
            if(!BreakerCheck(MovementEnabled&&OpeningSystem.NextStep(Model.State)=="vera"&&!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported"),"house exploration starts before water fuel and report"))yield break;
            World.PlacePlayer(new Vector3(0,.06f,-8.95f),0);yield return BreakerFrame("07_house_lit");
            if(!BreakerCheck(Model.Perform("conversation_question",AfterTheKnock.C.Obj("npc","vera","topic","sit")).Ok&&Model.Perform("conversation_question",AfterTheKnock.C.Obj("npc","vera","topic","plan")).Ok,"existing Vera plan starts short inspection"))yield break;
            SelectObject("pump");yield return null;
            if(CisternInspectionSystem.Enabled(Model.State)&&!BreakerCheck(CisternPointerMove(1f)&&CisternPointerObserve(.8f),"existing water inspection uses real cistern lid and visible surface"))yield break;
            if(!BreakerCheck(Bool(Map(Get(Model.State,"flags")),"opening_water_checked")&&FirstDaysSystem.PowerOn(Model.State),"first inspected supply keeps house powered"))yield break;CloseModal();
            SelectObject("generator");yield return null;var fuel=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Choice: Проверить бак генератора");
            if(!BreakerCheck(FuelInspectionSystem.Enabled(Model.State)?FuelPointerMove("cap",1f)&&FuelPointerMove("rod",1f)&&FuelPointerMove("rod",-1f)&&FuelPointerMove("cap",-1f):fuel!=null&&CaptureClick(fuel.gameObject),"fuel inspection completes before generator failure"))yield break;yield return null;CloseModal();
            if(!BreakerCheck(Bool(Map(Get(Model.State,"flags")),"main_breaker_inspection_failed")&&Str(Model.State,"visitor")=="lev"&&!FirstDaysSystem.PowerOn(Model.State)&&Model.Phase()=="Вечер","inspection triggers outage and existing Lev in evening without a timer"))yield break;
            World.PlacePlayer(new Vector3(0,.06f,-8.95f),0);yield return BreakerFrame("08_outage");
            World.FocusPointForCapture("door");SelectObject("door");float approachDeadline=Time.realtimeSinceStartup+5;while(transitioning&&Time.realtimeSinceStartup<approachDeadline)yield return null;
            if(!BreakerCheck(!transitioning&&modalKind=="exterior","visitor approach completes before door dialogue"))yield break;
            yield return FinishFeedbackDialogue();visitorDecisionPage=true;RenderExterior("door");yield return FinishFeedbackDialogue();
            Act("door_admit");float admissionDeadline=Time.realtimeSinceStartup+5;while((transitioning||modalKind!="guide_welcome")&&Time.realtimeSinceStartup<admissionDeadline)yield return null;yield return FinishFeedbackDialogue();
            if(!BreakerCheck(Bool(Map(Get(Model.State,"flags")),"lev_guide_admitted")&&OpeningSystem.NextStep(Model.State)=="repair"&&modalKind=="guide_welcome","existing door admits guide and shows repair advice before preparation"))yield break;yield return BreakerFrame("10_lev_advice");CloseModal();
            SelectObject("main_breaker");yield return null;if(!BreakerCheck(BreakerPointerMove("cover",1)&&BreakerPointerMove("lever",-1)&&BreakerPointerMove("lever",1)&&!FirstDaysSystem.PowerOn(Model.State),"repeated off-on after admitting guide cannot repair failed engine"))yield break;yield return BreakerFrame("09_failed_engine_hint");CloseModal();
            yield return FirstHourRepairGenerator(breakerCaptureDirectory);if(breakerCaptureFailed)yield break;
            if(!BreakerCheck(FirstDaysSystem.PowerOn(Model.State)&&Bool(Map(Get(Model.State,"flags")),"first_night_generator_fixed"),"existing physical toolbox and generator repair restores supply"))yield break;ReturnToCorridor();World.PlacePlayer(new Vector3(0,.06f,-8.95f),0);yield return BreakerFrame("11_repaired");
            World.PlacePlayer(new Vector3(-.25f,.06f,2.9f),7,3);yield return BreakerFrame("13_stair_landing");
            World.FocusPointForCapture("main_breaker");Physics.SyncTransforms();bool hit=Physics.Raycast(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)),out var selected,2.7f);
            if(!BreakerCheck(hit&&selected.collider.GetComponentInParent<ShelterPoint>()?.Id=="main_breaker","walking ray selects mounted metal enclosure"))yield break;
            var position=World.Eye.transform.position;var rotation=World.Eye.transform.rotation;float fov=World.Eye.fieldOfView;SelectObject("main_breaker");yield return null;
            if(!BreakerCheck(BreakerPointerMove("lever",-1)&&!FirstDaysSystem.PowerOn(Model.State)&&Bool(Map(Get(Model.State,"flags")),"generator_started"),"breaker disconnects power without stopping repaired engine"))yield break;yield return BreakerFrame("12_manual_off");
            if(!BreakerCheck(BreakerPointerMove("lever",1)&&FirstDaysSystem.PowerOn(Model.State),"main lever reconnects repaired engine"))yield break;CloseModal();
            if(!BreakerCheck(Vector3.Distance(position,World.Eye.transform.position)<.001f&&Quaternion.Angle(rotation,World.Eye.transform.rotation)<.01f&&Math.Abs(fov-World.Eye.fieldOfView)<.001f&&!mainBreakerInspectionLight.enabled,"closing physical view restores camera and ends inspection light"))yield break;
            if(!BreakerCheck(List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="first_night_generator_failure")==1,"inspection failure recorded only once"))yield break;
            File.WriteAllText(Path.Combine(breakerCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",Directory.GetFiles(breakerCaptureDirectory,"*.png").Length,"isolatedProfile",true,"newFlow",true,"previousPrologueStages","fixture")));
            Debug.Log("MAIN_BREAKER_PLAYER_OK: original cover drag, lever drag, partial save/reload, power lighting, house inspection, early Lev, toolbox/generator repair, manual off-on, camera; isolated profile");Application.Quit();
        }
    }
}
