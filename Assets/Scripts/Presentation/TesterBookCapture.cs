using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator TesterCaptureLatestBook()
        {
            testerCaptureContext="latest/prayer-book-physical-reading";
            LaunchTesterScenario("latest","prayer_book");testerCaptureScenarios++;
            var stage=roomStage;var book=stage==null?null:stage.PrayerBook;
            if(!TesterCaptureCheck(stage!=null&&stage.RoomId=="bedroom"&&book!=null&&modalKind=="prayer_book","Latest prayer book opens its actual bedroom reading surface"))yield break;
            yield return PrayerBookSettled(book);
            if(!TesterCaptureCheck(book.IsOpen&&!book.IsTurning&&book.PageIndex==0&&book.PageCount==3&&Model.TimeCycleEnabled&&Model.Phase()=="Вечер","Latest prayer book begins with the untouched first of three real prayers"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;
            string stock=Json.Stringify(Map(Get(Model.State,"resources")));

            // The fixture opens real reading. Put it down to record the actual book on the bed,
            // then reopen through the existing room pointer rather than a test-only activation.
            CloseModal();yield return null;
            TesterCaptureCheck(ReferenceEquals(stage,roomStage)&&!book.IsOpen&&!book.IsTurning&&book.PageIndex==0&&book.Book.GetComponent<Collider>().enabled&&!book.RightPage.GetComponent<Collider>().enabled,"Putting the prayer book down restores the same closed physical book and its collider");
            yield return TesterCaptureFrame("latest_book_closed");
            if(!TesterCaptureCheck(CapturePhysicalObject("Молитвенник"),"Real room pointer opens the prayer book resting on the bed"))yield break;
            yield return PrayerBookSettled(book);
            if(!TesterCaptureCheck(modalKind=="prayer_book"&&book.IsOpen&&!book.IsTurning&&book.PageIndex==0&&PrayerPageText(book.RightPage).Contains("ВЕЧЕРНЯЯ МОЛИТВА"),"Physical book opens the first readable prayer through the production reading input"))yield break;
            var input=modalUI.GetComponentInChildren<PrayerBookInput>();
            if(!TesterCaptureCheck(input!=null&&ReferenceEquals(input.Stage,stage),"Reading uses the existing PrayerBookInput and the same RoomStage"))yield break;
            yield return TesterCaptureFrame("latest_book_open");

            var completionField=typeof(RoomPrayerBook).GetField("complete",BindingFlags.Instance|BindingFlags.NonPublic);
            if(!TesterCaptureCheck(completionField!=null,"The real reading completion callback can be counted without replacing its story action"))yield break;
            var complete=(Action)completionField.GetValue(book);int completions=0;
            if(!TesterCaptureCheck(complete!=null,"The physical book retains its actual read_book completion callback"))yield break;
            completionField.SetValue(book,new Action(()=>{completions++;complete();}));
            var pointer=PrayerPagePointer(book,true);
            if(!TesterCaptureCheck(pointer!=null,"Real first right-page pointer reaches the page collider through the reading surface"))yield break;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            for(int click=0;click<5;click++)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            var hinge=book.TurningLeaf;
            if(!TesterCaptureCheck(hinge!=null&&book.IsTurning&&book.PageIndex==0&&completions==0&&Quaternion.Angle(Quaternion.identity,hinge.localRotation)<.001f,"A right click starts one separate leaf at zero elapsed; rapid clicks cannot skip prayers"))yield break;
            var front=hinge.Find("Turning prayer leaf front text").GetComponent<Renderer>();
            var reverse=hinge.Find("Turning prayer leaf back text").GetComponent<Renderer>();
            float deadline=Time.unscaledTime+3;
            while(book.IsTurning&&hinge.localEulerAngles.z<30&&Time.unscaledTime<deadline)yield return null;
            if(!TesterCaptureCheck(book.IsTurning&&book.PageIndex==0&&hinge.localEulerAngles.z<90&&front.enabled&&!reverse.enabled&&PrayerPageText(book.RightPage).Contains("О ТЕХ, КТО РЯДОМ"),"The moving front leaf reveals the next prayer while hiding mirrored reverse ink"))yield break;
            var angle=hinge.localRotation;var position=book.transform.position;var rotation=book.transform.rotation;
            var cameraPosition=stage.Eye.transform.position;var cameraRotation=stage.Eye.transform.rotation;
            string lowerPrayer=PrayerPageText(book.RightPage);
            yield return TesterCaptureLatestFeedback("prayer_book",()=>{
                // A stray page click during the feedback overlay must remain harmless.
                input.OnPointerClick(pointer);book.RightPage.Click();
                TesterCaptureCheck(book.IsOpen&&book.IsTurning&&book.PageIndex==0&&completions==0&&Quaternion.Angle(angle,hinge.localRotation)<.001f&&book.transform.position==position&&book.transform.rotation==rotation&&front.enabled&&!reverse.enabled&&PrayerPageText(book.RightPage)==lowerPrayer,"F2 preserves the exact unfinished leaf, visible prayer and book pose despite page clicks");
                TesterCaptureCheck(ReferenceEquals(roomStage,stage)&&stage.Eye.transform.position==cameraPosition&&stage.Eye.transform.rotation==cameraRotation,"F2 preserves the actual room reading camera and original book instance");
            });
            deadline=Time.unscaledTime+3;while(book.IsTurning&&book.PageIndex==0&&Time.unscaledTime<deadline)yield return null;
            if(!TesterCaptureCheck(ReferenceEquals(roomStage,stage)&&book.IsOpen&&book.IsTurning&&book.PageIndex==1&&completions==0,"Saving F2 feedback resumes the same sequence and automatically advances to the next prayer"))yield break;
            TesterCaptureCheck(Int(Model.State,"minute")==minute&&Model.Energy==energy&&Json.Stringify(Map(Get(Model.State,"resources")))==stock&&Model.Phase()=="Вечер","Forward, rapid clicks and F2 add no game time, energy or supplies costs");

            deadline=Time.unscaledTime+3;while(book.IsTurning&&book.PageIndex<book.PageCount-1&&Time.unscaledTime<deadline)yield return null;
            if(!TesterCaptureCheck(book.IsTurning&&book.PageIndex==book.PageCount-1&&PrayerPageText(book.RightPage).Contains("ПЕРЕД НОЧЬЮ")&&Model.Phase()=="Вечер"&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&Json.Stringify(Map(Get(Model.State,"resources")))==stock,"The same automatic sequence visibly reaches its last prayer without another click or added costs"))yield break;
            // read_book closes the reading surface; preserve its last visible prayer in this frame.
            yield return TesterCaptureFrame("latest_book_finished");
            yield return PrayerBookSettled(book);
            if(!TesterCaptureCheck(completions==1&&!book.IsOpen&&!book.IsTurning&&Model.Phase()=="Ночь"&&modalKind!="prayer_book","The automatic sequence invokes the original read_book action exactly once and closes reading"))yield break;
            string finished=Json.Stringify(Model.State);
            for(int click=0;click<3;click++){input.OnPointerClick(pointer);book.RightPage.Click();book.LeftPage.Click();}
            TesterCaptureCheck(completions==1&&Json.Stringify(Model.State)==finished,"Stale reading input and closed-page activations cannot repeat the completed story action");
            testerCaptureCounts["latest_book"]=1;
        }
    }
}
