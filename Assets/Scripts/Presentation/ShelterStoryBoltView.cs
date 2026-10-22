using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool TryOpenStoryBoltDecision(string action,Action continuation)
        {
            if(!StoryBoltSystem.Enabled(Model.State)||StoryBoltSystem.Problem(Model.State,Model.Content,action)=="")return false;
            OpenStoryBolt(StoryBoltSystem.Target(action),continuation);
            return true;
        }
        void StoryBoltVisitorDecision(string action)
        {
            if(TryOpenStoryPeepholeDecision(()=>RenderExterior("door")))return;
            if(TryOpenStoryBoltDecision(action,()=>RenderExterior("door")))return;
            StoryPeepholeVisitorDecision(action);
        }
        void StoryBoltReadAgain(Transform body,Action continuation,bool nightPreparation=false)
        {
            if(!StoryBoltSystem.Enabled(Model.State))return;
            Choice(body,nightPreparation?"Проверить засов перед ночной сменой":"Осмотреть засов · ответ выбрать отдельно",()=>OpenStoryBolt("closed",continuation,nightPreparation),false,18).name="Story bolt reopen";
        }
        public void OpenStoryBolt(string target,Action continuation,bool nightPreparation=false,Action explicitFinish=null,string finishLabel=null)
        {
            if(!StoryBoltSystem.Enabled(Model.State)){continuation?.Invoke();return;}
            var begun=Model.Perform("story_bolt_begin",AfterTheKnock.C.Obj("source","door_bolt"));
            if(!begun.Ok){Notice(begun.Message);return;}
            CloseModal(false);Notice("");FocusId="door";modalKind=explicitFinish==null?"story_bolt":"mainline_work";modalUI=Layer("Manor door bolt interaction",1);
            var background=Node("Story bolt opaque backdrop",modalUI.transform).gameObject.AddComponent<Image>();Fill(background.rectTransform);background.color=new Color(.035f,.033f,.027f);background.raycastTarget=false;
            var surface=Node("Story bolt manor door",modalUI.transform).gameObject.AddComponent<RawImage>();surface.rectTransform.anchorMin=new Vector2(.025f,.065f);surface.rectTransform.anchorMax=new Vector2(.585f,.94f);surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;surface.raycastTarget=false;
            var stage=surface.gameObject.AddComponent<DoorBoltStage>();stage.Configure(surface,Model.DoorBoltSnapshot);
            var reading=Node("Story bolt reading area",modalUI.transform);reading.anchorMin=new Vector2(.615f,.39f);reading.anchorMax=new Vector2(.965f,.94f);reading.offsetMin=reading.offsetMax=Vector2.zero;
            var scroll=reading.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=34;
            var viewport=Node("Story bolt reading viewport",reading).gameObject.AddComponent<Image>();Fill(viewport.rectTransform);viewport.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;
            var body=Node("Story bolt reading content",viewport.transform);body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.offsetMin=body.offsetMax=Vector2.zero;Vertical(body,10);body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=body;modalBody=body;
            scroll.gameObject.AddComponent<ReadingScrollIndicator>().Configure(scroll,sage,utilityFont);
            Eyebrow(body,nightPreparation?"УСАДЬБА / ПЕРЕД НОЧНОЙ СМЕНОЙ":"УСАДЬБА / ПОДГОТОВКА У ДВЕРИ");Heading(body,"Деревянная входная дверь",34);
            Paragraph(body,target=="open"?"Цель: отвести засов в открытое положение. Сама дверь остаётся закрытой; впустить человека можно только отдельным ответом.":"Цель: задвинуть засов до закрытого упора и закрепить. Подготовка сохраняется; ответ людям и начало смены подтверждаются отдельно.",20).name="Story bolt target";
            Paragraph(body,"Зажмите левую кнопку мыши на подсвеченной детали и ведите её по стрелке. Положение деталей и проверка сохраняются: можно отпустить и продолжить.",19);
            var guide=Paragraph(body,"",22);guide.name="Story bolt guide";guide.color=warm;
            var consequence=Paragraph(body,"",18);consequence.name="Story bolt consequence";
            var footer=Node("Story bolt fixed actions",modalUI.transform);footer.anchorMin=new Vector2(.615f,.045f);footer.anchorMax=new Vector2(.965f,.37f);footer.offsetMin=footer.offsetMax=Vector2.zero;Vertical(footer,7);
            var feedback=Small(footer,"",18,warm);feedback.name="Story bolt readiness";
            var progressTrack=Node("Story bolt check progress track",footer).gameObject.AddComponent<Image>();progressTrack.color=new Color(.16f,.15f,.12f);progressTrack.raycastTarget=false;
            var progressSize=progressTrack.gameObject.AddComponent<LayoutElement>();progressSize.minHeight=progressSize.preferredHeight=12;
            var progressFill=Node("Story bolt check progress fill",progressTrack.transform).gameObject.AddComponent<Image>();Fill(progressFill.rectTransform);progressFill.color=sage;progressFill.raycastTarget=false;
            var inputFeedback=Small(footer,"",16,paper);inputFeedback.name="Story bolt input feedback";
            bool Ready()=>nightPreparation?StoryBoltSystem.NightReady(Model.State):StoryBoltSystem.Ready(Model.State,Model.Content,target);
            Button next;
            if(explicitFinish!=null)
            {
                Small(body,finishLabel??"Подтвердить выбранный ответ",18,warm).name="Story bolt selected response";
                next=Choice(footer,"Подтвердить выбранный ответ",()=>{if(Ready()&&MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction))explicitFinish();},true,20);next.name="Physical mainline finish";physicalFinish=next;
            }
            else
            {
                next=Choice(footer,nightPreparation?"Вернуться к подготовке ночи":"Вернуться к разговору · ответить отдельно",()=>{if(Ready()){Model.AutoSave();continuation?.Invoke();}},true,20);next.name="Story bolt continue";
            }
            Choice(footer,"Отложить · сохранить положение",()=>{Model.AutoSave();continuation?.Invoke();},false,18).name="Story bolt close";
            Action update=()=>
            {
                var snapshot=Model.DoorBoltSnapshot();bool ready=Ready();
                bool catchUp=Bool(snapshot,"catch_up"),atTarget=target=="closed"?stage.Position>=.999f:stage.Position<=.001f;
                bool complete=ready&&(explicitFinish==null||MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction));
                Vector2 axis=stage.ScreenPoint(stage.Bar.position+stage.Bar.parent.right*.1f)-stage.ScreenPoint("bar");
                string direction=axis.x*(target=="closed"?1:-1)<0?"← влево":"вправо →";
                guide.text=complete?"Готово. Засов проверен; подтвердите следующий шаг кнопкой ниже.":!catchUp&&!atTarget?"1 / 4 · ФИКСАТОР ↑\nЗажмите маленькую скобу и потяните вверх.":catchUp&&!atTarget?"2 / 4 · БРУС "+direction+"\nЗажмите длинную рукоять и доведите до упора.":catchUp?"3 / 4 · ФИКСАТОР ↓\nЗажмите скобу и потяните вниз.":"4 / 4 · БРУС — УДЕРЖИВАЙТЕ\nЗажмите длинную рукоять, пока шкала не заполнится. Можно отпустить и продолжить.";
                consequence.text=Str(snapshot,"consequence");
                float progress=Mathf.Clamp(Float(snapshot,"progress"),0,3);
                if(ready&&explicitFinish!=null)progress=Mathf.Min(progress,3*(float)D.F(MainlineWorkSystem.Work(Model.State),"progress"));
                feedback.text=complete?"Засов проверен. Следующий шаг подтвердите сами.":!catchUp&&atTarget?"Проверка удержания: "+Mathf.RoundToInt(progress/3*100)+" % · "+progress.ToString("0.0")+" / 3 с":"Сейчас: "+(!catchUp?"поднимите фиксатор":!atTarget?"сдвиньте брус "+direction:"опустите фиксатор");
                progressFill.rectTransform.anchorMax=new Vector2(complete?1:progress/3,1);
                next.interactable=ready&&(explicitFinish==null||MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction));stage.Refresh();
            };
            foreach(string part in new[]{"bar","catch"})
            {
                var hit=Node(part=="bar"?"Story bolt bar input":"Story bolt catch input",surface.transform).gameObject.AddComponent<Image>();Fill(hit.rectTransform);hit.color=Color.clear;hit.raycastTarget=true;
                var input=hit.gameObject.AddComponent<DoorBoltInput>();input.Stage=stage;input.Part=part;
                input.Feedback=message=>inputFeedback.text=message;
                Action<string,System.Collections.Generic.Dictionary<string,object>> act=(action,payload)=>{var result=Model.Perform(action,payload);if(!result.Ok)Notice(result.Message);update();};
                input.Lift=up=>act("story_bolt_catch",AfterTheKnock.C.Obj("up",up));
                input.Slide=delta=>act("story_bolt_slide",AfterTheKnock.C.Obj("delta",delta));
                input.CanCheck=()=>!stage.CatchUp&&(target=="closed"?stage.Position>=.999f:stage.Position<=.001f)&&(!Ready()||explicitFinish!=null&&!MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction));
                input.Check=seconds=>act("story_bolt_check",AfterTheKnock.C.Obj("seconds",Mathf.Min(.1f,seconds)));
            }
            update();modalUI.AddComponent<ItemUpdate>().Step=seconds=>update();SyncInput();
        }
    }
}
