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
        PointerEventData PrayerPagePointer(RoomPrayerBook book,bool right)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            var input=modalUI==null?null:modalUI.GetComponentsInChildren<PrayerBookInput>().SingleOrDefault(i=>i.name=="Prayer book physical page input");
            if(input==null)return null;
            var page=right?book.RightPage:book.LeftPage;var rect=input.GetComponent<RectTransform>();
            var uv=roomStage.Eye.WorldToViewportPoint(page.GetComponent<Renderer>().bounds.center);
            var world=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));
            var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,world),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0||hits[0].gameObject!=input.gameObject||input.Pick(pointer.position)!=page){Debug.Log("PRAYER_BOOK_POINTER_MISS: "+page.Label+" uv="+uv+" hit="+(hits.Count>0?hits[0].gameObject.name:"none"));return null;}
            return pointer;
        }
        bool PrayerPageClick(RoomPrayerBook book,bool right)
        {
            var pointer=PrayerPagePointer(book,right);if(pointer==null)return false;
            var input=modalUI.GetComponentInChildren<PrayerBookInput>();
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);return true;
        }
        IEnumerator PrayerBookFrame(string dir,string name)
        {Capture(Path.Combine(dir,name+".png"));yield return new WaitForEndOfFrame();yield return null;}
        void PrayerBookStageFrame(string dir,string name)
        {
            // F2 hides the live canvas. Render its unchanged room camera directly while the leaf is frozen.
            var previous=RenderTexture.active;Texture2D pixels=null;
            try{roomStage.Eye.Render();RenderTexture.active=roomStage.Texture;pixels=new Texture2D(roomStage.Texture.width,roomStage.Texture.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(dir,name+".png"),pixels.EncodeToPNG());}
            finally{RenderTexture.active=previous;if(pixels!=null)Destroy(pixels);}
        }
        static string PrayerPageText(RoomObjectTarget target){return target.GetComponentInChildren<TextMesh>().text;}
        IEnumerator PrayerBookSettled(RoomPrayerBook book)
        {float deadline=Time.unscaledTime+3;while(book!=null&&book.IsTurning&&Time.unscaledTime<deadline)yield return null;}
        IEnumerator CapturePrayerBook(string dir)
        {
            Directory.CreateDirectory(dir);yield return new WaitForSecondsRealtime(.15f);
            if(!CaptureCheck(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")>=0,"Prayer-book QA requires isolated -captureDir profile"))yield break;
            // Enable the real Tester pause in this isolated acceptance run. No feedback is saved.
            if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>();
            Model.NewGame();Model.Perform("opening_start",Payload("manual_cycle",true));
            var flags=Map(Get(Model.State,"flags"));flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;
            foreach(var flag in new[]{"guide_read_rest","guide_read_watch","guide_read_radio","guide_read_window","opening_vera","generator_started","first_night_generator_failed","opening_radio","opening_sky","opening_ration","opening_prepared","opening_neighbor_greeted","opening_water_checked","opening_fuel_checked","opening_arrival_reported","window_closed","neighbor_closed","night_preparation_fuel_done","night_preparation_rations_done"})flags[flag]=true;
            flags["cycle_phase"]="evening";Model.State["minute"]=1080;BeginGame();OpenRoom("bedroom");OpenPrayerBook();
            var book=roomStage.PrayerBook;yield return PrayerBookSettled(book);
            if(!CaptureCheck(book!=null&&book.IsOpen&&!book.IsTurning&&book.PageIndex==0,"Open held book settles on first prayer"))yield break;
            double energy=Model.Energy;int minute=Int(Model.State,"minute");
            yield return PrayerBookFrame(dir,"01_open_first");
            if(!CaptureCheck(PrayerPageClick(book,true),"Real pointer selects first right page"))yield break;
            // Extra screen clicks cannot duplicate the automatic sequence or its completion.
            var input=modalUI.GetComponentInChildren<PrayerBookInput>();var pointer=PrayerPagePointer(book,true);
            for(int click=0;click<5;click++)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            var hinge=book.TurningLeaf;var front=hinge.Find("Turning prayer leaf front text").GetComponent<Renderer>();var reverse=hinge.Find("Turning prayer leaf back text").GetComponent<Renderer>();
            Debug.Log("PRAYER_BOOK_TURN_BEGIN: frameDelta="+Time.unscaledDeltaTime+" angle="+hinge.localEulerAngles.z+" page="+book.PageIndex+" turning="+book.IsTurning);
            if(!CaptureCheck(book.IsTurning&&book.PageIndex==0&&Quaternion.Angle(Quaternion.identity,hinge.localRotation)<.001f,"A new page turn starts at zero elapsed even after an expensive pre-click frame"))yield break;
            float deadline=Time.unscaledTime+3;
            while(book.IsTurning&&hinge.localEulerAngles.z<30&&Time.unscaledTime<deadline)yield return null;
            if(!CaptureCheck(book.IsTurning&&book.PageIndex==0&&hinge.localEulerAngles.z<90&&front.enabled&&!reverse.enabled&&PrayerPageText(book.RightPage).Contains("О ТЕХ, КТО РЯДОМ"),"Front leaf phase exposes second prayer without mirrored reverse text"))yield break;
            var angle=hinge.localRotation;var state=Json.Stringify(Model.State);var source=modalUI;
            OpenTesterFeedback();PrayerBookStageFrame(dir,"02_forward_front");yield return new WaitForSecondsRealtime(.24f);
            if(!CaptureCheck(TesterFeedbackActive&&book.IsTurning&&Quaternion.Angle(angle,hinge.localRotation)<.001f&&ReferenceEquals(source,modalUI)&&Json.Stringify(Model.State)==state,"Real Tester F2 freezes the same mid-turn leaf and model"))yield break;
            CloseTesterFeedback();deadline=Time.unscaledTime+3;
            while(book.IsTurning&&hinge.localEulerAngles.z<110&&Time.unscaledTime<deadline)yield return null;
            if(!CaptureCheck(book.IsTurning&&hinge.localEulerAngles.z>=110&&!front.enabled&&reverse.enabled,"Only readable reverse text is visible after crossing the spine"))yield break;
            angle=hinge.localRotation;OpenTesterFeedback();PrayerBookStageFrame(dir,"03_forward_reverse");yield return new WaitForSecondsRealtime(.20f);
            if(!CaptureCheck(TesterFeedbackActive&&book.IsTurning&&Quaternion.Angle(angle,hinge.localRotation)<.001f,"Reverse phase remains frozen during its actual stage screenshot"))yield break;
            CloseTesterFeedback();deadline=Time.unscaledTime+3;
            while(book.PageIndex==0&&book.IsTurning&&Time.unscaledTime<deadline)yield return null;
            if(!CaptureCheck(book.PageIndex==1&&book.IsTurning&&Model.Phase()=="Вечер"&&Model.Energy==energy,"One click automatically starts the next page while rapid clicks do not duplicate completion"))yield break;
            yield return PrayerBookFrame(dir,"04_second_settled");
            if(!CaptureCheck(book.IsTurning,"Book is genuinely in its automatic sequence when put down"))yield break;
            CloseModal();yield return new WaitForSecondsRealtime(.67f);
            if(!CaptureCheck(!book.IsOpen&&!book.IsTurning&&book.PageIndex==0&&Model.Phase()=="Вечер"&&Model.Energy==energy&&Int(Model.State,"minute")==minute&&!book.RightPage.GetComponent<Collider>().enabled,"Closing mid-turn cancels without phase/time/energy commit or stale page collider"))yield break;
            OpenPrayerBook();book=roomStage.PrayerBook;yield return PrayerBookSettled(book);
            if(!CaptureCheck(book.PageIndex==0&&PrayerPageText(book.RightPage).Contains("ВЕЧЕРНЯЯ МОЛИТВА"),"Reopening starts with the first prayer and restored targets"))yield break;
            if(!CaptureCheck(PrayerPageClick(book,true),"One right-page click restarts the entire automatic sequence after reopening"))yield break;
            deadline=Time.unscaledTime+4;while(book.IsTurning&&book.PageIndex<2&&Time.unscaledTime<deadline)yield return null;
            if(!CaptureCheck(book.PageIndex==2&&book.IsOpen&&book.IsTurning&&Model.Phase()=="Вечер"&&PrayerPageText(book.RightPage).Contains("ПЕРЕД НОЧЬЮ"),"The automatic sequence visibly reaches the final prayer before transitioning to night"))yield break;
            yield return PrayerBookFrame(dir,"05_last_prayer");
            yield return PrayerBookSettled(book);yield return null;
            string finishedState=Json.Stringify(Model.State);book.RightPage.Click();book.LeftPage.Click();
            if(!CaptureCheck(Model.Phase()=="Ночь"&&!book.IsOpen&&Json.Stringify(Model.State)==finishedState,"Read-book Opening action completes once; repeated closed-page clicks are inert"))yield break;
            yield return PrayerBookFrame(dir,"06_completed_night");
            Debug.Log("PRAYER_BOOK_PLAYER_OK: one real right-page pointer starts automatic multiple page turns and once-only night completion, separate two-sided leaf, rapid clicks, F2 freeze/resume, mid-close/reopen; isolated profile");
            File.WriteAllText(Path.Combine(dir,"result.json"),"{\"ok\":true,\"captures\":6,\"testerPause\":true,\"isolatedProfile\":true}");Application.Quit();
        }
    }
}
