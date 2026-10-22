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
        string transferCaptureDir;FuelTransferInput heldTransfer;PointerEventData heldTransferPointer;bool transferDragSucceeded;
        FuelTransferInput TransferInput(string part)=>modalUI?.GetComponentsInChildren<FuelTransferInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData TransferPointer(FuelTransferInput input)
        {
            if(input==null)return null;Physics.SyncTransforms();foreach(var control in modalUI.GetComponentsInChildren<FuelTransferInput>())control.UpdateProjection();Canvas.ForceUpdateCanvases();
            if(input.Part.EndsWith("_destination"))
            {
                string part=input.Part.Substring(0,input.Part.Length-12);var point=input.Eye.WorldToScreenPoint(activeFuelTransfer.transform.TransformPoint(activeFuelTransfer.DropPosition(part)));
                var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=point,button=PointerEventData.InputButton.Left};if(!input.IsRaycastLocationValid(data.position,null))return null;
                var results=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,results);return results.Count>0&&results[0].gameObject==input.gameObject?data:null;
            }
            var b=input.HitShape.bounds;
            for(int y=0;y<15;y++)for(int x=0;x<15;x++)
            {
                Vector3 w=b.center+input.Eye.transform.right*b.extents.magnitude*(x-7)*.09f+input.Eye.transform.up*b.extents.magnitude*(y-7)*.09f;
                var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(w),button=PointerEventData.InputButton.Left};if(!input.IsRaycastLocationValid(p.position,null))continue;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return p;
            }
            var center=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(b.center),button=PointerEventData.InputButton.Left};var centerHits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(center,centerHits);
            var graphic=input.GetComponent<UnityEngine.UI.Graphic>();Debug.Log("TRANSFER_POINTER_MISS: "+input.Part+" "+b+" center="+center.position+" screen="+Screen.width+"x"+Screen.height+" hits="+string.Join(",",centerHits.Take(4).Select(h=>h.gameObject.name))+" depth="+graphic.depth+" culled="+graphic.canvasRenderer.cull+" rect="+((RectTransform)input.transform).rect+" registered="+UnityEngine.UI.GraphicRegistry.GetGraphicsForCanvas(graphic.canvas).Count);return null;
        }
        bool TransferPointerClick(string part)
        {
            var input=TransferInput(part);var p=TransferPointer(input);if(p==null)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);return true;
        }
        bool TransferPointerRadial(string part)
        {
            var input=TransferInput(part);var p=TransferPointer(input);if(p==null)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=p.position-center;if(radial.sqrMagnitude<.01f)radial=Vector2.right;
            for(int i=1;i<=24;i++){p.position=center+radial.normalized*(radial.magnitude+i*5);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);return true;
        }
        bool TransferPointerDrop(string part,bool wrong=false)
        {
            var input=TransferInput(part);var p=TransferPointer(input);if(p==null)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            Vector2 origin=p.position;Vector2 destination=World.Eye.WorldToScreenPoint(activeFuelTransfer.transform.TransformPoint(activeFuelTransfer.DropPosition(part)));
            if(wrong)destination=new Vector2(12,Screen.height-12);
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=24;i++){p.position=Vector2.Lerp(origin,destination,i/24f);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);if(!Application.isPlaying)activeFuelTransfer.Apply(Model.FuelTransferSnapshot(),true);return true;
        }
        bool TransferHeldAboveCanister(string part)
        {
            var frame=activeFuelTransfer.transform;float bottom=float.MaxValue,top=float.MinValue;
            foreach(var mesh in activeFuelTransfer.Part(part).GetComponentsInChildren<MeshFilter>())
            {
                if(mesh.name.StartsWith("Object contour"))continue;var matrix=frame.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                foreach(var vertex in mesh.sharedMesh.vertices)bottom=Mathf.Min(bottom,matrix.MultiplyPoint3x4(vertex).y);
            }
            foreach(var mesh in activeFuelTransfer.Part("tilt").parent.GetComponentsInChildren<MeshFilter>())
            {
                if(mesh.name.StartsWith("Object contour"))continue;var matrix=frame.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                foreach(var vertex in mesh.sharedMesh.vertices)top=Mathf.Max(top,matrix.MultiplyPoint3x4(vertex).y);
            }
            return TransferCheck(bottom>top+.003f,part+" actual carried mesh must clear canister: min="+bottom+" canister max="+top);
        }
        IEnumerator TransferPointerDragFrames(string part,bool capture=false)
        {
            transferDragSucceeded=false;var input=TransferInput(part);if(input==null){TransferCheck(false,"missing direct-drag control "+part);yield break;}
            Physics.SyncTransforms();foreach(var control in modalUI.GetComponentsInChildren<FuelTransferInput>())control.UpdateProjection();Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=World.Eye.WorldToScreenPoint(input.HitShape.bounds.center),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(!TransferCheck(input.IsRaycastLocationValid(pointer.position,null)&&hits.Count>0&&hits[0].gameObject==input.gameObject,"centred actual "+part+" accepts direct pickup"))yield break;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!TransferCheck(input.PointerActivated,"direct centred pickup begins "+part))yield break;yield return TransferSettle();
            if(!TransferHeldAboveCanister(part))yield break;Vector2 origin=pointer.position,destination=World.Eye.WorldToScreenPoint(activeFuelTransfer.transform.TransformPoint(activeFuelTransfer.DropPosition(part)));
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=24;i++)
            {
                pointer.position=Vector2.Lerp(origin,destination,i/24f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);yield return new WaitForSecondsRealtime(.03f);
                if(!TransferHeldAboveCanister(part))yield break;
            }
            yield return TransferSettle();Physics.SyncTransforms();Vector2 actual=World.Eye.WorldToScreenPoint(input.HitShape.bounds.center);float error=Vector2.Distance(actual,pointer.position);
            if(!TransferCheck(error<=16,part+" should follow centred pointer after real drag frames: distance="+error+" object="+actual+" pointer="+pointer.position))yield break;
            Debug.Log("FUEL_TRANSFER_DRAG_TRACKING: "+part+" pointerError="+error+" screen="+Screen.width+"x"+Screen.height);
            if(capture)CaptureBasementFrame(Path.Combine(transferCaptureDir,"04_direct_filter_drag.png"));
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);yield return TransferSettle();transferDragSucceeded=true;
        }
        bool TransferUncovered(Bounds bounds,string part)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){var p=World.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)return TransferCheck(false,part+" behind camera");min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            var panel=modalUI.transform.Find("Fuel transfer instructions") as RectTransform;if(panel==null)return TransferCheck(false,"fuel instructions panel missing");var corners=new Vector3[4];panel.GetWorldCorners(corners);
            Vector2 a=RectTransformUtility.WorldToScreenPoint(null,corners[0]),b=RectTransformUtility.WorldToScreenPoint(null,corners[2]);var rect=Rect.MinMaxRect(min.x,min.y,max.x,max.y);var sidebar=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
            return TransferCheck(rect.xMin>=0&&rect.yMin>=0&&rect.xMax<=Screen.width&&rect.yMax<=Screen.height&&!rect.Overlaps(sidebar),part+" must be wholly on screen outside instructions: object="+rect+" panel="+sidebar);
        }
        bool TransferVisible(string part)
        {
            var input=TransferInput(part);if(!TransferCheck(input!=null&&TransferPointer(input)!=null,"reachable actual "+part))return false;
            var guide=part.EndsWith("_destination")?activeFuelTransfer.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Fuel placement guide / click here"):null;
            return TransferCheck(!part.EndsWith("_destination")||guide!=null,"visible placement guide for "+part)&&TransferUncovered(guide!=null?guide.bounds:input.HitShape.bounds,part);
        }
        bool TransferPointerMove(string part,float amount)=>TransferPointerMove(part,amount,false);
        bool TransferPointerMove(string part,float amount,bool keep)
        {
            var input=TransferInput(part);var p=TransferPointer(input);if(p==null)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.beginDragHandler);
            if(part!="tilt"&&part!="cap")throw new InvalidOperationException("Filter uses physical pickup/drop");Vector2 origin=p.position;
            Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
            if(part=="cap"){p.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);}
            for(int i=1;i<=72;i++)
            {
                float a=angle+amount*Mathf.PI*2*i/72;
                p.position=part=="cap"?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius:origin+Vector2.right*amount*Mathf.Max(80,Screen.height*.20f)*i/72;
                ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);
            }
            if(keep){heldTransfer=input;heldTransferPointer=p;}else{ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);}return true;
        }
        void TransferRelease(){if(heldTransfer!=null){ExecuteEvents.Execute(heldTransfer.gameObject,heldTransferPointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(heldTransfer.gameObject,heldTransferPointer,ExecuteEvents.pointerUpHandler);}heldTransfer=null;heldTransferPointer=null;}
        bool TransferCheck(bool ok,string message)
        {
            if(ok)return true;Debug.LogError("FUEL_TRANSFER_FAILED: "+message);CaptureBasementFrame(Path.Combine(transferCaptureDir,"failure.png"));File.WriteAllText(Path.Combine(transferCaptureDir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));Application.Quit(1);return false;
        }
        IEnumerator TransferSettle(){float end=Time.realtimeSinceStartup+4;while(activeFuelTransfer!=null&&!activeFuelTransfer.IsSettled&&Time.realtimeSinceStartup<end)yield return null;yield return new WaitForSecondsRealtime(.12f);}
        IEnumerator TransferFrame(string name){yield return TransferSettle();CaptureBasementFrame(Path.Combine(transferCaptureDir,name+".png"));}
        IEnumerator CaptureFuelTransfer(string dir)
        {
            transferCaptureDir=dir;Directory.CreateDirectory(dir);var stack=new Stack<IEnumerator>();stack.Push(CaptureFuelTransferSteps());
            while(stack.Count>0){bool more=false;object value=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){TransferCheck(false,error.ToString());yield break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator CaptureFuelTransferSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-fuelCaptureWidth"),hi=Array.IndexOf(args,"-fuelCaptureHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int requestedWidth))width=Mathf.Clamp(requestedWidth,640,3840);if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int requestedHeight))height=Mathf.Clamp(requestedHeight,480,2160);
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>();Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);Model.Content["events"]=new List<object>();
            BeginGame();ReturnToCorridor();currentRoomId="basement";var job=Model.DayJobs().First(j=>Float(Map(Get(j,"reward")),"fuel")>0);string id=Str(job,"id");OpenSupplyWorkDetail(id,"basement");yield return TransferFrame("01_closed");
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stocks=Json.Stringify(Map(Get(Model.State,"resources")));
            if(!TransferVisible("cap")||!TransferVisible("filter")||!TransferCheck(!TransferPointerMove("tilt",.55f),"sealed body blocks tilt"))yield break;
            if(!TransferCheck(TransferPointerClick("cap"),"sealed cap accepts pointer press"))yield break;yield return TransferSettle();
            if(!TransferCheck(activeFuelTransfer.CarriedPart.Length==0&&Float(Model.FuelTransferSnapshot(),"cap")==0,"cap tap leaves sealed thread state unchanged"))yield break;
            if(!TransferCheck(TransferPointerMove("cap",1),"circular unscrewing frees cap"))yield break;yield return TransferSettle();
            if(!TransferCheck(activeFuelTransfer.CarriedPart=="cap"&&Mathf.Abs(Float(Model.FuelTransferSnapshot(),"cap")-FuelTransferMechanism.CapThreadTravel)<.001f&&!TransferPointerMove("tilt",.55f),"unscrewed carried cap retains thread state and blocks pouring"))yield break;
            if(!TransferVisible("cap")||!TransferVisible("cap_destination"))yield break;CaptureBasementFrame(Path.Combine(transferCaptureDir,"02_cap_in_hand.png"));
            var carried=activeFuelTransfer.Part("cap");var carryPose=carried.localToWorldMatrix;string carryState=Json.Stringify(Model.State);OpenTesterFeedback();yield return new WaitForSecondsRealtime(.25f);
            if(!TransferCheck(TesterFeedbackActive&&carried.localToWorldMatrix==carryPose&&Json.Stringify(Model.State)==carryState,"F2 freezes carried cap and leaves saved state unchanged"))yield break;CloseTesterFeedback();yield return null;
            string carrySave=Path.Combine(transferCaptureDir,"isolated-profile","carried-cap.json");if(!TransferCheck(Model.SaveGame(carrySave),"pickup state saves without falsely detaching cap"))yield break;CloseModal();Destroy(fuelTransfer.gameObject);yield return null;
            if(!TransferCheck(Model.LoadGame(carrySave),"held-cap save reloads"))yield break;Model.Content["events"]=new List<object>();currentRoomId="basement";OpenSupplyWorkDetail(id,"basement");yield return TransferSettle();
            if(!TransferCheck(activeFuelTransfer.CarriedPart.Length==0&&Mathf.Abs(Float(Model.FuelTransferSnapshot(),"cap")-FuelTransferMechanism.CapThreadTravel)<.001f&&TransferPointerClick("cap"),"fresh mechanism restores unscrewed cap and permits pickup"))yield break;yield return TransferSettle();
            if(!TransferCheck(TransferPointerClick("cap_destination"),"ordinary table click parks cap"))yield break;yield return TransferSettle();
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"cap")==1&&activeFuelTransfer.CarriedPart.Length==0,"unscrewed cap parks fully"))yield break;
            if(!TransferCheck(TransferPointerClick("cap"),"parked cap can be taken back"))yield break;yield return TransferSettle();if(!TransferVisible("cap_destination"))yield break;
            if(!TransferCheck(TransferPointerClick("cap_destination"),"nozzle destination seats cap for circular tightening"))yield break;yield return TransferSettle();
            if(!TransferCheck(Mathf.Abs(Float(Model.FuelTransferSnapshot(),"cap")-FuelTransferMechanism.CapThreadTravel)<.001f&&TransferPointerMove("cap",-1),"nozzle placement still requires circular tightening"))yield break;yield return TransferSettle();
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"cap")==0&&TransferPointerMove("cap",1),"sealed cap requires a new unscrewing orbit"))yield break;yield return TransferSettle();
            if(!TransferCheck(TransferPointerClick("cap"),"loose held cap can return to unscrewed thread pose"))yield break;yield return TransferSettle();
            if(!TransferCheck(TransferPointerClick("cap"),"unscrewed cap can be picked up again for dragging"))yield break;yield return TransferSettle();yield return TransferPointerDragFrames("cap");if(!transferDragSucceeded)yield break;
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"cap")==1&&TransferPointerClick("filter"),"ordinary filter click picks up cloth"))yield break;yield return TransferSettle();
            if(!TransferVisible("filter")||!TransferVisible("filter_destination"))yield break;CaptureBasementFrame(Path.Combine(transferCaptureDir,"03_filter_in_hand.png"));
            if(!TransferCheck(TransferPointerClick("filter_destination"),"ordinary funnel click seats filter"))yield break;yield return TransferSettle();
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"filter")==1,"filter clicks seat cloth before direct drag"))yield break;yield return TransferPointerDragFrames("filter");if(!transferDragSucceeded)yield break;
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"filter")==0&&TransferPointerDrop("filter",true),"wrong filter drop is accepted safely"))yield break;yield return TransferSettle();
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"filter")==0&&activeFuelTransfer.CarriedPart.Length==0,"wrong filter drop returns cloth to table"))yield break;yield return TransferPointerDragFrames("filter",true);if(!transferDragSucceeded)yield break;yield return TransferFrame("02_filter_ready");
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"filter")==1,"filter seating commits full endpoint"))yield break;
            if(!TransferCheck(TransferPointerMove("tilt",.95f,true),"real canister handle can be tilted"))yield break;yield return TransferSettle();float before=Float(Model.FuelTransferSnapshot(),"progress");yield return new WaitForSecondsRealtime(.35f);
            if(!TransferCheck(activeFuelTransfer.ActualTilt>.8f&&Mathf.Abs(Float(Model.FuelTransferSnapshot(),"progress")-before)<.0001f,"overtilt stops pouring without stock loss"))yield break;CaptureBasementFrame(Path.Combine(transferCaptureDir,"03_overtilt.png"));TransferRelease();
            if(!TransferCheck(TransferPointerMove("tilt",-.40f,true),"return to moderate pouring angle"))yield break;yield return new WaitForSecondsRealtime(.85f);
            var body=activeFuelTransfer.Part("tilt");var frozen=body.localToWorldMatrix;string paused=Json.Stringify(Model.State);var source=modalUI;OpenTesterFeedback();yield return new WaitForSecondsRealtime(.25f);
            if(!TransferCheck(TesterFeedbackActive&&ReferenceEquals(source,modalUI)&&body.localToWorldMatrix==frozen&&Json.Stringify(Model.State)==paused,"F2 freezes same moving canister, jet and progress"))yield break;CloseTesterFeedback();TransferRelease();yield return TransferSettle();
            before=Float(Model.FuelTransferSnapshot(),"progress");yield return new WaitForSecondsRealtime(.25f);if(!TransferCheck(before>0&&before<1&&Float(Model.FuelTransferSnapshot(),"progress")==before,"release stops flow and retains partial batch"))yield break;
            string save=Path.Combine(transferCaptureDir,"isolated-profile","fuel-transfer.json");if(!TransferCheck(Model.SaveGame(save),"partial batch saves"))yield break;CloseModal();Destroy(fuelTransfer.gameObject);yield return null;
            if(!TransferCheck(Model.LoadGame(save),"partial batch reloads"))yield break;Model.Content["events"]=new List<object>();currentRoomId="basement";OpenSupplyWorkDetail(id,"basement");yield return TransferFrame("04_partial_reload");
            if(!TransferCheck(Mathf.Abs(Float(Model.FuelTransferSnapshot(),"progress")-before)<.0001f&&TransferPointerMove("tilt",0,true),"fresh rig resumes actual saved tilt and batch"))yield break;
            float end=Time.realtimeSinceStartup+12;float visualTarget=Mathf.Min(.90f,before+.12f);while(Float(Model.FuelTransferSnapshot(),"progress")<visualTarget&&Time.realtimeSinceStartup<end)yield return null;
            var stream=activeFuelTransfer.GetComponentInChildren<LineRenderer>();if(!TransferCheck(stream!=null&&stream.enabled&&activeFuelTransfer.CanFlow&&Vector3.Distance(stream.transform.TransformPoint(stream.GetPosition(stream.positionCount-1)),activeFuelTransfer.Part("filter").position+activeFuelTransfer.transform.up*.0011f)<.0002f,"visible stream terminates precisely above seated filter"))yield break;CaptureBasementFrame(Path.Combine(transferCaptureDir,"05_pouring_to_mark.png"));
            while(Float(Model.FuelTransferSnapshot(),"progress")<1&&Time.realtimeSinceStartup<end)yield return null;TransferRelease();
            if(!TransferCheck(Float(Model.FuelTransferSnapshot(),"progress")==1&&TransferPointerMove("tilt",-1),"fill reaches mark, body returns upright"))yield break;yield return TransferSettle();
            if(!TransferCheck(TransferPointerClick("cap"),"parked cap lifts after upright return"))yield break;yield return TransferSettle();
            if(!TransferVisible("cap_destination")||!TransferCheck(TransferPointerClick("cap_destination"),"nozzle click seats cap after upright return"))yield break;yield return TransferSettle();
            if(!TransferCheck(TransferPointerMove("cap",-1),"clockwise orbit seals returned cap"))yield break;yield return TransferFrame("06_ready");
            if(!TransferCheck(Bool(Model.FuelTransferSnapshot(),"ready")&&activeFuelTransfer.CheckClearances()&&Int(Model.State,"minute")==minute&&energy==Model.Energy&&stocks==Json.Stringify(Map(Get(Model.State,"resources"))),"sampled swept geometry and accurate jet; preparation has no game costs"))yield break;
            string readySave=Path.Combine(transferCaptureDir,"isolated-profile","ready-baseline.json");if(!TransferCheck(Model.SaveGame(readySave),"ready state saves for original job parity"))yield break;
            var baseline=new GameModel(D.Clone(Model.Content),Path.Combine(transferCaptureDir,"isolated-profile","original-job"));baseline.NewGame();if(!TransferCheck(baseline.LoadGame(readySave),"original job baseline loads"))yield break;D.Map(D.Get(baseline.State,"flags"))["fuel_transfer_flow"]=false;baseline.Content["events"]=new List<object>();
            if(!TransferCheck(baseline.Perform("day_job",AfterTheKnock.C.Obj("id",id)).Ok,"original job baseline completes"))yield break;string expectedStocks=Json.Stringify(D.Map(D.Get(baseline.State,"resources")));FinishFuelTransfer();yield return null;
            if(!TransferCheck(Bool(Model.FuelTransferSnapshot(),"done")&&Json.Stringify(Map(Get(Model.State,"resources")))==expectedStocks&&!Model.DayJobs().Any(j=>Str(j,"id")==id),"explicit finish applies exact original resources including hourly fuel burn once"))yield break;
            CaptureBasementFrame(Path.Combine(transferCaptureDir,"07_completed.png"));File.WriteAllText(Path.Combine(transferCaptureDir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",10,"isolatedProfile",true)));Debug.Log("FUEL_TRANSFER_PLAYER_OK: cap orbits, cap/table and filter/funnel placement, real-frame direct drags and pointer tracking, measured carried mesh clearance, wrong-drop return, visible carried items and destinations, F2 carry/pour, fresh partial reload, sealed finish and original reward once");Application.Quit();
        }
    }
}
