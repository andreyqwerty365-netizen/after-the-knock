using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator ReadLateHostPages()
        {
                for(int reveal=0;reveal<240&&DialogueSpeechActive;reveal++)
                {MainlinePresentationFixture.Need(CaptureClick(CaptureNode("Current dialogue line")),"late host pages use actual dialogue clicks");yield return null;yield return null;}
                yield return new WaitForSecondsRealtime(.25f);
            MainlinePresentationFixture.Need(!DialogueSpeechActive&&CurrentDialogueText=="","late host conversation has cleared before committing");
        }
        IEnumerator CaptureLateHostProof(string directory)
        {
            foreach(string caseId in new[]{"mimic_warning","lantern_offer","lantern_deliver_valid","lantern_deliver","host_admission","pavel_fear","rescue_contract","enforce_contract","pavel_evidence","after_round"})
            {
                string id=caseId=="lantern_deliver_valid"?"lantern_deliver":caseId;
                bool renewal=caseId=="lantern_deliver";MainlinePresentationFixture.LateHost(Model,id,renewal);Refresh();yield return null;
                if(id=="after_round")
                {
                    yield return MainlineCaptureGoPoint("clock");MainlineCaptureClick("Clock wait for mainline");Refresh();yield return null;
                    MainlinePresentationFixture.Need(Str(Model.State,"ending")==""&&Str(Model.MainlineSnapshot(),"id")=="after_round","final knock waits for a real answer rather than automatically ending on the clock");
                }
                MainlinePresentationFixture.Need(Bool(Model.MainlineSnapshot(),"world_host"),"late host knock is exposed: "+id);
                int before=AfterTheKnock.C.Now(Model.State);yield return MainlineCaptureGoPoint("door");
                MainlinePresentationFixture.Need(ExteriorVisitorId=="host"&&activePortrait!=null,"late host has a physical portrait at the real door: "+id);
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==before,"looking at the host does not commit a decision: "+id);
                string action=renewal?"renew_missed_trial":Str(MainlinePresentationFixture.FirstAction(Model),"id");
                if(renewal)
                {
                    var invalid=MainlineCaptureButton("Host response: lantern_deliver:deliver_journal_page");
                    MainlinePresentationFixture.Need(invalid!=null&&!invalid.interactable,"expired delivery is visibly unavailable beside renewal");
                }
                if(id=="lantern_deliver"){MainlineCaptureClick("Host response: lantern_deliver:"+action);yield return null;}
                yield return ReadLateHostPages();yield return MainlineCaptureFrame(directory,"late_host_"+caseId);
                if(id=="mimic_warning")
                {
                    MainlineCaptureClick("Choice: Отойти · пока не отвечать");yield return null;
                    MainlinePresentationFixture.Need(Bool(Map(Get(Model.State,"flags")),"mainline_host_deferred")&&AfterTheKnock.C.Now(Model.State)==before,"real defer button preserves time and postpones only the known knock");
                    MainlinePresentationFixture.Need(!List(Get(Map(Get(Model.State,"mainline_state")),"completed")).Contains(id+":"+action),"stepping away cannot commit a host answer");
                    yield return MainlineCaptureGoPoint("door");yield return ReadLateHostPages();
                }
                MainlineCaptureClick("Mainline action: "+id+":"+action);yield return null;
                if(caseId=="lantern_deliver_valid")
                {
                    MainlineCaptureClick("Choice: Отложить · сохранить работу");yield return null;
                    yield return MainlineCaptureGoPoint("door");yield return ReadLateHostPages();
                    var resume=MainlineCaptureButton("Mainline action: "+id+":"+action);
                    MainlinePresentationFixture.Need(resume!=null&&resume.interactable,"unfinished physical host handover can be resumed at the actual door");
                    MainlineCaptureClick("Mainline action: "+id+":"+action);yield return null;
                }
                yield return DrivePhysicalMainlineCapture();
                MainlinePresentationFixture.Need(List(Get(Map(Get(Model.State,"mainline_state")),"completed")).Contains(id+":"+action),"late host action is committed exactly by its real response button: "+id);
                var next=Model.MainlineSnapshot();bool anotherKnock=Bool(Map(Get(Model.State,"flags")),"mainline_host_waiting");
                MainlinePresentationFixture.Need(!anotherKnock||Str(next,"id")!=id&&Bool(next,"world_host")&&List(Get(next,"actions")).Select(Map).Any(a=>Bool(a,"available")),"answered late knock clears or exposes a genuinely available next host stage: "+id);
                MainlinePresentationFixture.Need(!Bool(Map(Get(Model.State,"flags")),"host_admitted"),"late host does not trigger the legacy admit path: "+id);
                if(id=="after_round")MainlinePresentationFixture.Need(Str(Model.State,"ending")=="mainline_round","only explicit final answer completes the round");
            }
            Debug.Log("LATE_HOST_WORLD_OK: authored late encounters use real door portraits, pages and decisions; final knock waits for answer");
        }
    }
}
