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
        string storyRatsDirectory;bool storyRatsFailed;int storyRatsFrames;
        bool StoryRatsCheck(bool ok,string message)
        {
            if(ok)return true;if(storyRatsFailed)return false;storyRatsFailed=true;
            File.WriteAllText(Path.Combine(storyRatsDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"rats",Model.RatsSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyRatsDirectory,"failure.png"));Debug.LogError("STORY_RATS_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryRatsSave(string name)=>Path.Combine(storyRatsDirectory,"isolated-profile",name+".json");
        bool StoryRatsClick(string name)
        {var b=CaptureButton(name);return StoryRatsCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"real pointer reaches "+name);}
        bool StoryRatsBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);var r=Model.Perform(action,p);return StoryRatsCheck(!r.Ok&&before==Json.Stringify(Model.State),"unprepared action rejects without mutation: "+action);}
        IEnumerator StoryRatsGuides()
        {for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryRatsCheck(b!=null&&CaptureClick(b.gameObject),"actual item guide acknowledgement"))yield break;yield return null;}}
        IEnumerator StoryRatsFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story rats ",StringComparison.Ordinal)).ToArray())
            {var c=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(c);if(!StoryRatsCheck(c.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"rat observation control fits actual viewport: "+b.name))yield break;}
            string path=Path.Combine(storyRatsDirectory,name+".png");CaptureBasementFrame(path);var frame=new Texture2D(2,2);bool ok=frame.LoadImage(File.ReadAllBytes(path))&&frame.width==Screen.width&&frame.height==Screen.height;Destroy(frame);
            if(StoryRatsCheck(ok,"fresh Player frame "+name)){storyRatsFrames++;Debug.Log("STORY_RATS_FRAME_OK: "+name);}
        }
        IEnumerator StoryRatsPoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("rats");yield return new WaitForSecondsRealtime(.15f);
            // Re-aim at the small floor-level mark after the standing controller settles.
            var target=World.Points["rats"].GetComponent<Collider>();World.Eye.transform.LookAt(target.bounds.center);Physics.SyncTransforms();var ray=World.Eye.ViewportPointToRay(new Vector3(.5f,.5f));var point=World.PickPoint(ray);
            if(Physics.Raycast(ray,out var hit,2.7f,~((1<<RoomStage.StageLayer)|(1<<28)),QueryTriggerInteraction.Ignore))Debug.Log("STORY_RATS_RAY: "+hit.collider.name+" / "+(point==null?"none":point.Id)+" distance="+hit.distance);
            if(!StoryRatsCheck(point!=null&&point.Id=="rats","actual hallway ray reaches physical traces"))yield break;SelectObject(point.Id);yield return null;yield return StoryRatsGuides();
            StoryRatsCheck(modalKind=="story_rats","physical traces open the new observation");
        }
        bool StoryRatsRoomPointer(string label)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var input=GetComponentsInChildren<RoomObjectInput>().SingleOrDefault(i=>i.name=="Room artwork");var target=roomStage?.ObjectTarget(label);
            if(!StoryRatsCheck(input!=null&&target!=null,"room has actual artwork and visible trace target"))return false;
            var rect=input.GetComponent<RectTransform>();var bounds=target.Bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;var candidates=new List<Vector2>();
            for(int corner=0;corner<8;corner++){var p=bounds.center+Vector3.Scale(bounds.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));var uv=roomStage.Eye.WorldToViewportPoint(p);if(uv.z<=0)continue;min=Vector2.Min(min,uv);max=Vector2.Max(max,uv);candidates.Add(uv);}
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);for(int y=0;y<=24;y++)for(int x=0;x<=24;x++)candidates.Add(new Vector2(Mathf.Lerp(min.x,max.x,x/24f),Mathf.Lerp(min.y,max.y,y/24f)));
            foreach(var uv in candidates)
            {
                if(uv.x<0||uv.x>1||uv.y<0||uv.y>1)continue;var world=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,world),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
                if(input.Pick(pointer.position)!=target||hits.Count==0||hits[0].gameObject!=input.gameObject)continue;
                Debug.Log("STORY_RATS_ROOM_POINTER_OK: "+label+" / "+target.name);return StoryRatsCheck(ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler),"actual room pointer selects trace mesh");
            }
            return StoryRatsCheck(false,"real trace target is not exposed to room pointer");
        }
        IEnumerator StoryRatsObserve()
        {
            yield return StoryRatsPoint();if(storyRatsFailed)yield break;
            foreach(string area in new[]{"lower","upper"}){if(!StoryRatsClick("Story rats check: "+area))yield break;yield return null;}
            if(!StoryRatsClick("Story rats observe"))yield break;yield return null;
            StoryRatsCheck(Bool(Model.RatsSnapshot(),"fresh"),"explicit paid observation produces fresh evidence");
        }
        IEnumerator StoryRatsWindowCompare()
        {
            if(!StoryRatsClick("Story rats window"))yield break;yield return null;yield return StoryRatsGuides();yield return new WaitForSecondsRealtime(.4f);
            var inspect=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Осмотреть двор",StringComparison.Ordinal));if(!StoryRatsCheck(inspect!=null&&CaptureClick(inspect.gameObject),"actual exterior action supplies fresh window evidence"))yield break;yield return null;
            yield return StoryRatsPoint();if(!StoryRatsClick("Story rats compare"))yield break;yield return null;StoryRatsCheck(Bool(Model.RatsSnapshot(),"ready"),"explicit comparison makes route observation ready");
        }
        GameModel StoryRatsControl(string save,string name)
        {var m=new GameModel(Model.Content,Path.Combine(storyRatsDirectory,"isolated-profile","control-"+name));m.NewGame();if(!StoryRatsCheck(m.LoadGame(save),"legacy control loads "+name))return null;Map(Get(m.State,"flags"))["story_rats_flow"]=false;return m;}
        IEnumerator CaptureStoryRats(string directory)
        {
            storyRatsDirectory=directory;storyRatsFailed=false;storyRatsFrames=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryRatsSteps());
            while(stack.Count>0&&!storyRatsFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryRatsCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryRatsSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyRatsWidth"),hi=Array.IndexOf(args,"-storyRatsHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryRatsCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated profiles required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Radio(Model);Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);var f=Map(Get(Model.State,"flags"));f["story_rats_flow"]=true;EventSystem.Weather(Model.State,Model.Content);BeginGame();
            yield return StoryRatsPoint();if(!StoryRatsCheck(!Bool(Model.RatsSnapshot(),"has_observation"),"hallway entry does not leak actual animal description"))yield break;yield return StoryRatsFrame("rats_hall_entry");
            CloseModal();OpenRoom("storage");yield return new WaitForSecondsRealtime(.2f);if(!StoryRatsRoomPointer("Следы"))yield break;yield return null;if(!StoryRatsCheck(modalKind=="story_rats","room trace hotspot uses same observation"))yield break;yield return StoryRatsFrame("rats_room_entry");
            CloseModal();OpenStorage();yield return null;yield return StoryRatsGuides();if(!StoryRatsClick("Choice: Проверить следы у шкафа"))yield break;yield return null;yield return StoryRatsFrame("rats_storage_entry");
            string free=StoryAlarmEconomy(Model);if(!StoryRatsBlocked("rats")||!StoryRatsClick("Story rats check: lower"))yield break;yield return null;
            if(!StoryRatsCheck(Bool(Model.RatsSnapshot(),"lower")&&!Bool(Model.RatsSnapshot(),"upper")&&!Bool(Model.RatsSnapshot(),"has_observation")&&StoryAlarmEconomy(Model)==free,"first position preparation is free and reveals no completed observation"))yield break;yield return StoryRatsFrame("rats_partial");
            CloseModal();string partial=StoryRatsSave("rats-partial");if(!StoryRatsCheck(Model.SaveGame(partial)&&Model.LoadGame(partial),"partial preparations roundtrip real save/load"))yield break;yield return StoryRatsPoint();if(!StoryRatsCheck(Bool(Model.RatsSnapshot(),"lower")&&!Bool(Model.RatsSnapshot(),"upper"),"partial lower position restores"))yield break;yield return StoryRatsFrame("rats_partial_reloaded");
            if(!StoryRatsClick("Story rats check: upper"))yield break;yield return null;CloseModal();string prepared=StoryRatsSave("rats-prepared");if(!StoryRatsCheck(Model.SaveGame(prepared),"fully prepared price boundary saves"))yield break;var control=StoryRatsControl(prepared,"observation");if(control==null||!StoryRatsCheck(control.Perform("rats").Ok,"ordinary original observation control commits"))yield break;
            yield return StoryRatsPoint();int start=Int(Model.State,"minute");if(!StoryRatsClick("Story rats observe"))yield break;yield return null;
            if(!StoryRatsCheck(Int(Model.State,"minute")==start+45&&Bool(Model.RatsSnapshot(),"fresh")&&Str(Model.RatsSnapshot(),"text")==Str(Map(Get(Model.State,"weather")),"rats")&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(control),"actual forty-five-minute observation preserves original full economy and returns current weather evidence"))yield break;yield return StoryRatsFrame("rats_observed");
            // The authored day-three boundary is a fixture; choices and both preparations remain real UI actions.
            CloseModal();MainlinePresentationFixture.Host(Model,"host_first");Map(Get(Model.State,"mainline_state"))["stage"]="delayed_departure";f=Map(Get(Model.State,"flags"));f["story_rats_flow"]=true;f["story_temperature_flow"]=false;f["mainline_host_waiting"]=false;f["mainline_host_deferred"]=false;Model.State["minute"]=1230;Model.State["mainline_work_state"]=AfterTheKnock.C.Obj();EventSystem.Weather(Model.State,Model.Content);
            yield return StoryRatsMap();var choices=List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).ToArray();if(!StoryRatsCheck(choices.SequenceEqual(new[]{"delay_for_house","delay_without_confession"}),"both original route choices remain"))yield break;
            foreach(string choice in choices)if(!StoryRatsBlocked("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",choice,"room","map")))yield break;
            if(!StoryRatsClick("Mainline action: delayed_departure:delay_without_confession"))yield break;yield return null;yield return StoryRatsFrame("rats_route_guide");
            yield return StoryRatsObserve();if(storyRatsFailed)yield break;if(!StoryRatsBlocked("story_rats_compare",AfterTheKnock.C.Obj("source","rats")))yield break;yield return StoryRatsWindowCompare();if(storyRatsFailed)yield break;yield return StoryRatsFrame("rats_route_ready");
            CloseModal();string routeReady=StoryRatsSave("rats-route-ready");if(!StoryRatsCheck(Model.SaveGame(routeReady),"same prepared route decision saves"))yield break;
            foreach(string choice in choices)
            {
                CloseModal();if(!StoryRatsCheck(Model.LoadGame(routeReady),"restore route choice "+choice))yield break;var old=StoryRatsControl(routeReady,choice);if(old==null||!StoryRatsCheck(old.Perform("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",choice,"room","map")).Ok,"legacy route branch commits"))yield break;
                yield return StoryRatsMap();if(!StoryRatsClick("Mainline action: delayed_departure:"+choice))yield break;yield return DrivePhysicalMainlineCapture();yield return null;
                var actualFlags=Map(Get(Model.State,"flags"));var oldFlags=Map(Get(old.State,"flags"));if(!StoryRatsCheck(StoryAlarmEconomy(Model)==StoryAlarmEconomy(old)&&new[]{"mainline_departure_delayed","mainline_hero_self_preservation","mainline_route_rehearsed"}.All(k=>Bool(actualFlags,k)==Bool(oldFlags,k)),"actual route branch retains original economy and choice consequences"))yield break;
                if(!StoryRatsCheck(Model.SaveGame(StoryRatsSave("rats-branch-"+choice)),"actual route branch saves"))yield break;yield return StoryRatsFrame(choice=="delay_for_house"?"rats_original_stay":"rats_original_go");
            }
            CloseModal();if(!StoryRatsCheck(Model.LoadGame(prepared),"stock checkpoint starts before either alternative branch"))yield break;Map(Get(Model.State,"flags"))["story_rats_flow"]=false;MainlinePresentationFixture.Work(Model,"pavel_useful");f=Map(Get(Model.State,"flags"));f["story_rats_flow"]=true;f["mainline_host_waiting"]=false;f["mainline_host_deferred"]=false;Model.State["mainline_work_state"]=AfterTheKnock.C.Obj();EventSystem.Weather(Model.State,Model.Content);
            yield return StoryRatsObserve();if(storyRatsFailed)yield break;CloseModal();string stocksReady=StoryRatsSave("rats-stocks-ready");if(!StoryRatsCheck(Model.SaveGame(stocksReady),"fresh stock observation saves"))yield break;var stockControl=StoryRatsControl(stocksReady,"stocks");if(stockControl==null)yield break;
            var stockAction=AfterTheKnock.C.Obj("stage","pavel_useful","action","put_pavel_on_accounts","room","storage");if(!StoryRatsCheck(stockControl.Perform("mainline_work_begin",stockAction).Ok,"original stock work begins"))yield break;
            foreach(string piece in MainlineWorkSystem.Pieces("pavel_useful","inventory"))if(!StoryRatsCheck(stockControl.Perform("mainline_work_input",AfterTheKnock.C.Obj("stage","pavel_useful","action","put_pavel_on_accounts","input",piece,"value",1d)).Ok,"legacy stock piece prepares"))yield break;
            if(!StoryRatsCheck(stockControl.Perform("mainline_action",stockAction).Ok,"original fifteen-minute stock action commits"))yield break;
            OpenRoom("storage");OpenMainlinePoint("storage");yield return null;yield return StoryRatsFrame("rats_stocks_ready");if(!StoryRatsClick("Mainline action: pavel_useful:put_pavel_on_accounts"))yield break;yield return DrivePhysicalMainlineCapture();yield return null;
            if(!StoryRatsCheck(StoryAlarmEconomy(Model)==StoryAlarmEconomy(stockControl)&&Bool(Map(Get(Model.State,"flags")),"mainline_pavel_useful")&&Bool(Map(Get(Model.State,"flags")),"mainline_pavel_numbered_notebook"),"physical stock work retains original fifteen minutes, two food and two water"))yield break;yield return StoryRatsFrame("rats_stocks_result");
            CloseModal();if(!StoryRatsCheck(Model.LoadGame(routeReady),"reload historical observation for later weather"))yield break;string history=Str(Model.RatsSnapshot(),"text");Model.State["day"]=5;Model.State["minute"]=1200;EventSystem.Weather(Model.State,Model.Content);yield return StoryRatsPoint();if(!StoryRatsCheck(!Bool(Model.RatsSnapshot(),"fresh")&&Str(Model.RatsSnapshot(),"text")==history,"later storm retains labelled old evidence without fresh animal description"))yield break;yield return StoryRatsFrame("rats_stale_history");
            CloseModal();if(!StoryRatsCheck(Model.LoadGame(prepared),"reload ordinary legacy checkpoint"))yield break;Map(Get(Model.State,"flags"))["story_rats_flow"]=false;ReturnToCorridor();World.FocusPointForCapture("rats");SelectObject("rats");yield return null;if(!StoryRatsCheck(modalKind=="object"&&CaptureButton("Choice: Проверить следы")!=null&&CaptureButton("Choice: Пойти в кладовую")!=null,"ordinary legacy observation and storage choices remain"))yield break;yield return StoryRatsFrame("rats_legacy");
            File.WriteAllText(Path.Combine(storyRatsDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyRatsFrames,"width",Screen.width,"height",Screen.height,"actualEntrypoints",3,"isolatedProfile",true,"partialReloads",1,"originalAlternatives",2,"legacyEquivalent",true,"stocksEquivalent",true,"weatherStaleness",true,"legacyOrdinary",true,"noAutoCommit",true)));
            Debug.Log("STORY_RATS_PLAYER_OK: hallway ray, room target and stock button; partial free preparation reload; original paid observation; actual window comparison; both route choices; original stock inventory; stale evidence and legacy choices");Application.Quit();
        }
        IEnumerator StoryRatsMap()
        {CloseModal();ReturnToCorridor();World.FocusPointForCapture("map");yield return new WaitForSecondsRealtime(.15f);SelectObject("map");yield return null;StoryRatsCheck(modalKind=="mainline","actual map exposes original route options");}
    }
}
