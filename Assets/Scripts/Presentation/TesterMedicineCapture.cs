using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenTesterLatestMedicine()
        {
            Model.Changed-=Refresh;
            try
            {
                Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();
                TimeCycleSystem.Begin(Model.State,Model.Content);
                var flags=Map(Get(Model.State,"flags"));
                flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["guide_read_medicine"]=true;
                // Prepare the history before this checkpoint, retaining every authored event.
                int now=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
                foreach(var entry in List(Get(Model.Content,"events")).Select(Map))
                    if(entry.ContainsKey("day")&&entry.ContainsKey("minute")&&(Int(entry,"day")-1)*1440+Int(entry,"minute")<now)flags["event_"+Str(entry,"id")]=true;
                // The existing assignment chooser needs a real available resident/patient.
                var vera=AfterTheKnock.C.Npc(Model.State,"vera");vera["health"]=60d;
            }
            finally{Model.Changed+=Refresh;}
            BeginGame();ReturnToCorridor();OpenRoom("infirmary");
            var medicines=roomStage?.ObjectTarget("Лекарства");
            if(medicines==null||medicines.Activate==null)throw new InvalidOperationException("В лазарете нет настоящего входа в медицинский шкафчик.");
            medicines.Click();
            if(activeMedicineCabinet==null||modalKind!="medicine_cabinet")throw new InvalidOperationException("Настоящий медицинский шкафчик не открылся.");
        }

        bool TesterMedicineGeometryClear()
        {
            var actor=activeMedicineCabinet;if(actor==null)return false;
            if(!TesterCaptureCheck(actor.CheckClearances(),"Actual cabinet pose keeps bottle, shelf, glass and workbench clearances"))return false;
            Physics.SyncTransforms();var hinge=actor.Part("door");var bottles=Enumerable.Range(0,3).Select(index=>actor.Part("bottle_"+index)).ToArray();
            var shapes=actor.Surfaces.Where(shape=>shape!=null&&shape.enabled&&shape.gameObject.activeInHierarchy).ToArray();
            var fixedBoxes=shapes.OfType<BoxCollider>().Where(shape=>!shape.transform.IsChildOf(hinge)&&!bottles.Any(bottle=>shape.transform.IsChildOf(bottle))).ToArray();
            foreach(var moving in shapes.OfType<BoxCollider>().Where(shape=>shape.transform.IsChildOf(hinge)))
                foreach(var fixture in fixedBoxes)
                    if(fixture.name!="Fixed door hinge barrel"&&!TesterMedicineNoPenetration(fixture,moving))return false;
            var bottleFixtures=shapes.OfType<BoxCollider>().Where(shape=>!bottles.Any(bottle=>shape.transform.IsChildOf(bottle))).ToArray();
            foreach(var bottle in bottles)
                foreach(var moving in shapes.Where(shape=>shape.transform.IsChildOf(bottle)))
                    foreach(var fixture in bottleFixtures)if(!TesterMedicineNoPenetration(fixture,moving))return false;
            return true;
        }
        bool TesterMedicineNoPenetration(BoxCollider fixture,Collider moving)
        {
            if(!Physics.ComputePenetration(fixture,fixture.transform.position,fixture.transform.rotation,moving,moving.transform.position,moving.transform.rotation,out var direction,out float depth)||depth<=.0003f)return true;
            return TesterCaptureCheck(false,"Actual medicine geometry intersects: "+moving.name+" / "+fixture.name+" depth="+depth.ToString("F6",System.Globalization.CultureInfo.InvariantCulture));
        }
        IEnumerator TesterMedicineSettle()
        {
            float deadline=Time.unscaledTime+7;
            while(activeMedicineCabinet!=null&&!activeMedicineCabinet.IsSettled&&Time.unscaledTime<deadline)
            {if(!TesterMedicineGeometryClear())yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.16f);
            if(TesterCaptureCheck(activeMedicineCabinet!=null&&activeMedicineCabinet.IsSettled,"Actual medicine animation settles before the next gesture"))TesterMedicineGeometryClear();
        }
        bool TesterMedicineVisible(Bounds bounds,string part)
        {
            Canvas.ForceUpdateCanvases();Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int index=0;index<8;index++)
            {
                var point=World.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((index&1)==0?-1:1,(index&2)==0?-1:1,(index&4)==0?-1:1)));
                if(!TesterCaptureCheck(point.z>0,part+" remains in front of the inspection camera"))return false;
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            var panel=modalUI.transform.Find("Medicine cabinet instructions") as RectTransform;
            if(!TesterCaptureCheck(panel!=null,"Actual medicine instruction panel exists for the visibility audit"))return false;
            var corners=new Vector3[4];panel.GetWorldCorners(corners);
            Vector2 a=RectTransformUtility.WorldToScreenPoint(null,corners[0]),b=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            var projected=Rect.MinMaxRect(min.x,min.y,max.x,max.y);var sidebar=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
            return TesterCaptureCheck(projected.xMin>=0&&projected.yMin>=0&&projected.xMax<=Screen.width&&projected.yMax<=Screen.height&&!projected.Overlaps(sidebar),part+" is fully visible outside the instruction panel: object="+projected+" panel="+sidebar);
        }
        IEnumerator TesterMedicineHeldFeedback(string part,float amount)
        {
            var input=MedicineInput(part);if(!TesterCaptureCheck(input!=null,"Actual medicine control exists before held F2: "+part))yield break;
            int commits=0;var original=input.Commit;input.Commit=value=>{commits++;original?.Invoke(value);};
            string key=part.StartsWith("bottle_",StringComparison.Ordinal)?"angle_"+part.Substring(7):part;
            float before=Float(Model.MedicineCabinetSnapshot(),key);
            if(!TesterCaptureCheck(MedicinePointerMove(part,amount,true),"Real held medicine pointer begins partial "+part)){input.Commit=original;yield break;}
            yield return new WaitForSecondsRealtime(.13f);
            var pose=input.Target.localToWorldMatrix;var pointer=medicineQaPointer;
            TesterCaptureCheck(input.PointerActivated&&commits==0&&Float(Model.MedicineCabinetSnapshot(),key)==before,"Held medicine gesture previews without committing before F2: "+part);
            yield return TesterCaptureLatestFeedback("medicine_cabinet",()=>{
                input.OnPointerUp(pointer);
                TesterCaptureCheck(ReferenceEquals(activeMedicineCabinet,input.Mechanism)&&input.Target.localToWorldMatrix==pose&&commits==0&&Float(Model.MedicineCabinetSnapshot(),key)==before,"F2 freezes the same partial medicine gesture despite mouse release: "+part);
            });
            yield return null;yield return null;yield return TesterMedicineSettle();
            TesterCaptureCheck(commits==1&&Math.Abs(Float(Model.MedicineCabinetSnapshot(),key)-(before+amount))<.002f,"Medicine ResumeTesterInput finishes the exact partial gesture once: "+part);
            MedicineRelease();input.Commit=original;
        }
        IEnumerator TesterCaptureLatestMedicine()
        {
            testerCaptureContext="latest/medicine-cabinet-physical-inspection";
            string events=Json.Stringify(Get(TesterContent,"events"));LaunchTesterScenario("latest","medicine_cabinet");testerCaptureScenarios++;
            if(!TesterCapturePanel("medicine_cabinet")||!TesterCaptureCheck(activeMedicineCabinet!=null,"Latest medicine opens the production cabinet from the real infirmary"))yield break;
            yield return TesterMedicineSettle();var actor=activeMedicineCabinet;var state=Model.MedicineCabinetSnapshot();
            int good=Int(state,"target_index"),bad=(good+1)%3,other=(good+2)%3;
            if(!TesterCaptureCheck(Bool(state,"enabled")&&Float(state,"door")==0&&Float(state,"latch")==0&&Int(state,"held",-1)==-1&&Int(state,"selected",-1)==-1&&!Bool(state,"ready")&&!medicineContinue.interactable,"Direct cabinet starts closed and latched with no bottle selected or automatic treatment"))yield break;
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events"))&&List(Get(Model.Content,"events")).Count>0,"Medicine direct preparation keeps the ordinary authored events intact");
            int minute=Int(Model.State,"minute");double energy=Model.Energy;
            string stock=Json.Stringify(Get(Model.State,"resources")),tasks=Json.Stringify(Get(Model.State,"tasks"));
            string health=string.Join("|",Model.Entities().Select(person=>Str(person,"entity_id")+":"+Float(person,"health")));
            yield return TesterCaptureFrame("latest_medicine_closed");
            string secured=Json.Stringify(Model.MedicineCabinetSnapshot());
            TesterCaptureCheck(!MedicinePointerMove("door",1)&&!MedicinePointerClick("bottle_"+good)&&secured==Json.Stringify(Model.MedicineCabinetSnapshot()),"Real secured latch and glass prevent door motion and bottle pickup");
            if(!TesterCaptureCheck(MedicinePointerMove("latch",1),"Real upward latch gesture unlocks the glass door"))yield break;
            yield return TesterMedicineSettle();var door=actor.Part("door");var closedRotation=door.localRotation;var hinge=door.localPosition;
            yield return TesterMedicineHeldFeedback("door",.43f);
            if(!TesterCaptureCheck(Float(Model.MedicineCabinetSnapshot(),"door")>.42f&&MedicinePointerMove("door",1),"Actual leftward drag continues the same partial door to its open stop"))yield break;
            yield return TesterMedicineSettle();
            TesterCaptureCheck(ReferenceEquals(actor,activeMedicineCabinet)&&door.localPosition==hinge&&Math.Abs(Quaternion.Angle(closedRotation,door.localRotation)-105)<.1f,"Actual glass door swings 105 degrees around the same fixed left hinge");
            TesterMedicineVisible(MedicinePartBounds("door"),"Fully opened glass door");
            foreach(int index in Enumerable.Range(0,3))TesterCaptureCheck(MedicinePointer(MedicineInput("bottle_"+index))!=null,"Actual open cabinet exposes bottle pointer "+index);
            yield return TesterCaptureFrame("latest_medicine_open");

            var wrong=actor.Part("bottle_"+bad);var shelf=wrong.position;
            if(!TesterCaptureCheck(MedicinePointerClick("bottle_"+bad),"Real click lifts the wrong bottle for inspection"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(actor.PlacementHighlighted("shelf_"+bad)&&!actor.PlacementHighlighted("shelf_"+good)&&!actor.PlacementHighlighted("tray")&&MedicinePointerClick("bottle_"+bad),"Only the original shelf is highlighted for an unread held bottle; a second bottle click keeps it held"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(actor.HeldIndex==bad&&MedicinePointerClick("shelf_"+bad),"An explicit ordinary click on the highlighted shelf returns the bottle"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(actor.HeldIndex==-1&&stock==Json.Stringify(Get(Model.State,"resources"))&&MedicinePointerClick("bottle_"+bad),"Explicit shelf return is free and the bottle can be picked up again"))yield break;
            yield return TesterMedicineSettle();
            TesterCaptureCheck(actor.HeldIndex==bad&&Vector3.Distance(wrong.position,shelf)>.12f&&!MedicinePointerMove("door",-1),"Held bottle is brought to inspection and blocks closing the door");
            if(!TesterCaptureCheck(MedicinePointerMove("bottle_"+bad,.25f),"Actual bottle drag makes a partial quarter rotation"))yield break;
            yield return TesterMedicineSettle();
            TesterCaptureCheck(!Bool(Model.MedicineCabinetSnapshot(),"read_"+bad),"A hidden back label is not observed at a quarter turn");
            if(!TesterCaptureCheck(MedicinePointerMove("bottle_"+bad,.25f),"Second real drag exposes the wrong bottle's back label"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+bad)&&MedicinePointerClick("tray"),"Actual observed wrong bottle can be tried on the real tray"))yield break;
            yield return TesterMedicineSettle();
            TesterCaptureCheck(Int(Model.MedicineCabinetSnapshot(),"held",-1)==-1&&Int(Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&Vector3.Distance(wrong.position,shelf)<.001f&&stock==Json.Stringify(Get(Model.State,"resources")),"Wrong medicine returns to its shelf without selection or stock loss");
            if(!TesterCaptureCheck(MedicinePointerClick("bottle_"+other),"The third real bottle is reachable"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(MedicinePointerClick("shelf_"+other),"Real shelf slot returns the third bottle"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(MedicinePointerClick("bottle_"+good),"Real click lifts the correct bottle"))yield break;
            yield return TesterMedicineSettle();
            yield return TesterMedicineHeldFeedback("bottle_"+good,.27f);
            TesterCaptureCheck(actor.HeldIndex==good&&!Bool(Model.MedicineCabinetSnapshot(),"read_"+good),"F2 resumes the same held bottle and retains its unread partial angle");
            if(!TesterCaptureCheck(MedicinePointerMove("bottle_"+good,.23f),"Remaining real rotation reveals the correct readable back label"))yield break;
            yield return TesterMedicineSettle();
            var label=actor.Part("bottle_"+good).GetComponentsInChildren<TextMesh>().Single(text=>text.name=="Readable stock label");var ink=label.GetComponent<Renderer>().sharedMaterial;
            if(!TesterCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&Math.Abs(actor.BottleAngle(good)-.5f)<.01f&&ink!=null&&ink!=label.font.material&&ink.shader.name=="AfterTheKnock/Clock Cutout"&&ink.mainTexture==label.font.material.mainTexture,"Real half turn observes the correct label with current depth-tested ink"))yield break;
            TesterMedicineVisible(MedicinePartBounds("bottle_"+good),"Whole enlarged inspected bottle");TesterMedicineVisible(label.GetComponent<Renderer>().bounds,"Readable medicine back label");
            yield return TesterCaptureFrame("latest_medicine_label");
            TesterCaptureCheck(actor.PlacementHighlighted("tray")&&actor.PlacementHighlighted("shelf_"+good),"Read valid bottle highlights both issue tray and free return shelf");
            if(!TesterCaptureCheck(MedicinePointerClick("tray"),"Real tray click places the read correct bottle for issue"))yield break;
            yield return TesterMedicineSettle();TesterMedicineVisible(MedicinePartBounds("tray"),"Physical issue tray");TesterMedicineVisible(MedicinePartBounds("bottle_"+good),"Correct bottle resting on the tray");
            if(!TesterCaptureCheck(MedicinePointerMove("door",-1),"Real opposite drag closes the cabinet after putting the bottle down"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(MedicinePointerMove("latch",-1),"Real downward latch gesture secures the cabinet"))yield break;
            yield return TesterMedicineSettle();
            if(!TesterCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"ready")&&Int(Model.MedicineCabinetSnapshot(),"selected",-1)==good&&actor.HeldIndex==-1&&medicineContinue.interactable&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&stock==Json.Stringify(Get(Model.State,"resources"))&&tasks==Json.Stringify(Get(Model.State,"tasks"))&&health==string.Join("|",Model.Entities().Select(person=>Str(person,"entity_id")+":"+Float(person,"health"))),"Secured ready cabinet preserves stocks, time, energy, assignments and patient health"))yield break;
            yield return TesterCaptureFrame("latest_medicine_ready");

            if(!TesterCaptureCheck(MedicineContinueClick(),"Actual Continue button opens the existing treatment assignment chooser"))yield break;
            yield return null;
            if(!TesterCapturePanel("room_task")||!TesterCaptureCheck(stock==Json.Stringify(Get(Model.State,"resources"))&&tasks==Json.Stringify(Get(Model.State,"tasks"))&&Int(Model.State,"minute")==minute,"Opening the original treatment chooser alone spends no medicine and assigns nothing"))yield break;
            var assignment=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(button=>button.interactable&&button.name.StartsWith("Room assignment: treat:",StringComparison.Ordinal));
            if(!TesterCaptureCheck(assignment!=null,"Original treatment chooser provides an eligible resident and patient"))yield break;
            var before=D.Clone(Map(Get(Model.State,"resources")));var cost=TaskSystem.Cost(Model.Content,"treat");int count=List(Get(Model.State,"tasks")).Count;
            var confirmation=assignment.onClick;
            if(!TesterCaptureCheck(CaptureClick(assignment.gameObject),"Only an actual explicit treatment assignment click commits the original treatment"))yield break;
            if(!TesterCaptureCheck(List(Get(Model.State,"tasks")).Count==count+1&&cost.All(pair=>Math.Abs(Float(Map(Get(Model.State,"resources")),pair.Key)-(Float(before,pair.Key)-Convert.ToDouble(pair.Value)))<.001),"Explicit original treatment charges its source-defined resource cost exactly once"))yield break;
            string committed=Json.Stringify(Model.State);
            // Deliver a stale callback in the same frame, before Unity destroys its old UI.
            confirmation.Invoke();
            TesterCaptureCheck(committed==Json.Stringify(Model.State),"A duplicate stale treatment confirmation cannot repeat assignment or medicine costs");
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events")),"Native medicine interaction retains every original authored event");
            testerCaptureCounts["latest_medicine"]=1;testerCaptureCounts["latest_medicine_resume"]=2;
        }
    }
}
