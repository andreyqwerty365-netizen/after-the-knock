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
        string medicineCaptureDirectory;
        bool medicineQaFailed;
        MedicineCabinetInput medicineQaHeld;
        PointerEventData medicineQaPointer;
        bool medicineQaDragging;
        MedicineCabinetInput MedicineInput(string part)=>modalUI?.GetComponentsInChildren<MedicineCabinetInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData MedicinePointer(MedicineCabinetInput input)
        {
            if(input==null)return null;
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var bounds=input.HitShape.bounds;
            for(int y=0;y<25;y++)for(int x=0;x<25;x++)
            {
                Vector3 sample=bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-12)*.058f+input.Eye.transform.up*bounds.extents.magnitude*(y-12)*.058f;
                var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(sample),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(data.position,null))continue;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject==input.gameObject)return data;
            }
            Debug.Log("MEDICINE_POINTER_MISS: "+input.Part+" bounds="+bounds);return null;
        }
        bool MedicinePointerDown(string part)
        {
            var input=MedicineInput(part);var data=MedicinePointer(input);if(data==null)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            medicineQaHeld=input;medicineQaPointer=data;medicineQaDragging=false;return true;
        }
        void MedicineRelease()
        {
            if(medicineQaHeld!=null){if(medicineQaDragging)ExecuteEvents.Execute(medicineQaHeld.gameObject,medicineQaPointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(medicineQaHeld.gameObject,medicineQaPointer,ExecuteEvents.pointerUpHandler);}
            medicineQaHeld=null;medicineQaPointer=null;medicineQaDragging=false;
        }
        bool MedicinePointerClick(string part)
        {if(!MedicinePointerDown(part))return false;MedicineRelease();return true;}
        bool MedicinePointerMove(string part,float amount,bool keep=false)
        {
            if(!MedicinePointerDown(part))return false;
            medicineQaDragging=true;ExecuteEvents.Execute(medicineQaHeld.gameObject,medicineQaPointer,ExecuteEvents.beginDragHandler);Vector2 origin=medicineQaPointer.position;
            Vector2 delta=part=="latch"?Vector2.up*Screen.height*.16f:part=="door"?Vector2.left*Screen.height*.32f:Vector2.left*Screen.height*.36f;
            for(int i=1;i<=32;i++){medicineQaPointer.position=origin+delta*amount*i/32;ExecuteEvents.Execute(medicineQaHeld.gameObject,medicineQaPointer,ExecuteEvents.dragHandler);}
            if(!keep)MedicineRelease();return true;
        }
        bool MedicineContinueClick()
        {
            Canvas.ForceUpdateCanvases();var button=modalUI?.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.interactable&&(b.GetComponentInChildren<Text>()?.text??"").Contains("Продолжить"));if(button==null)return false;
            Vector2 position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=position,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
            if(hits.Count==0||!hits[0].gameObject.transform.IsChildOf(button.transform))return false;
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);return true;
        }
        IEnumerator MedicineContinuousRotation()
        {
            int index=activeMedicineCabinet.HeldIndex;float start=activeMedicineCabinet.BottleTurns(index),previous=start;
            if(!MedicineCheck(MedicinePointerMove("bottle_"+index,-1.15f,true),"fast RIGHT drag grabs held bottle on first press"))yield break;
            for(int frame=0;frame<3;frame++)
            {
                yield return null;float current=activeMedicineCabinet.BottleTurns(index);
                if(!MedicineCheck(current<=previous+.0001f,"RIGHT rotation stays continuous while held"))yield break;previous=current;
            }
            MedicineRelease();float deadline=Time.realtimeSinceStartup+4;
            while(!activeMedicineCabinet.IsSettled&&Time.realtimeSinceStartup<deadline)
            {
                yield return null;float current=activeMedicineCabinet.BottleTurns(index);
                if(!MedicineCheck(current<=previous+.0001f,"RIGHT rotation never reverses after release or across a full turn"))yield break;previous=current;
            }
            if(!MedicineCheck(activeMedicineCabinet.IsSettled&&Mathf.Abs(activeMedicineCabinet.BottleTurns(index)-(start-1.15f))<.002f,"full 414 degree RIGHT gesture reaches its continuous goal"))yield break;
            if(!MedicineCheck(MedicinePointerMove("bottle_"+index,1.15f),"LEFT drag physically restores the inspected label"))yield break;
            yield return MedicineSettle();
            MedicineCheck(Mathf.Abs(activeMedicineCabinet.BottleTurns(index)-start)<.002f,"opposite gesture returns without canonical angle jumps");
            Debug.Log("MEDICINE_CONTINUOUS_ROTATION_OK: actual first-press UI drag, 414 degrees, monotonic held and released yaw, physical return");
        }
        bool MedicineCheck(bool ok,string message)
        {
            if(ok)return true;
            medicineQaFailed=true;Debug.LogError("MEDICINE_CABINET_FAILED: "+message);CaptureBasementFrame(Path.Combine(medicineCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(medicineCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));Application.Quit(1);return false;
        }
        bool MedicineOpenInfirmary()
        {
            OpenRoom("infirmary");var target=roomStage?.ObjectTarget("Лекарства");
            if(!MedicineCheck(target!=null&&target.Activate!=null,"existing medicines object has actual room activation"))return false;
            target.Click();return MedicineCheck(activeMedicineCabinet!=null&&!RoomOverlayActive,"actual infirmary medicines opens visible physical cabinet");
        }
        bool MedicineActualGeometryClear()
        {
            if(activeMedicineCabinet==null)return true;Physics.SyncTransforms();var actor=activeMedicineCabinet;var hinge=actor.Part("door");var bottles=Enumerable.Range(0,3).Select(i=>actor.Part("bottle_"+i)).ToArray();
            var all=actor.Surfaces.Where(c=>c!=null&&c.enabled&&c.gameObject.activeInHierarchy).ToArray();
            var staticBoxes=all.OfType<BoxCollider>().Where(c=>!c.transform.IsChildOf(hinge)&&!bottles.Any(b=>c.transform.IsChildOf(b))).ToArray();
            foreach(var moving in all.OfType<BoxCollider>().Where(c=>c.transform.IsChildOf(hinge)))
                foreach(var fixture in staticBoxes)
                {
                    // Hinge barrels are the intended articulation mounts for the moving leaf.
                    if(fixture.name=="Fixed door hinge barrel")continue;
                    if(!MedicineNoPenetration(fixture,moving,"door sweep"))return false;
                }
            var bottleFixtures=all.OfType<BoxCollider>().Where(c=>!bottles.Any(b=>c.transform.IsChildOf(b))).ToArray();
            foreach(var bottle in bottles)
                foreach(var moving in all.Where(c=>c.transform.IsChildOf(bottle)))
                    foreach(var fixture in bottleFixtures)
                        if(!MedicineNoPenetration(fixture,moving,"actual bottle transport"))return false;
            return true;
        }
        bool MedicineNoPenetration(BoxCollider fixture,Collider moving,string context)
        {
            if(!Physics.ComputePenetration(fixture,fixture.transform.position,fixture.transform.rotation,moving,moving.transform.position,moving.transform.rotation,out var direction,out float depth)||depth<=.0003f)return true;
            return MedicineCheck(false,context+" intersects actual solid fixture: "+moving.name+" / "+fixture.name+" depth="+depth.ToString("F6",System.Globalization.CultureInfo.InvariantCulture)+" door="+activeMedicineCabinet.DoorValue+" held="+activeMedicineCabinet.HeldIndex);
        }
        bool MedicineUncovered(Bounds bounds,string part)
        {
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++)
            {
                Vector3 point=World.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(point.z<=0)return MedicineCheck(false,part+" is behind camera");min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            var projected=Rect.MinMaxRect(min.x,min.y,max.x,max.y);var panel=modalUI.transform.Find("Medicine cabinet instructions") as RectTransform;
            if(panel==null)return MedicineCheck(false,"actual cabinet instruction panel is missing");var corners=new Vector3[4];panel.GetWorldCorners(corners);
            Vector2 a=RectTransformUtility.WorldToScreenPoint(null,corners[0]),b=RectTransformUtility.WorldToScreenPoint(null,corners[2]);var sidebar=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
            return MedicineCheck(projected.xMin>=0&&projected.yMin>=0&&projected.xMax<=Screen.width&&projected.yMax<=Screen.height&&!projected.Overlaps(sidebar),part+" must be fully visible outside instruction panel: object="+projected+" panel="+sidebar);
        }
        Bounds MedicinePartBounds(string part)
        {
            var bounds=activeMedicineCabinet.ControlShape(part).bounds;foreach(var shape in activeMedicineCabinet.PartShapes(part))if(shape!=null&&shape.enabled)bounds.Encapsulate(shape.bounds);return bounds;
        }
        bool MedicineLabelUncovered(int index)
        {
            var label=activeMedicineCabinet.Part("bottle_"+index).GetComponentsInChildren<TextMesh>().First(t=>t.name=="Readable stock label").GetComponent<Renderer>();return MedicineUncovered(label.bounds,"actual readable bottle label "+index);
        }
        bool MedicineDoorHover(bool hover)
        {
            var input=MedicineInput("door");var pointer=MedicinePointer(input);if(pointer==null)return MedicineCheck(false,"actual open door has a visible hover target");
            if(hover)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerEnterHandler);else ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerExitHandler);
            return !hover||MedicineCheck(input.Target.GetComponent<ObjectContour>()!=null&&!activeMedicineCabinet.ControlShape("door").GetComponentsInChildren<MeshRenderer>().Any(r=>r.name.StartsWith("Object contour")),"actual door hover outlines its frame without filling transparent glass with a golden mesh");
        }
        bool MedicineInkMaterials()
        {
            for(int i=0;i<3;i++)
            {
                var label=activeMedicineCabinet.Part("bottle_"+i).GetComponentsInChildren<TextMesh>().First(t=>t.name=="Readable stock label");var material=label.GetComponent<Renderer>().sharedMaterial;
                if(!MedicineCheck(material!=null&&material!=label.font.material&&material.shader.name=="AfterTheKnock/Clock Cutout","actual Player bottle label uses depth tested back culled cutout ink"))return false;
                var ink=material.color;if(!MedicineCheck(Mathf.Max(ink.r,Mathf.Max(ink.g,ink.b))<.1f&&ink.a>=.99f&&label.color==Color.white&&material.mainTexture==label.font.material.mainTexture,"actual Player bottle label keeps dark solid ink and current dynamic font atlas"))return false;
            }
            return true;
        }
        IEnumerator MedicineSettle()
        {
            float end=Time.realtimeSinceStartup+7;
            while(activeMedicineCabinet!=null&&!activeMedicineCabinet.IsSettled&&Time.realtimeSinceStartup<end)
            {
                if(!MedicineCheck(activeMedicineCabinet.CheckClearances(),"actual moving bottle and cabinet clearances stay valid on every frame")||!MedicineActualGeometryClear())yield break;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.16f);
            if(activeMedicineCabinet!=null&&MedicineCheck(activeMedicineCabinet.IsSettled&&activeMedicineCabinet.CheckClearances(),"actual animated cabinet reaches a supported pose with clearances"))MedicineActualGeometryClear();
        }
        IEnumerator MedicineFrame(string name){yield return MedicineSettle();CaptureBasementFrame(Path.Combine(medicineCaptureDirectory,name+".png"));}
        IEnumerator MedicineDoorSweep(string name)
        {
            var samples=new List<object>();float end=Time.realtimeSinceStartup+7;var hinge=activeMedicineCabinet.Part("door");var origin=hinge.localPosition;
            do
            {
                yield return null;Physics.SyncTransforms();var center=activeMedicineCabinet.transform.InverseTransformPoint(activeMedicineCabinet.ControlShape("door").bounds.center);
                if(!MedicineCheck(hinge.localPosition==origin&&activeMedicineCabinet.CheckClearances(),"moving door keeps fixed left hinge and clears actual cabinet surfaces")||!MedicineActualGeometryClear())yield break;
                samples.Add(AfterTheKnock.C.Obj("time",Time.realtimeSinceStartup,"door",activeMedicineCabinet.DoorValue,"center_x",center.x,"center_y",center.y,"center_z",center.z));
            }while(!activeMedicineCabinet.IsSettled&&Time.realtimeSinceStartup<end);
            File.WriteAllText(Path.Combine(medicineCaptureDirectory,name+".json"),Json.Stringify(samples));
        }
        IEnumerator MedicineReload(string save)
        {
            if(!MedicineCheck(Model.SaveGame(save),"partial cabinet saves into isolated profile"))yield break;
            CloseModal();if(medicineCabinet!=null)Destroy(medicineCabinet.gameObject);yield return null;
            if(!MedicineCheck(Model.LoadGame(save),"partial cabinet reloads into fresh actor"))yield break;
            Model.Content["events"]=new List<object>();if(!MedicineOpenInfirmary())yield break;yield return MedicineSettle();
        }
        IEnumerator CaptureMedicineCabinet(string directory)
        {
            medicineCaptureDirectory=directory;medicineQaFailed=false;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(CaptureMedicineCabinetSteps());
            while(stack.Count>0&&!medicineQaFailed)
            {
                bool more=false;object value=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){MedicineCheck(false,error.ToString());yield break;}
                if(!more){stack.Pop();continue;}
                if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureMedicineCabinetSteps()
        {
            var args=Environment.GetCommandLineArgs();int widthIndex=Array.IndexOf(args,"-medicineCaptureWidth"),heightIndex=Array.IndexOf(args,"-medicineCaptureHeight");int width=1920,height=1080;
            if(widthIndex>=0&&widthIndex+1<args.Length&&int.TryParse(args[widthIndex+1],out int requestedWidth))width=Mathf.Clamp(requestedWidth,640,3840);
            if(heightIndex>=0&&heightIndex+1<args.Length&&int.TryParse(args[heightIndex+1],out int requestedHeight))height=Mathf.Clamp(requestedHeight,480,2160);
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);if(!MedicineCheck(Screen.width==width&&Screen.height==height,"actual Player resolution matches requested capture dimensions"))yield break;
            if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>();
            Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);Model.Content["events"]=new List<object>();
            atmosphere?.SetVolumes(.8f,.42f,.72f);BeginGame();ReturnToCorridor();if(!MedicineOpenInfirmary())yield break;if(!MedicineInkMaterials())yield break;yield return MedicineFrame("01_closed");
            int good=Int(Model.MedicineCabinetSnapshot(),"target_index"),bad=(good+1)%3,other=(good+2)%3;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string resources=Json.Stringify(Map(Get(Model.State,"resources"))),tasks=Json.Stringify(Get(Model.State,"tasks"));string health=string.Join("|",Model.Entities().Select(n=>Str(n,"entity_id")+":"+Float(n,"health")));
            if(!MedicineCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.interactable&&(b.GetComponentInChildren<Text>()?.text??"").Contains("Продолжить")),"original treatment remains unavailable until physical preparation is ready"))yield break;
            string before=Json.Stringify(Model.MedicineCabinetSnapshot());
            if(!MedicineCheck(!MedicinePointerMove("door",1)&&!MedicinePointerClick("bottle_"+good)&&before==Json.Stringify(Model.MedicineCabinetSnapshot()),"closed latch prevents door motion and glass prevents bottle pickup"))yield break;
            if(!MedicineCheck(MedicinePointerMove("latch",1),"actual latch slides up"))yield break;yield return MedicineSettle();
            var door=activeMedicineCabinet.Part("door");var closedDoor=door.localRotation;var hingePosition=door.localPosition;float closedDoorZ=activeMedicineCabinet.transform.InverseTransformPoint(activeMedicineCabinet.ControlShape("door").bounds.center).z;
            if(!MedicineCheck(MedicinePointerMove("door",.43f,true),"actual left hinged door opens partially"))yield break;yield return new WaitForSecondsRealtime(.13f);
            var pausedDoor=door.localToWorldMatrix;string pausedState=Json.Stringify(Model.State);var keptModal=modalUI;OpenTesterFeedback();yield return new WaitForSecondsRealtime(.3f);
            if(!MedicineCheck(TesterFeedbackActive&&ReferenceEquals(keptModal,modalUI)&&pausedDoor==door.localToWorldMatrix&&pausedState==Json.Stringify(Model.State),"F2 freezes actual partly moving door and pointer preparation"))yield break;
            CloseTesterFeedback();MedicineRelease();yield return MedicineSettle();
            if(!MedicineCheck(Quaternion.Angle(closedDoor,door.localRotation)>25&&door.localPosition==hingePosition&&activeMedicineCabinet.transform.InverseTransformPoint(activeMedicineCabinet.ControlShape("door").bounds.center).z<closedDoorZ-.01f&&Mathf.Abs(activeMedicineCabinet.DoorValue-.43f)<.01f,"actual fixed left hinge swings glass out front toward negative Z through partial door arc"))yield break;
            string save=Path.Combine(medicineCaptureDirectory,"isolated-profile","partial.json");yield return MedicineReload(save);yield return MedicineFrame("02_partial_door_reload");
            if(!MedicineCheck(Mathf.Abs(Float(Model.MedicineCabinetSnapshot(),"door")-.43f)<.001f&&Mathf.Abs(activeMedicineCabinet.DoorValue-.43f)<.01f&&MedicinePointerMove("door",1),"fresh actor restores exact partly open door and opens the remainder"))yield break;yield return MedicineDoorSweep("door-opening-sweep");if(!MedicineDoorHover(true))yield break;yield return MedicineFrame("03_open");if(!MedicineDoorHover(false))yield break;
            if(!MedicineCheck(Quaternion.Angle(closedDoor,activeMedicineCabinet.Part("door").localRotation)>104&&Quaternion.Angle(closedDoor,activeMedicineCabinet.Part("door").localRotation)<106,"fully open glass door reaches actual 105 degree swing")||!MedicineUncovered(MedicinePartBounds("door"),"whole moving glass door"))yield break;
            for(int i=0;i<3;i++)if(!MedicineCheck(MedicinePointer(MedicineInput("bottle_"+i))!=null,"actual open cabinet exposes bottle "+i+" pointer target"))yield break;
            Vector3 shelfPosition=activeMedicineCabinet.Part("bottle_"+bad).position;
            if(!MedicineCheck(MedicinePointerClick("bottle_"+bad),"wrong bottle lifts by actual left click"))yield break;yield return MedicineFrame("04_large_held_bottle");
            var held=activeMedicineCabinet.Part("bottle_"+bad);var heldBounds=MedicinePartBounds("bottle_"+bad);var screenMin=World.Eye.WorldToScreenPoint(heldBounds.min);var screenMax=World.Eye.WorldToScreenPoint(heldBounds.max);
            if(!MedicineUncovered(heldBounds,"large held bottle"))yield break;
            if(!MedicineCheck(activeMedicineCabinet.HeldIndex==bad&&Vector3.Distance(held.position,shelfPosition)>.12f&&Mathf.Abs(screenMax.y-screenMin.y)>Screen.height*.24f&&!MedicinePointerMove("door",-1),"held bottle is large, lifted to reading anchor and blocks door closing"))yield break;
            if(!MedicineCheck(!Bool(Model.MedicineCabinetSnapshot(),"read_"+bad)&&MedicinePointerMove("bottle_"+bad,.25f),"front bottle is unread until its physical back label faces the camera"))yield break;yield return MedicineSettle();
            if(!MedicineCheck(!Bool(Model.MedicineCabinetSnapshot(),"read_"+bad)&&MedicinePointerMove("bottle_"+bad,.25f),"quarter turn stays unread; next left drag exposes label"))yield break;yield return MedicineFrame("05_visible_back_label");
            if(!MedicineCheck(Mathf.Abs(activeMedicineCabinet.BottleAngle(bad)-.5f)<.01f&&Bool(Model.MedicineCabinetSnapshot(),"read_"+bad),"read flag follows actual half turn back label pose"))yield break;
            if(!MedicineLabelUncovered(bad))yield break;
            yield return MedicineContinuousRotation();if(medicineQaFailed)yield break;
            if(!MedicineCheck(MedicinePointerClick("tray"),"real tray receives attempted wrong medicine"))yield break;yield return MedicineFrame("06_wrong_return");
            if(!MedicineCheck(Int(Model.MedicineCabinetSnapshot(),"held",-1)==-1&&Int(Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&Vector3.Distance(activeMedicineCabinet.Part("bottle_"+bad).position,shelfPosition)<.001f&&resources==Json.Stringify(Map(Get(Model.State,"resources"))),"wrong drug returns to its supported shelf automatically without inventory penalty"))yield break;
            if(!MedicineCheck(MedicinePointerClick("bottle_"+other),"third actual bottle is reachable"))yield break;yield return MedicineSettle();
            if(!MedicineCheck(MedicinePointerClick("shelf_"+other),"actual shelf slot returns held bottle"))yield break;yield return MedicineSettle();
            if(!MedicineCheck(MedicinePointerClick("bottle_"+good),"correct actual bottle lifts"))yield break;yield return MedicineSettle();
            if(!MedicineCheck(MedicinePointerMove("bottle_"+good,.27f,true),"held bottle rotates by real left mouse drag"))yield break;yield return new WaitForSecondsRealtime(.13f);
            var pausedBottle=activeMedicineCabinet.Part("bottle_"+good).localToWorldMatrix;pausedState=Json.Stringify(Model.State);keptModal=modalUI;OpenTesterFeedback();yield return new WaitForSecondsRealtime(.3f);
            if(!MedicineCheck(TesterFeedbackActive&&ReferenceEquals(keptModal,modalUI)&&pausedBottle==activeMedicineCabinet.Part("bottle_"+good).localToWorldMatrix&&pausedState==Json.Stringify(Model.State),"F2 freezes actual held bottle midway through rotation"))yield break;
            CloseTesterFeedback();MedicineRelease();yield return MedicineSettle();yield return MedicineReload(save);yield return MedicineFrame("07_rotation_reload");
            if(!MedicineCheck(activeMedicineCabinet.HeldIndex==good&&Mathf.Abs(activeMedicineCabinet.BottleAngle(good)-.27f)<.01f&&!Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&Bool(Model.MedicineCabinetSnapshot(),"read_"+bad),"fresh actor restores held index, partial rotation and observed labels"))yield break;
            if(!MedicineCheck(MedicinePointerMove("bottle_"+good,.23f),"remaining manual rotation reveals correct back label"))yield break;yield return MedicineSettle();
            if(!MedicineLabelUncovered(good))yield break;
            if(!MedicineCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&MedicinePointerClick("tray"),"read correct bottle can be placed by actual tray click"))yield break;yield return MedicineFrame("08_correct_tray");
            if(!MedicineUncovered(MedicinePartBounds("tray"),"physical medicine tray")||!MedicineUncovered(MedicinePartBounds("bottle_"+good),"correct bottle placed on tray"))yield break;
            if(!MedicineCheck(Int(Model.MedicineCabinetSnapshot(),"selected",-1)==good&&activeMedicineCabinet.HeldIndex==-1,"correct bottle rests on separate tray"))yield break;
            yield return MedicineReload(save);
            if(!MedicineCheck(Int(Model.MedicineCabinetSnapshot(),"selected",-1)==good&&Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&activeMedicineCabinet.HeldIndex==-1&&MedicinePointerMove("door",-1),"fresh actor preserves real selected tray and allows closing"))yield break;yield return MedicineDoorSweep("door-closing-sweep");yield return MedicineSettle();
            if(!MedicineCheck(MedicinePointerMove("latch",-1),"actual latch secures closed glass door"))yield break;yield return MedicineFrame("09_ready");
            if(!MedicineCheck(Bool(Model.MedicineCabinetSnapshot(),"ready")&&activeMedicineCabinet.CheckClearances()&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&resources==Json.Stringify(Map(Get(Model.State,"resources")))&&tasks==Json.Stringify(Get(Model.State,"tasks"))&&health==string.Join("|",Model.Entities().Select(n=>Str(n,"entity_id")+":"+Float(n,"health"))),"all physical preparation preserves original stocks, time, energy, health and assignments"))yield break;
            if(!MedicineCheck(MedicineContinueClick(),"actual Continue button enters original treatment choice"))yield break;yield return null;CaptureBasementFrame(Path.Combine(medicineCaptureDirectory,"10_original_treatment.png"));
            if(!MedicineCheck(modalKind=="room_task"&&modalUI!=null&&modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("леч")||t.text.Contains("Леч"))&&Int(Model.State,"minute")==minute&&resources==Json.Stringify(Map(Get(Model.State,"resources")))&&tasks==Json.Stringify(Get(Model.State,"tasks")),"ready continues to original treatment chooser with no assignment or medicine cost until original confirmation"))yield break;
            File.WriteAllText(Path.Combine(medicineCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",10,"isolatedProfile",true,"width",Screen.width,"height",Screen.height)));Debug.Log("MEDICINE_CABINET_PLAYER_OK: actual latch, left hinged glass door, all bottle targets, large held inspection, LMB rotation, visible back labels, wrong automatic return, real tray, F2 door and rotation, fresh partial reload, secured ready and original treatment chooser");Application.Quit();
        }
    }
}
