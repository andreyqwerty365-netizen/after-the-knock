using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator TesterCaptureLatest()
        {
            yield return TesterCaptureLatestStories();
            yield return TesterCaptureRoomInspectionCameras();
            string[] ids={"main_breaker","main_breaker_on","main_breaker_off","generator_failure","toolbox","cistern","fuel_inspection","map_inspection","prayer_book","record_player","fuel_transfer","ration_crate","alarm_clock","medicine_cabinet","dialogue_short","dialogue_long","dialogue_topics"};
            foreach(string id in ids)
            {
                testerCaptureContext="latest/direct/"+id;LaunchTesterScenario("latest",id);testerCaptureScenarios++;
                yield return new WaitForSecondsRealtime(.4f);
                string panel=id.StartsWith("main_breaker",StringComparison.Ordinal)?"main_breaker":id=="generator_failure"?"exterior":id=="toolbox"?"toolbox":id=="cistern"?"cistern":id=="fuel_inspection"?"fuel_inspection":id=="map_inspection"?"map_inspection":id=="prayer_book"?"prayer_book":id=="record_player"?"record_player":new[]{"fuel_transfer","ration_crate","alarm_clock","medicine_cabinet"}.Contains(id)?id:"npc";
                TesterCapturePanel(panel);
                if(id=="main_breaker_on")TesterCaptureCheck(FirstDaysSystem.PowerOn(Model.State)&&Float(Model.MainBreakerSnapshot(),"lever")>.9f,"Powered latest fixture has a physically connected lever");
                if(id=="main_breaker_off")TesterCaptureCheck(!FirstDaysSystem.PowerOn(Model.State)&&Bool(Map(Get(Model.State,"flags")),"generator_started"),"Disconnected latest fixture keeps the engine available");
                if(id=="generator_failure")TesterCaptureCheck(Bool(Map(Get(Model.State,"flags")),"first_night_generator_failed")&&Str(Model.State,"visitor")=="lev","Latest failure fixture shows the actual outage and Lev at the door");
            }
            testerCaptureCounts["latest"]=ids.Length;
            yield return TesterCaptureLatestBreaker();
            yield return TesterCaptureLatestCisternHeldResume();
            yield return TesterCaptureLatestCistern();
            yield return TesterCaptureLatestFuel();
            yield return TesterCaptureLatestMap();
            yield return TesterCaptureLatestBook();
            yield return TesterCaptureLatestRecord();
            yield return TesterCaptureLatestSupply();
            yield return TesterCaptureLatestClock();
            yield return TesterCaptureLatestMedicine();
            yield return TesterCaptureLatestDialogue();
        }

        IEnumerator TesterCaptureLatestFuel()
        {
            foreach(string part in new[]{"cap","rod"})
            {
                testerCaptureContext="latest/fuel-held-"+part;LaunchTesterScenario("latest","fuel_inspection");testerCaptureScenarios++;
                yield return new WaitForSecondsRealtime(.2f);
                if(part=="rod"&&!TesterCaptureCheck(FuelPointerMove("cap",1),"Unscrew the real cap before holding the probe"))yield break;
                var input=FuelInput(part);var pointer=FuelPointer(input);
                if(!TesterCaptureCheck(input!=null&&pointer!=null,"Fuel part has a visible pointer target before F2"))yield break;
                int commits=0;var originalCommit=input.Commit;input.Commit=value=>{commits++;originalCommit?.Invoke(value);};
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
                Vector2 origin=pointer.position;
                float amount=part=="cap"?.46f:.42f;
                Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
                if(part=="cap"){pointer.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
                for(int i=1;i<=72;i++)
                {
                    float a=angle+amount*Mathf.PI*2*i/72;
                    pointer.position=part=="cap"?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius:origin+Vector2.up*Mathf.Max(70,Screen.height*.18f)*amount*i/72;
                    ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
                }
                TesterCaptureCheck(input.PointerActivated&&input.Mechanism.Previewing&&Math.Abs(input.Value-amount)<.02f&&commits==0&&Float(Model.FuelInspectionSnapshot(),part)<.01f,"Fuel gesture previews without committing before F2");
                yield return TesterCaptureLatestFeedback("fuel_inspection",()=>{
                    input.OnPointerUp(pointer);
                    TesterCaptureCheck(commits==0&&input.Mechanism.Previewing&&Math.Abs(input.Value-amount)<.02f&&Float(Model.FuelInspectionSnapshot(),part)<.01f,"Feedback freezes the held fuel part despite mouse release");
                });
                yield return null;yield return null;
                TesterCaptureCheck(commits==1&&Math.Abs(Float(Model.FuelInspectionSnapshot(),part)-amount)<.02f&&!input.Mechanism.Previewing&&!Bool(Model.FuelInspectionSnapshot(),"checked"),"Fuel resumes the same unfinished gesture with one commit");
                yield return new WaitForSecondsRealtime(.15f);
                TesterCaptureCheck(commits==1,"Fuel resume does not duplicate the commit");
            }
            testerCaptureCounts["latest_fuel_resume"]=2;
            testerCaptureContext="latest/fuel-physical-inspection";LaunchTesterScenario("latest","fuel_inspection");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("fuel_inspection")||!TesterCaptureCheck(World.FuelInspection!=null&&FuelInput("cap")!=null&&FuelInput("rod")!=null,"Direct fuel uses actual cap and probe controls"))yield break;
            var originalCamera=itemEyePosition;var originalRotation=itemEyeRotation;float originalFov=itemEyeFov;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            var state=Model.FuelInspectionSnapshot();
            TesterCaptureCheck(Bool(state,"enabled")&&Float(state,"cap")==0&&Float(state,"rod")==0&&!Bool(state,"observed")&&!Bool(state,"checked")&&OpeningSystem.NextStep(Model.State)=="fuel","Direct fuel starts at the real unfinished fuel gate");
            TesterCaptureCheck(!FuelPointerMove("rod",1)&&!Model.Perform("opening_check_fuel").Ok,"Sealed cap rejects probe and textual shortcut");
            yield return TesterCaptureFrame("latest_fuel_closed");
            if(!TesterCaptureCheck(FuelPointerMove("cap",.46f),"Circular pointer partly unscrews fuel cap"))yield break;
            yield return TesterCaptureFrame("latest_fuel_partial");
            CloseModal();SelectObject("fuel_inspection");yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(Math.Abs(Float(Model.FuelInspectionSnapshot(),"cap")-.46f)<.03f&&!Bool(Model.FuelInspectionSnapshot(),"checked"),"Reopening preserves partial cap without completing fuel");
            if(!TesterCaptureCheck(FuelPointerMove("cap",1)&&FuelPointerMove("rod",1),"Real gestures unscrew cap and pull the probe"))yield break;
            TesterCaptureCheck(Bool(Model.FuelInspectionSnapshot(),"observed")&&!Bool(Model.FuelInspectionSnapshot(),"checked")&&FirstDaysSystem.PowerOn(Model.State),"Visible fuel marks do not cause an early outage");
            yield return TesterCaptureFrame("latest_fuel_probe_out");
            TesterCaptureCheck(!FuelPointerMove("cap",-1),"Raised probe blocks cap closure");
            if(!TesterCaptureCheck(FuelPointerMove("rod",-1),"Real gesture returns the probe"))yield break;
            yield return TesterCaptureFrame("latest_fuel_probe_returned");
            if(!TesterCaptureCheck(FuelPointerMove("cap",-1)&&Bool(Model.FuelInspectionSnapshot(),"checked")&&!FirstDaysSystem.PowerOn(Model.State)&&Str(Model.State,"visitor")=="lev","Sealed inspected tank commits the existing outage and Lev"))yield break;
            yield return TesterCaptureFrame("latest_fuel_sealed");
            TesterCaptureCheck(List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_fuel_check")==1,"Fuel writes its existing journal entry exactly once");
            var lamp=World.FuelInspection.InspectionLight;CloseModal();
            TesterCaptureCheck(!lamp.enabled&&Vector3.Distance(originalCamera,World.Eye.transform.position)<.001f&&Quaternion.Angle(originalRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(originalFov-World.Eye.fieldOfView)<.001f,"Fuel restores the prior camera and inspection light");
            TesterCaptureCheck(minute==Int(Model.State,"minute")&&energy==Model.Energy&&stock==Json.Stringify(Map(Get(Model.State,"resources"))),"Fuel gestures add no time, energy or stock costs");
            testerCaptureCounts["latest_fuel"]=1;
        }

        static Bounds TesterLatestBounds(Transform root)
        {
            var colliders=root.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled).ToArray();
            var bounds=colliders.Length>0?colliders[0].bounds:new Bounds(root.position,Vector3.zero);
            foreach(var collider in colliders.Skip(1))bounds.Encapsulate(collider.bounds);
            return bounds;
        }

        IEnumerator TesterCaptureLatestBreaker()
        {
            testerCaptureContext="latest/main-breaker-placement";LaunchTesterScenario("latest","main_breaker");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("main_breaker")||!TesterCaptureCheck(World.MainBreaker!=null&&BreakerInput("cover")!=null&&BreakerInput("lever")!=null,"Latest breaker uses the actual enclosure and drag controls"))yield break;
            var breaker=World.MainBreaker;var landing=World.Basement.GetComponentsInChildren<Collider>().FirstOrDefault(c=>c.name=="Turn landing");
            var breakerBounds=TesterLatestBounds(breaker.transform);
            if(TesterCaptureCheck(landing!=null&&World.Points.ContainsKey("map"),"Stair landing and expedition map are present for placement verification"))
            {
                var mapBounds=TesterLatestBounds(World.Points["map"].transform);var landingBounds=landing.bounds;
                float distance=Vector2.Distance(new Vector2(breakerBounds.center.x,breakerBounds.center.z),new Vector2(landingBounds.center.x,landingBounds.center.z));
                TesterCaptureCheck(distance<3f&&breakerBounds.min.y>landingBounds.max.y+.3f&&breakerBounds.center.y<landingBounds.max.y+2.7f,"Breaker enclosure is mounted above the upper stair landing");
                TesterCaptureCheck(!breakerBounds.Intersects(mapBounds)&&Vector3.Distance(breakerBounds.center,mapBounds.center)>1f,"Breaker enclosure does not intersect or conceal the expedition map");
                testerCaptureCounts["latest_breaker_bounds"]=AfterTheKnock.C.Obj("stairs_distance",distance,"map_distance",Vector3.Distance(breakerBounds.center,mapBounds.center));
            }
            CloseModal();World.FocusPointForCapture("main_breaker");yield return null;Physics.SyncTransforms();
            bool ray=Physics.Raycast(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)),out var hit,2.7f);
            TesterCaptureCheck(ray&&hit.collider.GetComponentInParent<ShelterPoint>()?.Id=="main_breaker","First-person ray selects the enclosure at the upper stairs");
            yield return TesterCaptureFrame("latest_breaker_at_stairs");SelectObject("main_breaker");yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("main_breaker"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string resources=Json.Stringify(Map(Get(Model.State,"resources")));
            TesterCaptureCheck(Float(Model.MainBreakerSnapshot(),"cover")<.01f&&Float(Model.MainBreakerSnapshot(),"lever")<.01f,"Direct latest breaker starts closed and disconnected");
            if(!TesterCaptureCheck(BreakerPointerMove("cover",.46f),"Real pointer drags the breaker cover halfway"))yield break;
            TesterCaptureCheck(Math.Abs(Float(Model.MainBreakerSnapshot(),"cover")-.46f)<.015,"Partial cover gesture is recorded without opening the lever");
            yield return TesterCaptureLatestFeedback("main_breaker");
            if(!TesterCaptureCheck(BreakerPointerMove("cover",1),"Real pointer completes the cover opening"))yield break;
            yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(Float(Model.MainBreakerSnapshot(),"cover")>.99f,"Breaker cover reaches its full travel");
            yield return TesterCaptureFrame("latest_breaker_cover_open");
            if(!TesterCaptureCheck(BreakerPointerMove("lever",1),"Real pointer raises the insulated breaker lever"))yield break;
            yield return new WaitForSecondsRealtime(.6f);
            TesterCaptureCheck(FirstDaysSystem.PowerOn(Model.State)&&ActualGeneratorPower()>.5f&&World.Lighting.GeneratorLightLevel>.5f&&World.Basement.HasPower,"Connected lever turns on actual house and basement lighting");
            yield return TesterCaptureFrame("latest_breaker_lights_on");
            if(!TesterCaptureCheck(BreakerPointerMove("lever",-1),"Reverse real pointer drag disconnects the lever"))yield break;
            yield return new WaitForSecondsRealtime(.6f);
            TesterCaptureCheck(!FirstDaysSystem.PowerOn(Model.State)&&ActualGeneratorPower()<.01f&&World.Lighting.GeneratorLightLevel<.05f&&!World.Basement.HasPower&&Bool(Map(Get(Model.State,"flags")),"generator_started"),"Disconnected lever turns off electric lighting while the generator engine remains available");
            yield return TesterCaptureFrame("latest_breaker_lights_off");
            if(!TesterCaptureCheck(BreakerPointerMove("cover",-1),"Reverse real pointer drag closes the cover"))yield break;
            TesterCaptureCheck(Float(Model.MainBreakerSnapshot(),"cover")<.01f&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&Json.Stringify(Map(Get(Model.State,"resources")))==resources,"All breaker gestures preserve game time, energy and supplies");
            testerCaptureCounts["latest_breaker_drags"]=5;
        }

        IEnumerator TesterCaptureLatestCisternHeldResume()
        {
            testerCaptureContext="latest/cistern-held-lid-resume";LaunchTesterScenario("latest","cistern");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("cistern"))yield break;
            var input=CisternInput("lid");var pointer=CisternPointer(input);
            if(!TesterCaptureCheck(input!=null&&pointer!=null,"Cistern lid has an actual visible pointer target before the interrupted drag"))yield break;
            int commits=0;float committedValue=-1;var originalCommit=input.Commit;
            input.Commit=value=>{commits++;committedValue=value;originalCommit?.Invoke(value);};
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            pointer.position+=Vector2.up*.42f*Mathf.Max(70,Screen.height*.18f);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
            var preview=input.Mechanism.Lid.localRotation;
            TesterCaptureCheck(input.PointerActivated&&input.Mechanism.Previewing&&Math.Abs(input.Value-.42f)<.01f&&commits==0&&Float(Model.CisternInspectionSnapshot(),"lid")<.01f,"Held lid gesture previews .42 without committing before F2");
            yield return TesterCaptureLatestFeedback("cistern",()=>{
                input.OnPointerUp(pointer);
                TesterCaptureCheck(!Input.GetMouseButton(0)&&commits==0&&input.Mechanism.Previewing&&input.Mechanism.Lid.localRotation==preview&&Float(Model.CisternInspectionSnapshot(),"lid")<.01f,"Mouse release during feedback does not commit or alter the captured lid preview");
            });
            yield return null;yield return null;
            TesterCaptureCheck(commits==1&&Math.Abs(committedValue-.42f)<.01f&&Math.Abs(Float(Model.CisternInspectionSnapshot(),"lid")-.42f)<.01f&&!input.Mechanism.Previewing&&Quaternion.Angle(input.Mechanism.Lid.localRotation,preview)<.05f,"After resuming, the released cistern lid finishes the same preview exactly once");
            yield return new WaitForSecondsRealtime(.15f);
            TesterCaptureCheck(commits==1&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"Resumed lid remains settled without duplicate commits or a water-check shortcut");
            testerCaptureCounts["latest_cistern_resume_commits"]=commits;
        }

        IEnumerator TesterCaptureLatestCistern()
        {
            testerCaptureContext="latest/cistern-physical-inspection";LaunchTesterScenario("latest","cistern");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("cistern")||!TesterCaptureCheck(World.Cistern!=null&&CisternInput("lid")!=null&&CisternInput("water")!=null,"Latest cistern opens the real lid and visible-water controls"))yield break;
            var originalCamera=itemEyePosition;var originalRotation=itemEyeRotation;float originalFov=itemEyeFov;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            TesterCaptureCheck(Float(Model.CisternInspectionSnapshot(),"lid")<.01f&&Float(Model.CisternInspectionSnapshot(),"progress")<.01f&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"Direct cistern starts with a closed lid and no completed observation");
            TesterCaptureCheck(!CisternPointerObserve(.8f)&&!Model.Perform("opening_check_water").Ok,"Closed metal lid blocks a water hold and the textual water-check shortcut");
            yield return TesterCaptureFrame("latest_cistern_closed");
            if(!TesterCaptureCheck(CisternPointerMove(.42f),"Real pointer lifts the cistern lid to a partial position"))yield break;
            TesterCaptureCheck(Math.Abs(Float(Model.CisternInspectionSnapshot(),"lid")-.42f)<.01f&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"Partial lid is recorded without observing hidden water");
            yield return TesterCaptureLatestFeedback("cistern");
            yield return TesterCaptureFrame("latest_cistern_partial");
            if(!TesterCaptureCheck(CisternPointerMove(1f),"Real pointer opens the cistern lid to expose the water"))yield break;
            yield return new WaitForSecondsRealtime(.15f);
            if(!TesterCaptureCheck(CisternPointerObserve(.3f),"Real visible-water pointer records an interrupted hold"))yield break;
            float progress=Float(Model.CisternInspectionSnapshot(),"progress");
            TesterCaptureCheck(Float(Model.CisternInspectionSnapshot(),"lid")>.99f&&progress>.2f&&progress<.6f&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"Open cistern preserves partial water observation before the story action");
            yield return TesterCaptureFrame("latest_cistern_open");
            CloseModal();
            TesterCaptureCheck(World.Eye.transform.position==originalCamera&&World.Eye.transform.rotation==originalRotation&&Math.Abs(World.Eye.fieldOfView-originalFov)<.001f,"Closing cistern restores the exact approach camera");
            TesterCaptureCheck(Math.Abs(Float(Model.CisternInspectionSnapshot(),"progress")-progress)<.001f&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"Closing an interrupted water hold keeps its progress without committing the check");
            SelectObject("cistern");yield return new WaitForSecondsRealtime(.15f);
            if(!TesterCapturePanel("cistern")||!TesterCaptureCheck(CisternPointerObserve(.55f),"Reopened cistern resumes its real water hold to completion"))yield break;
            int entries=List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_cistern_check");
            TesterCaptureCheck(Bool(Model.CisternInspectionSnapshot(),"checked")&&Bool(Map(Get(Model.State,"flags")),"opening_water_checked")&&entries==1&&OpeningSystem.NextStep(Model.State)=="fuel","Completed visible-water hold executes the existing opening water check exactly once");
            yield return TesterCaptureFrame("latest_cistern_checked");
            TesterCaptureCheck(!CisternPointerObserve(.8f)&&Model.Perform("opening_check_water").Ok&&List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_cistern_check")==1,"Repeated physical and story requests do not duplicate the completed water-check entry");
            if(!TesterCaptureCheck(CisternPointerMove(-1f),"Reverse real pointer closes the checked cistern lid"))yield break;
            CloseModal();SelectObject("cistern");yield return new WaitForSecondsRealtime(.15f);
            TesterCaptureCheck(Float(Model.CisternInspectionSnapshot(),"lid")<.01f&&Bool(Model.CisternInspectionSnapshot(),"checked")&&List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_cistern_check")==1,"Reopening the closed cistern keeps its completed inspection without a second commit");
            TesterCaptureCheck(Int(Model.State,"minute")==minute&&Model.Energy==energy&&Json.Stringify(Map(Get(Model.State,"resources")))==stock,"All cistern gestures, observation, feedback and reopening spend no time, energy or supplies");
            testerCaptureCounts["latest_cistern"]=1;
        }

        bool TesterCaptureLatestWood(string scenario)
        {
            if(!TesterCapturePanel("npc"))return false;
            var graphics=modalUI.GetComponentsInChildren<DialogueWoodPanelGraphic>();
            bool loaded=graphics.Length>=2&&graphics.Any(g=>g.Frame)&&graphics.Any(g=>!g.Frame)&&graphics.All(g=>g.mainTexture!=null&&g.mainTexture!=Texture2D.whiteTexture&&g.mainTexture.width>=32);
            TesterCaptureCheck(loaded,"Latest "+scenario+" loads both genuine wood textures and a hollow carved frame");
            var panel=modalUI.GetComponentInChildren<ConversationPanelLayout>();
            if(!TesterCaptureCheck(panel!=null&&typingLine!=null,"Latest wood card uses the current fitted dialogue layout"))return false;
            RefreshConversationTextFit();Canvas.ForceUpdateCanvases();panel.Refresh(true);
            var bounds=ConversationPanelLayout.ScreenBoundsOf(panel.GetComponent<RectTransform>());
            TesterCaptureCheck(bounds.xMin>=Screen.width*.46f&&bounds.xMax<=Screen.width+1&&bounds.yMin>=-1&&bounds.yMax<=Screen.height+1,"Fitted wood card stays within the right reading area");
            TesterCaptureLatestVisibleContent(panel,scenario);
            var portrait=modalUI.GetComponentsInChildren<Image>().FirstOrDefault(i=>i.name=="Conversation illustration");
            if(TesterCaptureCheck(portrait!=null&&portrait.sprite!=null&&ActivePortraitMotion,"Latest card uses the real animated character portrait"))
            {
                var character=ConversationPanelLayout.ScreenBoundsOf(portrait.rectTransform);
                TesterCaptureCheck(character.height>=Screen.height*.82f&&character.width>=Screen.width*.4f&&character.xMax<bounds.xMin,"Large character occupies the left side without covering the wooden card");
            }
            TesterCaptureCheck(typingLine.font!=null&&typingLine.font==Resources.Load<Font>("Fonts/PTSerif")&&typingLine.color.r>.65f&&typingLine.color.g>.6f,"Wooden dialogue uses the current readable book font and paper ink");
            return loaded;
        }

        static bool TesterLatestContains(Rect container,Rect item,float tolerance=2)
        {return item.xMin>=container.xMin-tolerance&&item.xMax<=container.xMax+tolerance&&item.yMin>=container.yMin-tolerance&&item.yMax<=container.yMax+tolerance;}

        static bool TesterLatestGlyphBounds(Text label,out Rect bounds)
        {
            bounds=default;
            if(label.font==null||string.IsNullOrWhiteSpace(label.text))return false;
            label.cachedTextGenerator.Populate(label.text,label.GetGenerationSettings(label.rectTransform.rect.size));
            var vertices=label.cachedTextGenerator.verts;float units=1/label.pixelsPerUnit;
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);bool visible=false;
            // Match Text.OnPopulateMesh geometry. Empty/degenerate quads occupy no
            // pixels; a paragraph's reserved tallest-page LayoutElement is not ink.
            for(int offset=0;offset+3<vertices.Count;offset+=4)
            {
                var quadMin=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var quadMax=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                for(int corner=0;corner<4;corner++)
                {
                    var local=vertices[offset+corner].position*units;
                    var point=RectTransformUtility.WorldToScreenPoint(null,label.rectTransform.TransformPoint(local));
                    quadMin=Vector2.Min(quadMin,point);quadMax=Vector2.Max(quadMax,point);
                }
                if(quadMax.x-quadMin.x<.01f||quadMax.y-quadMin.y<.01f)continue;
                visible=true;min=Vector2.Min(min,quadMin);max=Vector2.Max(max,quadMax);
            }
            if(visible)bounds=Rect.MinMaxRect(min.x,min.y,max.x,max.y);return visible;
        }

        void TesterCaptureLatestVisibleContent(ConversationPanelLayout panel,string scenario)
        {
            var root=panel.GetComponent<RectTransform>();var viewport=root.Find("Reading viewport") as RectTransform;var footer=root.Find("Conversation fixed footer") as RectTransform;
            if(!TesterCaptureCheck(viewport!=null&&footer!=null,"Wood card exposes its reading viewport and separate fixed footer"))return;
            var reading=ConversationPanelLayout.ScreenBoundsOf(viewport);var footerBounds=ConversationPanelLayout.ScreenBoundsOf(footer);
            // Wood has no clipping mask. Its reserve includes a gap above the fixed
            // footer, so that gap may contain a hit target without clipping ink or
            // overlapping the footer. A masked viewport keeps its actual clip edge.
            bool masked=viewport.GetComponent<RectMask2D>()!=null||viewport.GetComponent<Mask>()!=null;
            if(!masked)reading.yMin=Mathf.Max(ConversationPanelLayout.ScreenBoundsOf(root).yMin,footerBounds.yMax);
            var readingInk=reading;
            if(!masked)
            {
                // The viewport's 32-unit inset positions the text pen. A glyph's
                // bearing may extend into that padding because wood has no mask.
                // Keep actual ink inside the carved frame's 16-unit inner edge.
                var card=ConversationPanelLayout.ScreenBoundsOf(root);float frameInset=16*Mathf.Abs(root.lossyScale.x);
                readingInk.xMin=card.xMin+frameInset;readingInk.xMax=card.xMax-frameInset;
            }
            int textCount=0,buttonCount=0;var failures=new List<object>();
            foreach(var label in root.GetComponentsInChildren<Text>().Where(t=>t.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(t.text)))
            {
                bool fixedFooter=label.transform.IsChildOf(footer);var allowed=fixedFooter?footerBounds:readingInk;
                if(!TesterLatestGlyphBounds(label,out var ink)){failures.Add(AfterTheKnock.C.Obj("kind","text","name",label.name,"reason","no rendered glyph geometry"));continue;}
                textCount++;
                if(!TesterLatestContains(allowed,ink))failures.Add(AfterTheKnock.C.Obj("kind","text","name",label.name,"left",ink.xMin,"right",ink.xMax,"bottom",ink.yMin,"top",ink.yMax,"allowed_left",allowed.xMin,"allowed_right",allowed.xMax,"allowed_bottom",allowed.yMin,"allowed_top",allowed.yMax));
            }
            foreach(var button in root.GetComponentsInChildren<Button>().Where(b=>b.gameObject.activeInHierarchy))
            {
                buttonCount++;var allowed=button.transform.IsChildOf(footer)?footerBounds:reading;
                var target=ConversationPanelLayout.ScreenBoundsOf(button.GetComponent<RectTransform>());
                if(!TesterLatestContains(allowed,target))failures.Add(AfterTheKnock.C.Obj("kind","button","name",button.name,"left",target.xMin,"right",target.xMax,"bottom",target.yMin,"top",target.yMax,"allowed_left",allowed.xMin,"allowed_right",allowed.xMax,"allowed_bottom",allowed.yMin,"allowed_top",allowed.yMax));
            }
            testerCaptureCounts["latest_wood_bounds_"+scenario]=AfterTheKnock.C.Obj("layout_reserve_overflow",panel.ContentOverflow,"reserved_content_height",LayoutUtility.GetPreferredHeight(modalBody),"content_capacity",panel.AvailableContentHeight,"visible_texts",textCount,"visible_buttons",buttonCount,"masked",masked,"clipped",failures);
            TesterCaptureCheck(textCount>0&&buttonCount>0&&failures.Count==0,"Every rendered wood-card text and active button stays visible, within its reading area and clear of the fixed footer: "+Json.Stringify(failures));
        }

        IEnumerator TesterCaptureLatestDialogue()
        {
            testerCaptureContext="latest/dialogue-short";LaunchTesterScenario("latest","dialogue_short");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);CompleteTyping();yield return null;
            if(!TesterCaptureLatestWood("short"))yield break;
            float shortHeight=ConversationPanelLayout.ScreenBoundsOf(modalUI.GetComponentInChildren<ConversationPanelLayout>().GetComponent<RectTransform>()).height;
            int shortLength=dialogueSource.Length;
            TesterCaptureCheck(dialoguePages.Count==1&&!DialogueHasNext,"Actual short reply fits into one wooden card");
            yield return TesterCaptureFrame("latest_dialogue_short");

            testerCaptureContext="latest/dialogue-long";LaunchTesterScenario("latest","dialogue_long");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.25f);RefreshConversationTextFit();CompleteTyping();yield return null;
            if(!TesterCaptureLatestWood("long"))yield break;
            float longHeight=ConversationPanelLayout.ScreenBoundsOf(modalUI.GetComponentInChildren<ConversationPanelLayout>().GetComponent<RectTransform>()).height;
            var authored=TesterCatalog.Texts(TesterContent).FirstOrDefault(e=>Str(e,"id")==testerSelectedTextId);
            TesterCaptureCheck(authored!=null&&Str(authored,"text")==dialogueSource,"Long fixture uses its complete current authored text rather than repeated filler");
            TesterCaptureCheck(dialogueSource.Length>shortLength&&longHeight>shortHeight+20,"Wood card grows to fit the longer authored reply");
            if(!TesterCaptureCheck(dialoguePages.Count>1&&DialogueHasNext&&dialogueNext!=null&&dialogueNext.gameObject.activeInHierarchy,"Long current dialogue exposes actual fitted pages and the next-page control"))yield break;
            yield return TesterCaptureFrame("latest_dialogue_long");
            yield return TesterCaptureLatestFeedback("dialogue_long");
            int previous=dialoguePage;var next=dialogueNext;
            TesterCaptureCheck(CaptureClick(next.gameObject),"Real pointer click advances the long wooden dialogue");
            yield return null;CompleteTyping();yield return null;
            TesterCaptureCheck(dialoguePage==previous+1&&CurrentDialogueText==(WoodConversationSurface?dialoguePages[dialoguePage].Trim():dialoguePages[dialoguePage]),"Next-page click shows the next complete authored page");
            TesterCaptureLatestVisibleContent(modalUI.GetComponentInChildren<ConversationPanelLayout>(),"next_page");
            yield return TesterCaptureFrame("latest_dialogue_next_page");

            testerCaptureContext="latest/dialogue-hover";LaunchTesterScenario("latest","dialogue_topics");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);CompleteTyping();yield return null;
            var other=CaptureButton("Choice: Другие темы");
            if(other!=null){TesterCaptureCheck(CaptureClick(other.gameObject),"Real pointer opens other authored conversation topics");yield return null;CompleteTyping();yield return null;}
            var answer=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Conversation question: ",StringComparison.Ordinal)&&b.IsInteractable());
            if(!TesterCaptureCheck(answer!=null,"Latest topics expose a real authored question button"))yield break;
            var knot=answer.GetComponentsInChildren<Image>().FirstOrDefault(i=>i.name=="Conversation answer knot");
            if(!TesterCaptureCheck(knot!=null,"Authored answer has the current hover diamond"))yield break;
            UIEventSystem.current.SetSelectedGameObject(null);
            var pointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,answer.GetComponent<RectTransform>().TransformPoint(answer.GetComponent<RectTransform>().rect.center))};
            ExecuteEvents.Execute(answer.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.14f);
            TesterCaptureCheck(knot.color.a<.05f,"Dialogue diamond is hidden before hovering the answer");
            var hits=new List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            TesterCaptureCheck(hits.Count>0&&(hits[0].gameObject==answer.gameObject||hits[0].gameObject.transform.IsChildOf(answer.transform)),"Authored answer occupies a real reachable pointer target");
            ExecuteEvents.Execute(answer.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.14f);
            TesterCaptureCheck(knot.color.a>.8f&&answer.GetComponent<Image>().color.a<.01f,"Hover reveals the diamond while preserving the current plain-text answer style");
            yield return TesterCaptureFrame("latest_dialogue_hover");
            ExecuteEvents.Execute(answer.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.14f);
            TesterCaptureCheck(knot.color.a<.05f,"Leaving the answer removes the hover diamond");
            testerCaptureCounts["latest_dialogue"]=3;
        }

        IEnumerator TesterCaptureLatestFeedback(string id,Action whilePaused=null)
        {
            string originalContext=testerCaptureContext;testerCaptureContext="latest/feedback/"+id;
            var source=modalUI;var line=typingLine;string text=CurrentDialogueText,full=dialogueSource;int page=dialoguePage;
            string state=Json.Stringify(Model.State);string focus=FocusId,panel=modalKind;
            var position=World.Eye.transform.position;var rotation=World.Eye.transform.rotation;float fov=World.Eye.fieldOfView;
            var button=testerToolbar.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Choice: Замечание · F2");
            if(!TesterCaptureCheck(button!=null&&CaptureClick(button.gameObject),"Latest scene opens the real F2 feedback control"))yield break;
            yield return new WaitForSecondsRealtime(.35f);
            whilePaused?.Invoke();
            TesterCaptureCheck(TesterFeedbackActive&&!enabled&&ReferenceEquals(modalUI,source)&&Json.Stringify(Model.State)==state&&CurrentDialogueText==text&&dialoguePage==page,"Latest feedback freezes the exact live scene, unfinished controls and dialogue page");
            testerFeedbackComment.text="QA: latest/"+id;var area=new Rect(.25f,.25f,.35f,.3f);
            testerFeedbackRegion.OnPointerDown(new PointerEventData(UIEventSystem.current){button=PointerEventData.InputButton.Left,position=TesterLatestFeedbackPoint(area.min)});
            testerFeedbackRegion.OnPointerUp(new PointerEventData(UIEventSystem.current){button=PointerEventData.InputButton.Left,position=TesterLatestFeedbackPoint(area.max)});
            var save=testerFeedbackUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Choice: Сохранить и продолжить");
            if(!TesterCaptureCheck(save!=null&&CaptureClick(save.gameObject),"Latest feedback saves through its actual resume button"))yield break;
            TesterCaptureCheck(!TesterFeedbackActive&&enabled&&ReferenceEquals(modalUI,source)&&ReferenceEquals(typingLine,line)&&CurrentDialogueText==text&&dialoguePage==page&&Json.Stringify(Model.State)==state,"Saving latest feedback resumes the same live UI and exact model without reloading its fixture");
            TesterCaptureCheck(World.Eye.transform.position==position&&World.Eye.transform.rotation==rotation&&World.Eye.fieldOfView==fov,"Latest feedback returns to the exact camera pose");
            string reportPath=TesterLastFeedbackPath;
            if(TesterCaptureCheck(File.Exists(reportPath),"Latest feedback produces an actual report file"))
            {
                var report=Map(Json.Parse(File.ReadAllText(reportPath)));var context=Map(Get(report,"context"));
                TesterCaptureCheck(Str(context,"tester_category")=="latest"&&Str(context,"tester_id")==id&&Str(context,"modal_kind")==panel&&Str(context,"focus_id")==focus&&Json.Stringify(Get(report,"state_snapshot"))==state,"Latest report retains original scenario, focus, panel and complete state");
                TesterCaptureCheck(Str(report,"full_dialogue_text")==full||line==null,"Latest dialogue report retains the full source beyond the current page");
                TesterCaptureFeedbackImages(Str(report,"screenshot_path"),Str(report,"annotated_path"),area);
                testerCaptureCounts["latest_feedback_"+id]=reportPath;
            }
            yield return null;testerCaptureContext=originalContext;
        }
        Vector2 TesterLatestFeedbackPoint(Vector2 normalized)
        {
            var image=testerFeedbackUI.GetComponentsInChildren<RawImage>().First(i=>i.name=="Tester feedback screenshot");var rect=image.rectTransform.rect;
            return RectTransformUtility.WorldToScreenPoint(null,image.rectTransform.TransformPoint(new Vector3(rect.xMin+rect.width*normalized.x,rect.yMin+rect.height*normalized.y)));
        }
    }
}
