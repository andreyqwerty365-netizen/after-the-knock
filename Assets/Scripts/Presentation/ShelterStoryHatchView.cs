using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        StoryHatchStage storyHatchStage;Action hatchContinuation;Text hatchReadiness,hatchEvidence,hatchConsequence;Button hatchRecord,hatchContinue;
        bool TryOpenStoryHatchNight(string action,Action continuation)
        {
            if(StoryHatchSystem.Problem(Model.State,action)=="")return false;OpenStoryHatch(continuation);return true;
        }
        bool TryOpenStoryHatch(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(StoryHatchSystem.MainlineProblem(Model.State,Str(stage,"id"))=="")return false;
            var body=Overlay("story_hatch_guide",790);FocusId="mainline:"+room;Eyebrow(body,"ПОДВАЛ / ПЕРЕД РЕШЕНИЕМ");Heading(body,"Сначала проверю технический лаз",36);
            Paragraph(body,StoryHatchSystem.Guide(Model.State),21);Paragraph(body,StoryHatchSystem.Consequence(Model.State),19);
            Small(body,"Осмотр сохраняет наблюдение. Ответ у двери и прежнюю работу вы подтвердите отдельно.",18,sage);
            Choice(body,"К прямоугольному лазу в подвале",()=>OpenStoryHatch(()=>OpenMainlinePoint(room)),true,20).name="Story hatch mainline inspect";
            Choice(body,"Вернуться к решению",()=>OpenMainlinePoint(room),false,19).name="Story hatch mainline return";return true;
        }
        void OpenStoryHatch(Action continuation=null)
        {
            if(!StoryHatchSystem.Enabled(Model.State)){continuation?.Invoke();return;}
            var result=Model.Perform("story_hatch_begin",AfterTheKnock.C.Obj("source","basement_hatch"));if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);hatchContinuation=continuation??CloseModal;FocusId="basement_hatch";modalKind="story_hatch";modalUI=Layer("Rectangular sealed technical hatch inspection",1);
            var background=Image("Story hatch opaque background",modalUI.transform);Fill(background.rectTransform);background.color=new Color(.025f,.031f,.03f);background.raycastTarget=false;
            var surface=Node("Story hatch real rectangular plate",modalUI.transform).gameObject.AddComponent<RawImage>();surface.rectTransform.anchorMin=new Vector2(.025f,.065f);surface.rectTransform.anchorMax=new Vector2(.585f,.94f);surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;surface.raycastTarget=false;
            var source=World.Basement.transform.Find("Sealed technical hatch");storyHatchStage=surface.gameObject.AddComponent<StoryHatchStage>();storyHatchStage.Configure(surface,source==null?null:source.gameObject,Model.StoryHatchSnapshot);
            var reading=Node("Story hatch reading area",modalUI.transform);reading.anchorMin=new Vector2(.615f,.49f);reading.anchorMax=new Vector2(.965f,.94f);reading.offsetMin=reading.offsetMax=Vector2.zero;
            var scroll=reading.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=34;
            var viewport=Image("Story hatch reading viewport",reading);Fill(viewport.rectTransform);viewport.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;
            var body=Node("Story hatch reading contents",viewport.transform);body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.offsetMin=body.offsetMax=Vector2.zero;Vertical(body,9);body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=body;scroll.gameObject.AddComponent<ReadingScrollIndicator>().Configure(scroll,sage,utilityFont);
            Eyebrow(body,"ПОДВАЛ / ТЕХНИЧЕСКИЙ ЛАЗ");Heading(body,"Проверить, не открывая",34);Paragraph(body,"Осмотрите верхнее крепление и нижнюю кромку щелчком. Потяните ручку вниз и удерживайте натяжение 3 секунды, затем отпустите. Запишите увиденное отдельной кнопкой.",19);
            Paragraph(body,StoryHatchSystem.Guide(Model.State),19);Small(body,"Натяжение держат непрерывно. При раннем отпускании проверку ручки нужно повторить; осмотр крепежа и кромки сохранится.",17,sage);hatchEvidence=Paragraph(body,"",19);hatchEvidence.name="Story hatch recorded evidence";
            hatchConsequence=Small(body,StoryHatchSystem.Consequence(Model.State),17,sage);hatchConsequence.name="Story hatch consequence";
            var footer=Node("Story hatch fixed decisions",modalUI.transform);footer.anchorMin=new Vector2(.615f,.025f);footer.anchorMax=new Vector2(.965f,.46f);footer.offsetMin=footer.offsetMax=Vector2.zero;Vertical(footer,6);
            hatchReadiness=Small(footer,"",18,warm);hatchReadiness.name="Story hatch readiness";
            hatchRecord=Choice(footer,"Записать наблюдение · бесплатно",RecordStoryHatch,true,18);hatchRecord.name="Story hatch record";
            hatchContinue=Choice(footer,"Вернуться · решение отдельно",ContinueFromStoryHatch,false,18);hatchContinue.name="Story hatch continue";
            Choice(footer,"Отложить · сохранить осмотр",CloseModal,false,18).name="Story hatch postpone";
            Choice(footer,"Прежний план лаза · отдельно",OpenOriginalHatchPlan,false,17).name="Story hatch original route";
            foreach(string part in new[]{"upper","lower","handle"})
            {
                var image=Image("Story hatch "+part+" input",surface.transform);Fill(image.rectTransform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<StoryHatchInput>();input.Stage=storyHatchStage;input.Part=part;
                input.Inspect=()=>StoryHatchAction("story_hatch_inspect",AfterTheKnock.C.Obj("source","basement_hatch","part",part));
                input.Move=delta=>StoryHatchAction("story_hatch_move",AfterTheKnock.C.Obj("source","basement_hatch","delta",Math.Round((double)delta,6)));
                input.Hold=seconds=>StoryHatchAction("story_hatch_hold",AfterTheKnock.C.Obj("source","basement_hatch","seconds",Math.Min(.15d,(double)seconds)));
            }
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>RefreshStoryHatch();RefreshStoryHatch();SyncInput();
        }
        void StoryHatchAction(string action,Dictionary<string,object> payload)
        {var result=Model.Perform(action,payload);RefreshStoryHatch();if(!result.Ok&&hatchReadiness!=null)hatchReadiness.text=result.Message;}
        void RefreshStoryHatch()
        {
            if(storyHatchStage==null)return;var s=Model.StoryHatchSnapshot();bool ready=Bool(s,"ready"),prepared=Bool(s,"prepared");
            if(hatchReadiness!=null)hatchReadiness.text="Крепление: "+(Bool(s,"upper")?"осмотрено":"не осмотрено")+" · кромка: "+(Bool(s,"lower")?"осмотрена":"не осмотрена")+"\nНатяжение: "+Float(s,"progress").ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" / 3 с · "+(ready?"свежая запись сохранена":prepared?"можно записать":"проверка не завершена");
            if(hatchEvidence!=null)hatchEvidence.text=Str(s,"text").Length>0?"Сохранённое наблюдение: "+Str(s,"text")+(ready?"":"\nДля этой смены или изменившихся условий нужен новый осмотр."):"Наблюдение пока не записано.";
            if(hatchConsequence!=null)hatchConsequence.text=StoryHatchSystem.Consequence(Model.State);
            if(hatchRecord!=null)hatchRecord.interactable=prepared&&!ready;if(hatchContinue!=null)hatchContinue.interactable=ready;storyHatchStage.Refresh();
        }
        void RecordStoryHatch(){if(!StoryHatchSystem.Prepared(Model.State))return;var result=Model.Perform("story_hatch_record");RefreshStoryHatch();if(!result.Ok)Notice(result.Message,warm);}
        void ContinueFromStoryHatch(){if(!StoryHatchSystem.Ready(Model.State))return;var continuation=hatchContinuation??CloseModal;CloseModal();continuation();}
        void OpenOriginalHatchPlan(){CloseModal();mapPage="service_hatch";FocusId="map";RenderObject("map");}
        void CloseStoryHatch(){if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<StoryHatchInput>())input.Finish();storyHatchStage=null;hatchContinuation=null;hatchReadiness=hatchEvidence=hatchConsequence=null;hatchRecord=hatchContinue=null;}
    }
}
