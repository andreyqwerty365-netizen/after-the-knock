using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenStoryMirror()
        {
            if(OpeningSystem.Profile(Model.State)&&!OpeningSystem.ReflectionReady(Model.State))
            {CloseModal();ShowThought("Вера ещё не просила сравнить отражение. Пока на стекле пыль и обычные следы света.");return;}
            var source=RoomOverlayActive&&roomStage!=null?roomStage.Eye:World.Eye;
            var planar=RoomOverlayActive&&roomStage!=null?roomStage.GetComponent<PlanarRoomMirror>():World.GetComponent<PlanarRoomMirror>();
            if(planar==null){Notice("Здесь нет зеркала, которое можно проверить.");return;}
            var snapshot=Model.MirrorSnapshot();var body=Overlay("mirror",650);FocusId="mirror";Notice("");
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;
            root.anchorMin=new Vector2(.515f,.065f);root.anchorMax=new Vector2(.975f,.925f);root.offsetMin=root.offsetMax=Vector2.zero;
            // Anchor both halves to the actual canvas so the original fixed right column cannot leave a 4:3 screen.
            var frame=Image("Mirror inspection frame",modalUI.transform);frame.rectTransform.anchorMin=new Vector2(.025f,.065f);frame.rectTransform.anchorMax=new Vector2(.495f,.925f);frame.rectTransform.offsetMin=frame.rectTransform.offsetMax=Vector2.zero;frame.color=new Color(.15f,.085f,.04f);
            var raw=Node("Live mirror reflection",frame.transform).gameObject.AddComponent<RawImage>();Fill(raw.rectTransform,14,14,14,14);raw.raycastTarget=false;
            planar.SetCovered(Bool(snapshot,"covered"));
            var footer=Node("Story mirror fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(24,16);footer.offsetMax=new Vector2(-24,280);Vertical(footer,4);viewport.offsetMin+=new Vector2(0,282);
            Eyebrow(body,"ВЕРА / СРАВНЕНИЕ СВЕТА");Heading(body,Bool(snapshot,"covered")?"Зеркало под полотенцем":"Проверка отражения",32);
            Paragraph(body,Str(snapshot,"guide"),19);
            var line=Paragraph(body,Str(snapshot,"consequence"),19);line.name="Story mirror consequence";
            if(Bool(snapshot,"covered"))
            {
                raw.texture=Texture2D.blackTexture;
                var cloth=Image("Story mirror visible towel",raw.transform);Fill(cloth.rectTransform);cloth.color=new Color(.29f,.27f,.22f);
                Choice(footer,"Снять полотенце",()=>StoryMirrorDecision("opening_uncover",planar,true),false,20).name="Story mirror uncover";
                Choice(footer,"Оставить закрытым",StoryMirrorClose,true,20).name="Story mirror close";
                Small(body,Bool(snapshot,"recorded")?"Наблюдение сохранено. Ткань скрывает отражение.":Bool(snapshot,"ready")?"Движение проверено, запись ещё не подтверждена. Для записи можно снять полотенце.":"Движение ещё не проверено. Полотенце скрывает отражение, но не становится доказательством.",18,warm);return;
            }
            Small(body,"Запись: "+Model.ActionDuration("mirror")+" мин и −"+Float(snapshot,"record_sanity_cost").ToString("0")+" рассудка. Сам опыт, полотенце и отсрочка бесплатны.",17,warm);
            var probe=modalUI.AddComponent<MirrorProbe>();probe.Configure(source,planar,raw,1.35f);
            if(Bool(snapshot,"started"))probe.RestoreProgress(Float(snapshot,"progress"));
            Choice(footer,"Повести лампой",()=>
            {
                var result=Model.Perform("story_mirror_begin",AfterTheKnock.C.Obj("source","mirror_probe"));if(!result.Ok){Notice(result.Message);return;}
                if(Bool(Model.MirrorSnapshot(),"ready"))probe.Test();else probe.RestoreProgress(Float(Model.MirrorSnapshot(),"progress"));
            },true,19).name="Choice: Повести лампой";
            var record=Choice(footer,"Записать расхождение"+DurationLabel(Model.ActionDuration("mirror")),()=>
            {
                if(!probe.Settled){Notice("Сначала дождись, пока отражение догонит лампу.");return;}
                StoryMirrorSync(probe);var result=Model.Perform("mirror");if(!result.Ok){Notice(result.Message);return;}StoryMirrorClose();Refresh();Notice(result.Message);
            },false,19);record.name="Mirror record observation";record.interactable=Bool(snapshot,"ready")&&!Bool(snapshot,"recorded")&&probe.Settled;
            Choice(footer,"Накрыть полотенцем",()=>StoryMirrorDecision("opening_cover",planar,false),false,19).name="Opening cover mirror";
            Choice(footer,"Вернуться к этому утром",()=>StoryMirrorDecision("opening_reflection_defer",planar,false),false,18).name="Story mirror defer";
            Choice(footer,"Отвернуться",StoryMirrorClose,false,19).name="Story mirror close";
            HouseObjectAction(body,"mirror");
            var originalState=Model.State;
            modalUI.AddComponent<StoryMirrorCheckpoint>().Save=()=>{if(ReferenceEquals(Model.State,originalState)&&StoryMirrorSystem.Enabled(Model.State))Model.Perform("story_mirror_checkpoint",AfterTheKnock.C.Obj("source","mirror_probe"));};
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>
            {
                if(probe==null)return;StoryMirrorSync(probe);var now=Model.MirrorSnapshot();record.interactable=Bool(now,"ready")&&!Bool(now,"recorded")&&probe.Settled;
                line.text=Str(now,"consequence");
            };
            SyncInput();
        }
        void StoryMirrorSync(MirrorProbe probe)
        {
            if(probe==null||!probe.Tested)return;var snapshot=Model.MirrorSnapshot();if(!Bool(snapshot,"started")||Bool(snapshot,"ready")||Bool(snapshot,"covered"))return;
            float observed=probe.Settled?1.35f:Mathf.Min(1.349f,probe.Elapsed);float delta=observed-Float(snapshot,"progress");
            while(delta>.00001f){float step=Mathf.Min(.25f,delta);var result=Model.Perform("story_mirror_tick",AfterTheKnock.C.Obj("source","mirror_probe","seconds",(double)step));if(!result.Ok)break;delta-=step;}
        }
        void StoryMirrorClose()
        {
            var probe=modalUI==null?null:modalUI.GetComponent<MirrorProbe>();StoryMirrorSync(probe);Model.Perform("story_mirror_checkpoint",AfterTheKnock.C.Obj("source","mirror_probe"));CloseModal();
        }
        void StoryMirrorDecision(string action,PlanarRoomMirror planar,bool reopen)
        {
            var probe=modalUI==null?null:modalUI.GetComponent<MirrorProbe>();StoryMirrorSync(probe);var result=Model.Perform(action);if(!result.Ok){Notice(result.Message);return;}
            planar.SetCovered(Bool(Model.MirrorSnapshot(),"covered"));StoryMirrorClose();if(reopen)OpenStoryMirror();else Refresh();Notice(result.Message);
        }
    }
    public sealed class StoryMirrorCheckpoint:MonoBehaviour
    {
        public Action Save;
        void OnDestroy(){Save?.Invoke();}
    }
}
