using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        StoryPumpStage storyPumpStage;Text pumpGuide,pumpReadiness;Button pumpFinish;string pumpInputError="";
        void OpenStoryPump()
        {
            if(!StoryPumpSystem.Enabled(Model.State))return;if(StoryPumpSystem.Resolved(Model.State)){OpenStoryPumpOutcome();return;}
            var result=Model.Perform("story_pump_begin",AfterTheKnock.C.Obj("source","pump"));if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);pumpInputError="";FocusId="pump";modalKind="story_pump";modalUI=Layer("Manual water pump before the first night",1);
            var background=Image("Story pump opaque background",modalUI.transform);Fill(background.rectTransform);background.color=new Color(.025f,.035f,.04f);background.raycastTarget=false;
            var surface=Node("Story pump Artec model and manual mechanism",modalUI.transform).gameObject.AddComponent<RawImage>();surface.rectTransform.anchorMin=new Vector2(.025f,.065f);surface.rectTransform.anchorMax=new Vector2(.585f,.94f);surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;surface.raycastTarget=false;
            storyPumpStage=surface.gameObject.AddComponent<StoryPumpStage>();storyPumpStage.Configure(surface,Model.StoryPumpSnapshot);
            var reading=Node("Story pump reading area",modalUI.transform);reading.anchorMin=new Vector2(.615f,.46f);reading.anchorMax=new Vector2(.965f,.94f);reading.offsetMin=reading.offsetMax=Vector2.zero;
            var scroll=reading.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=34;
            var viewport=Image("Story pump reading viewport",reading);Fill(viewport.rectTransform);viewport.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;
            var body=Node("Story pump reading content",viewport.transform);body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.offsetMin=body.offsetMax=Vector2.zero;Vertical(body,9);body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=body;
            scroll.gameObject.AddComponent<ReadingScrollIndicator>().Configure(scroll,sage,utilityFont);
            Eyebrow(body,"ПОДВАЛ / РУЧНАЯ ПОДКАЧКА");Heading(body,"Вода перед ночью",34);
            Paragraph(body,"Откройте клапан кругом против часовой стрелки. Четыре раза опустите рукоять до конца и верните вверх. Затем закройте клапан по часовой стрелке.",19);
            var explanation=Paragraph(body,"",19);explanation.name="Story pump explanation";
            pumpGuide=Paragraph(body,"",19);pumpGuide.name="Story pump guide";
            Small(body,"Ручной привод берёт доступный остаток из подводящей линии. Электрическая насосная линия остаётся закрытой. Время и энергия не расходуются.",17,sage);
            var footer=Node("Story pump fixed decisions",modalUI.transform);footer.anchorMin=new Vector2(.615f,.035f);footer.anchorMax=new Vector2(.965f,.42f);footer.offsetMin=footer.offsetMax=Vector2.zero;Vertical(footer,7);
            pumpReadiness=Small(footer,"",18,warm);pumpReadiness.name="Story pump readiness";
            pumpFinish=Choice(footer,"Подтвердить · до 1 воды",FinishStoryPump,true,19);pumpFinish.name="Story pump finish";
            Choice(footer,"Отложить · сохранить работу",CloseModal,false,18).name="Story pump postpone";
            Choice(footer,"Пропустить подкачку…",OpenStoryPumpRefusal,false,18).name="Story pump skip preview";
            foreach(string part in new[]{"valve","lever"})
            {
                var image=Image("Story pump "+part+" input",surface.transform);Fill(image.rectTransform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<StoryPumpInput>();input.Stage=storyPumpStage;input.Part=part;input.Move=delta=>MoveStoryPump(part,delta);
            }
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>RefreshStoryPump();RefreshStoryPump();SyncInput();
            MakeTransientDialogue(explanation,"",StoryPumpSystem.Guide(Model.State),()=>{});
        }
        void MoveStoryPump(string part,float delta)
        {
            var result=Model.Perform("story_pump_move",AfterTheKnock.C.Obj("source","pump","part",part,"delta",Math.Round((double)delta,6)));pumpInputError=result.Ok?"":result.Message;RefreshStoryPump();
        }
        void RefreshStoryPump()
        {
            if(storyPumpStage==null)return;var s=Model.StoryPumpSnapshot();bool ready=Bool(s,"ready");
            if(pumpGuide!=null)pumpGuide.text=pumpInputError.Length>0?pumpInputError:ready?"Подкачка готова. Подтвердите её отдельно.":Int(s,"strokes")>=4?"Закройте клапан по часовой стрелке.":Float(s,"valve")<=.05f?"Откройте клапан против часовой стрелки.":"Опустите рукоять до конца и верните вверх.";
            if(pumpReadiness!=null)pumpReadiness.text="Полных ходов: "+Int(s,"strokes")+" / 4 · "+(Float(s,"valve")>.05f?"клапан открыт":"клапан закрыт")+"\n"+(ready?"Линия подкачана. Воду добавит только подтверждение.":Int(s,"strokes")>=4?"Все ходы сделаны. Закройте клапан.":Bool(s,"primed")?"Нижний упор достигнут — верните рукоять.":"Опустите рукоять до упора и верните вверх.");
            if(pumpFinish!=null)pumpFinish.interactable=ready&&!StoryPumpSystem.Resolved(Model.State);storyPumpStage.Refresh();
        }
        void FinishStoryPump()
        {
            if(storyPumpStage==null||!Bool(Model.StoryPumpSnapshot(),"ready"))return;var result=Model.Perform("story_pump_finish");if(!result.Ok){Notice(result.Message,warm);return;}CloseModal();Refresh();ShowStoryPumpResult(result.Message);
        }
        void OpenStoryPumpRefusal()
        {
            var body=Overlay("story_pump_refusal",720);Eyebrow(body,"РУЧНАЯ ПОДКАЧКА / ОТДЕЛЬНОЕ РЕШЕНИЕ");Heading(body,"Обойтись запасом?",36);
            var line=Paragraph(body,"",21);line.name="Story pump refusal explanation";
            Choice(body,"Вернуться к насосу",OpenStoryPump,true,20).name="Story pump return";
            Choice(body,"Подтвердить пропуск · без потери воды",()=>{var r=Model.Perform("story_pump_skip");if(!r.Ok){Notice(r.Message,warm);return;}CloseModal();Refresh();ShowStoryPumpResult(r.Message);},false,19).name="Story pump refuse";
            Choice(body,"Отложить решение",CloseModal,false,18).name="Story pump refusal postpone";
            MakeTransientDialogue(line,"","Подкачку можно пропустить: дополнительная вода не появится, имеющийся запас не спишется. Подготовка канистры и её возможные потери решаются отдельно.",()=>{});
        }
        void OpenStoryPumpOutcome()
        {
            var body=Overlay("story_pump_outcome",740);Eyebrow(body,"НОЧНОЙ ЗАПАС / РУЧНАЯ ПОДКАЧКА");Heading(body,Bool(Model.StoryPumpSnapshot(),"done")?"Подкачка завершена":"Подкачка пропущена",36);
            Paragraph(body,Bool(Model.StoryPumpSnapshot(),"done")?"Подкачано воды: "+Float(Model.StoryPumpSnapshot(),"collected").ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+".":"Подкачка пропущена. Запас воды сохранён.",21);Choice(body,"Вернуться к обходу",CloseModal,true,20).name="Story pump outcome close";
        }
        void ShowStoryPumpResult(string message)=>ShowTransientActionResult("story_pump_outcome","Ручная подкачка",message);
        void CloseStoryPump()
        {
            if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<StoryPumpInput>())input.Finish();storyPumpStage=null;pumpGuide=pumpReadiness=null;pumpFinish=null;
        }
    }
}
