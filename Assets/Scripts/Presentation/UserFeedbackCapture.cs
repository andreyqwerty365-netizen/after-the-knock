using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureUserFeedback(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            GamePreferences.Set("camera_effects",.65f);GamePreferences.Set("image_brightness",.5f);GamePreferences.Set("text_scale",1);
            Model.NewGame();Model.Perform("opening_start",Payload("manual_cycle",true));Model.Perform("opening_arrive");BeginGame();
            if(!CaptureCheck(ActualGeneratorPower()>.5f,"house initially has generator power"))yield break;
            OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.6f);
            if(!CaptureCheck(firstDaysHint.gameObject.activeInHierarchy&&firstDaysHint.transform.GetSiblingIndex()>roomUI.transform.GetSiblingIndex(),"early tasks are drawn above the room image"))yield break;
            yield return FeedbackFrame(dir,"kitchen_tasks");
            roomStage.ObjectTarget("Печь").Click();yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Размер пайков")),"stove only offers cooking"))yield break;
            yield return FeedbackFrame(dir,"stove_camera");CloseModal();roomStage.RestoreObjectFocus();roomStage.ObjectTarget("Пайки").Click();yield return new WaitForSecondsRealtime(.4f);
            yield return FeedbackFrame(dir,"table_rations");ReturnToCorridor();OpenRoom("bedroom");OpenPrayerBook();yield return new WaitForSecondsRealtime(.65f);
            if(!CaptureCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("чтобы завершить чтение")),"prayer book has clear completion text"))yield break;
            yield return FeedbackFrame(dir,"prayer_book");CloseModal();ReturnToCorridor();Act("read_book");yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(Str(Model.State,"visitor")=="lev"&&ActualGeneratorPower()==0,"first night breaks generator and brings Lev"))yield break;
            World.PlacePlayer(new Vector3(0,.05f,-2.8f),0);yield return new WaitForSecondsRealtime(6f);
            if(!CaptureCheck(thoughtCurtain.gameObject.activeInHierarchy&&thoughtText.text.Contains("Стук")&&firstDaysHint.text.Contains("Ответить на стук"),"first knock has a visible proactive thought and current night tasks"))yield break;
            yield return FeedbackFrame(dir,"first_knock");
            SelectObject("door");yield return new WaitForSecondsRealtime(1);yield return FinishFeedbackDialogue();visitorDecisionPage=true;RenderExterior("door");yield return FinishFeedbackDialogue();
            if(!CaptureCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Отказать"||b.name=="Choice: В изоляцию"),"guide admission has no rejection choice"))yield break;
            yield return FeedbackFrame(dir,"lev_admission");Act("door_admit");yield return new WaitForSecondsRealtime(.8f);yield return FinishFeedbackDialogue();
            if(!CaptureCheck(modalKind=="guide_welcome"&&CurrentDialogueText.Contains("осмотра"),"Lev's repair advice actually appears after he enters"))yield break;
            yield return FeedbackFrame(dir,"lev_repair_advice");CloseModal();SelectObject("door");yield return new WaitForSecondsRealtime(.8f);yield return FinishFeedbackDialogue();
            if(!CaptureCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text=="Незнакомая женщина"),"second visitor is correctly introduced"))yield break;
            yield return FeedbackFrame(dir,"nina_greeting");Act("door_refuse");yield return new WaitForSecondsRealtime(.65f);
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.04f,10.3f),0,22);yield return new WaitForSecondsRealtime(.6f);yield return FeedbackFrame(dir,"basement_dark_floor");
            World.PlacePlayer(new Vector3(3.20f,BasementWorld.Floor+.04f,12.1f),0,18);yield return new WaitForSecondsRealtime(.5f);yield return FeedbackFrame(dir,"basement_tool_search");
            OpenItemInteraction("generator");ItemInput("diagnose",Payload("fault","fastening"));ItemInput("isolate");
            if(!CaptureCheck(!modalBody.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("дальней стены")||t.text.Contains("через E")),"wrench hint does not reveal its location or an input key"))yield break;
            yield return FeedbackFrame(dir,"generator_needs_wrench");CloseModal();SelectCellarObject("basement_tools");OpenItemInteraction("generator");ItemInput("tool",Payload("tool","wrench"));
            for(int i=0;i<6;i++){ItemInput("turn",Payload("delta",45d));ItemInput("regrip");}for(int i=0;i<6;i++)ItemInput("pump");ItemInput("start");FinishItem();yield return new WaitForSecondsRealtime(.4f);
            if(!CaptureCheck(FirstDaysSystem.PowerOn(Model.State)&&ActualGeneratorPower()>.5f,"physical generator repair finishes during the first night"))yield break;
            ReturnToCorridor();Act("sleep_until",Payload("target","morning"));yield return new WaitForSecondsRealtime(.6f);
            if(!CaptureCheck(Model.Phase()=="Утро"&&!FirstDaysSystem.Goal(Model.State).Contains("молитвенник"),"morning points to fresh information rather than last night's reading"))yield break;
            if(!CaptureCheck(firstDaysHint.text.Contains("свежую сводку")&&!firstDaysHint.text.Contains("Завершить чтение"),"morning checklist requests today's report without stale prayer task"))yield break;
            World.PlacePlayer(new Vector3(0,.05f,-1.6f),0);yield return FeedbackFrame(dir,"morning_tasks");Debug.Log("USER_FEEDBACK_PLAYER_OK: powered arrival, kitchen actions, prayer reading, first guide admission/advice, second visitor, cellar darkness, physical night repair, morning guidance");Application.Quit(0);
        }
    }
}
