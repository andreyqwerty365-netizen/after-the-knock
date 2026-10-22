using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        Dictionary<string,object> StoryPayload()=>AfterTheKnock.C.Obj("stage","dated_evidence","action","compare_dated_evidence","room","radio");
        bool StoryInput(string op,string document="",int slot=0,string answer="")
        {
            if(!WorldMainlinePlace("radio")){Notice("Сначала подойду к радио.");return false;}
            var p=StoryPayload();p["document"]=document;p["slot"]=slot;p["answer"]=answer;var r=Model.Perform("story_evolution_"+op,p);if(!r.Ok)Notice(r.Message);return r.Ok;
        }
        public bool TryOpenStoryEvolution(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(Str(stage,"id")!="dated_evidence"||!StoryEvolutionSystem.Enabled(Model.Content))return false;
            if(!WorldMainlinePlace(room)){Notice("Подойду к радио и папке.");return true;}
            var start=Model.Perform("mainline_work_begin",StoryPayload());if(!start.Ok){Notice(start.Message);return true;}
            if(!StoryInput("begin"))return true;OpenStoryEvidence(stage,option);return true;
        }
        void OpenStoryEvidence(Dictionary<string,object> stage,Dictionary<string,object> option)
        {
            physicalStage="dated_evidence";physicalAction="compare_dated_evidence";physicalRoom="radio";physicalKind="papers";
            var body=Overlay("mainline_work",920);Heading(body,"Дата голоса",38);
            Small(body,"Хозяин назвал девятый день. Запись: «До нас никто не дошёл. Пока держимся».",19,warm);
            var p=StoryEvolutionSystem.Progress(Model.State);var docs=AfterTheKnock.C.L(AfterTheKnock.C.M(Model.Content,"story_evolution"),"documents").Select(D.Map).ToList();
            var section=InteractionSection(body,"Источники");
            foreach(var doc in docs){string id=Str(doc,"id");Choice(section,Str(doc,"title")+(AfterTheKnock.C.L(p,"read").Contains(id)?" · прочитано":""),()=>{if(StoryInput("inspect",id))OpenStoryDocument(stage,option,doc);},false,18).name="Story read: "+id;}
            var board=Node("Story chronology",body);board.gameObject.AddComponent<LayoutElement>().preferredHeight=285;
            var sequence=AfterTheKnock.C.L(p,"sequence");var targets=new RectTransform[4];
            for(int i=0;i<4;i++){int slot=i;string assigned=Convert.ToString(sequence[i]);string label=docs.Where(x=>Str(x,"id")==assigned).Select(x=>Str(x,"title")).FirstOrDefault()??"—";targets[i]=WorkCard(board,"Story slot: "+i,(i+1)+". "+label,new Vector2(220,100-i*65),new Color(.10f,.14f,.12f,.9f));}
            for(int i=0;i<docs.Count;i++)
            {
                var doc=docs[i];string id=Str(doc,"id");var card=WorkCard(board,"Story paper: "+id,Str(doc,"title"),new Vector2(-220,100-i*65),new Color(.27f,.23f,.17f,.94f));
                var drag=card.gameObject.AddComponent<DocumentChronologyDrag>();drag.Targets=targets;drag.Place=slot=>{if(!StoryInput("place",id,slot))return false;OpenStoryEvidence(stage,option);return true;};
            }
            Small(body,"Порядок — от раннего к позднему. Прочитанную страницу можно перенести или переставить из её крупного плана.",16,sage);
            foreach(var answer in new[]{AfterTheKnock.C.Obj("id","forged","text","Голос подделан"),AfterTheKnock.C.Obj("id","helper_lied","text","Виктор придумал доставку помощи"),AfterTheKnock.C.Obj("id","old_and_known","text","Запись старая; Хозяин уже знал о помощи")})
            {string id=Str(answer,"id");Choice(body,Str(answer,"text"),()=>{if(StoryInput("conclude",answer:id))OpenStoryEvidence(stage,option);},false,18).name="Story conclusion: "+id;}
            Paragraph(body,Str(p,"feedback"),18);
            var footer=InteractionFooter(body);physicalFinish=Choice(footer,"Предъявить сверенные источники"+QuotedActionLabel(option),()=>CommitPhysicalWork(stage,option),true,20);physicalFinish.name="Physical mainline finish";physicalFinish.interactable=Bool(AfterTheKnock.C.M(Model.State,"flags"),"story_evidence_verified");
            Choice(footer,"Отложить · сохранить работу",()=>{Model.AutoSave();CloseModal();},false,18);
        }
        void OpenStoryDocument(Dictionary<string,object> stage,Dictionary<string,object> option,Dictionary<string,object> doc)
        {
            var body=Overlay("mainline_work",860);Eyebrow(body,Str(doc,"source").ToUpperInvariant());Heading(body,Str(doc,"title"),36);
            Paragraph(body,Str(doc,"body"),24);Small(body,"Отметка сохраняется в журнале как документ, с указанным источником.",16,sage);
            for(int i=0;i<4;i++){int slot=i;Choice(body,"Поставить на место "+(i+1),()=>{if(StoryInput("place",Str(doc,"id"),slot))OpenStoryEvidence(stage,option);},false,18).name="Story place: "+Str(doc,"id")+":"+i;}
            Choice(body,"К остальным страницам",()=>OpenStoryEvidence(stage,option),true,20).name="Story desk return";
        }
        public IEnumerator DriveStoryEvolutionCapture()
        {
            foreach(string id in new[]{"journal","order","report","reply"})
            {
                MainlineCaptureClick("Story read: "+id);yield return null;
                int slot=Array.IndexOf(new[]{"journal","order","report","reply"},id);MainlineCaptureClick("Story place: "+id+":"+slot);yield return null;
            }
            MainlineCaptureClick("Story conclusion: old_and_known");yield return null;
            if(physicalFinish==null||!physicalFinish.interactable)throw new InvalidOperationException("STORY_EVIDENCE_PLAYER_FAIL: conclusion unavailable");
            MainlineCaptureClick("Physical mainline finish");yield return null;Debug.Log("STORY_EVIDENCE_PLAYER_OK: inspected sources, editable chronology and limited proof");
        }
        public bool TryOpenHouseMemory(string id)
        {
            if(id!="house_memory")return false;if(!RoomOverlayActive){Notice("Записи и вещи осмотрю в комнате.");return true;}OpenHouseMemory(currentRoomId);return true;
        }
        public void InstallHouseMemoryRoomControl(string room)
        {
            if(roomUI==null||HouseMemorySystem.Snapshot(Model.State,Model.Content,room).Count==0)return;
            var control=Node("Room memory overview",roomUI.transform);control.anchorMin=control.anchorMax=Vector2.one;control.pivot=Vector2.one;control.anchoredPosition=new Vector2(-255,-92);control.sizeDelta=new Vector2(175,45);
            var button=Choice(control,"Присмотреться",()=>OpenHouseMemory(room),false,17);button.name="House memory overview: "+room;Fill(button.GetComponent<RectTransform>());Kill(button.GetComponent<LayoutElement>());
        }
        public void AddStoryGeneratorDiagnostic(Transform body)
        {
            if(!OpeningSystem.Active(Model.State)&&Model.MainlineEnabled&&Float(Model.State,"generator")<90)
                Choice(body,"Проверить причину перебоев",OpenStoryDiagnosis,false,18);
            if(HouseMemorySystem.Snapshot(Model.State,Model.Content,"basement").Count>0)
                Choice(body,"Осмотреть старый ремонт",()=>OpenHouseMemory("basement"),false,18);
        }
        public void AddStoryRescuePlan(Transform body)
        {
            if(Str(Model.MainlineSnapshot(),"id")=="rescue_ready")Choice(body,"Дополнительный комплект для возвращения",OpenStoryRescuePlan,false,18);
        }
        public void AddHouseMemoryChoice(Transform body,string room)
        {
            if(OpeningSystem.Active(Model.State)||!Model.MainlineEnabled)return;
            if(HouseMemorySystem.Snapshot(Model.State,Model.Content,room).Count>0)Choice(body,"Вещи и люди в этой комнате",()=>OpenHouseMemory(room),false,18).name="House memory: "+room;
            if(room=="basement"&&Float(Model.State,"generator")<90)Choice(body,"Проверить причину перебоев",OpenStoryDiagnosis,false,18);
            if(Str(Model.MainlineSnapshot(),"id")=="rescue_ready"&&room=="storage")Choice(body,"Дополнительный комплект для возвращения",OpenStoryRescuePlan,false,18);
        }
        void OpenHouseMemory(string room)
        {
            if(!(RoomOverlayActive&&currentRoomId==room)&&!(room=="basement"&&WorldMainlinePlace("generator"))){Notice("Сначала войду в эту комнату.");return;}
            var body=Overlay("house_memory",830);Heading(body,"Здесь остаются следы",38);var entries=HouseMemorySystem.Snapshot(Model.State,Model.Content,room);
            foreach(var entry in entries){var selected=entry;Choice(body,Str(entry,"title"),()=>OpenHouseMemoryEntry(selected,room),false,22).name="House entry: "+Str(entry,"id");}
            if(entries.Count==0)Small(body,"Я уже отметил то, что сейчас можно проверить.",19,sage);Choice(body,"Вернуться в комнату",CloseModal,false,19);
        }
        void OpenHouseMemoryEntry(Dictionary<string,object> entry,string room)
        {
            var body=Overlay("house_memory",870);string speaker=AfterTheKnock.C.M(entry,"people").Keys.FirstOrDefault();if(!string.IsNullOrEmpty(speaker))PortraitAside(speaker);
            Eyebrow(body,Str(entry,"source"));Heading(body,Str(entry,"title"),35);Paragraph(body,Str(entry,"body"),22);
            foreach(var raw in AfterTheKnock.C.L(entry,"choices"))
            {var choice=D.Map(raw);string id=Str(entry,"id"),cid=Str(choice,"id");var button=Choice(body,Str(choice,"text")+DurationLabel(Int(choice,"time_cost")),()=>{var r=Model.Perform("house_memory_choice",AfterTheKnock.C.Obj("id",id,"choice",cid,"room",room));if(!r.Ok){Notice(r.Message);return;}ShowMainlineResult("Дом помнит",r.Message);},false,20);button.interactable=D.B(choice,"available",true);button.name="House choice: "+id+":"+cid;}
            Choice(body,"К остальным наблюдениям",()=>OpenHouseMemory(room),false,18);
        }
        void OpenStoryDiagnosis()
        {
            if(!WorldMainlinePlace("generator")){Notice("Сначала подойду к двигателю.");return;}
            var body=Overlay("story_diagnosis",820);Heading(body,"Перед ремонтом",38);Paragraph(body,StoryEvolutionSystem.Diagnostic(Model.State),23);
            foreach(var choice in new[]{AfterTheKnock.C.Obj("id","contact","text","Проверить соединение линии"),AfterTheKnock.C.Obj("id","fuel_line","text","Проверить подачу топлива"),AfterTheKnock.C.Obj("id","load","text","Проверить распределение нагрузки")})
            {string id=Str(choice,"id");Choice(body,Str(choice,"text"),()=>{var r=Model.Perform("story_evolution_diagnose",AfterTheKnock.C.Obj("room","basement","answer",id));Notice(r.Message);},false,20);}
            Choice(body,"К двигателю",()=>{CloseModal();SelectObject("generator");},true,20);Choice(body,"Отойти",CloseModal,false,18);
        }
        void OpenStoryRescuePlan()
        {
            if(!WorldMainlinePlace("storage")){Notice("Выберу комплект в кладовой.");return;}
            var body=Overlay("story_rescue_plan",830);Heading(body,"На обратный путь",37);Paragraph(body,"Обязательные вода, еда и аптечка остаются прежними. Один отдельный запас выберу сейчас; расход показан у варианта.",21);
            foreach(var choice in new[]{AfterTheKnock.C.Obj("id","light","text","Лёгкий комплект · без дополнительного расхода"),AfterTheKnock.C.Obj("id","water","text","Запасная фляга · 1 вода · меньше усталости у Дениса"),AfterTheKnock.C.Obj("id","medicine","text","Сухой пакет для ухода · 1 лекарство · помощь Нине после возвращения")})
            {string id=Str(choice,"id");Choice(body,Str(choice,"text"),()=>{var r=Model.Perform("story_evolution_rescue_plan",AfterTheKnock.C.Obj("room","storage","plan",id));Notice(r.Message);if(r.Ok)CloseModal();},false,20);}
            Choice(body,"Вернуться к обязательному комплекту",CloseModal,false,18);
        }
        public void AddStorySupplyPlans(Transform body)
        {
            foreach(string plan in SupplyTripPreparationSystem.Plans)
            {
                string selected=plan;string label=plan=="careful"?"Защитная стяжка":plan=="salvage"?"Добавочный груз":"Проверенный минимум";
                Choice(body,label,()=>{var r=Model.Perform("story_evolution_supply_plan",AfterTheKnock.C.Obj("plan",selected));if(r.Ok)OpenSupplyTripPrepare();else Notice(r.Message);},false,17).name="Supply plan: "+plan;
            }
        }
    }
    public sealed class DocumentChronologyDrag:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public RectTransform[] Targets;public Func<int,bool> Place;Vector2 origin;bool dragging;
        public void OnBeginDrag(PointerEventData e){origin=((RectTransform)transform).anchoredPosition;dragging=true;transform.SetAsLastSibling();}
        public void OnDrag(PointerEventData e){if(!dragging)return;var r=(RectTransform)transform;Vector2 point;if(RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)r.parent,e.position,e.pressEventCamera,out point))r.anchoredPosition=point;}
        public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;for(int i=0;i<Targets.Length;i++)if(RectTransformUtility.RectangleContainsScreenPoint(Targets[i],e.position,e.pressEventCamera)){if(Place!=null&&Place(i))return;break;}((RectTransform)transform).anchoredPosition=origin;}
    }
}

