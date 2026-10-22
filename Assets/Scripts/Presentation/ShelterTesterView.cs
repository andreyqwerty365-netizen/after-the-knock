using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        public bool TesterMode => GetComponent<TesterBuildMarker>()!=null || Array.IndexOf(Environment.GetCommandLineArgs(),"-tester")>=0;
        public string TesterCurrentPanel => TesterFeedbackActive?"tester_feedback":modalKind;
        string testerCategory="latest",testerQuery="",testerLastCategory="",testerLastId="";
        string testerSelectedTextId="",testerSelectedDialogueScene="",testerTextSpeaker="";
        int testerPage;
        RectTransform testerToolbar;
        List<Dictionary<string,object>> testerTexts;
        Dictionary<string,object> testerContent;
        Dictionary<string,object> TesterContent => testerContent??Model.Content;
        readonly Dictionary<string,string> testerMechanics=new Dictionary<string,string> {
            {"medicine_cabinet","Шкафчик с лекарствами / дверца и флаконы"},
            {"alarm_clock","Будильник / завод и проверка звонка"},
            {"ration_crate","Пайки / сортировка упаковок"},
            {"fuel_transfer","Слив топлива / фильтр и воронка"},
            {"main_breaker","Главный рубильник / крышка и рычаг"},
            {"cistern","Цистерна / крышка и осмотр воды"},
            {"fuel_inspection","Топливо / пробка и щуп"},
            {"music","Проигрыватель / пластинка, игла и громкость"},
            {"toolbox","Ящик с инструментами / взять ключ"},{"generator","Генератор / ремонт и запуск"},
            {"pump","Насос / качать воду"},{"radio","Радио / настройка и приём"},
            {"neighbor_signal","Лампа / ответ соседу"},{"storage","Припасы / опись"},{"infirmary","Лечение / повязка"},
            {"supply","Вылазка за припасами"},{"duties","Назначения и дежурство"},{"sleep","Сон и переход смены"},
            {"prayer","Молитвенник"},{"window","Окно / двор"},{"neighbor","Окно / сосед"},{"mirror","Зеркало"},
            {"journal","Журнал и свидетельства"},{"map","Карта"},{"door","Дверь / посетитель"}
        };

        public void OpenTesterMenu()
        {
            if(!TesterMode)return;
            ClearThoughts();ReturnToCorridor();playing=false;transitioning=false;
            CloseModal(false);modalKind="tester";modalUI=Layer("Tester catalog",.93f);
            RectTransform navigation;
            var body=MenuFrame(modalUI,"Тестировщик","ПРОВЕРКА БЕЗ ПРОХОЖДЕНИЯ","F1 — каталог. F2 — выделить место и сохранить замечание. «Заново» — сброс теста.",out navigation);
            foreach(var item in new[]{new[]{"latest","Новое"},new[]{"mechanics","Механики"},new[]{"animation","Анимации"},new[]{"dialogues","Диалоги"},new[]{"texts","Все тексты"},new[]{"story","Сюжет и события"},new[]{"world","Комнаты и свет"}})
            {
                string category=item[0];MenuButton(navigation,item[1],()=>{testerCategory=category;testerPage=0;testerQuery="";OpenTesterMenu();},testerCategory==category);
            }
            Gap(navigation,12);MenuButton(navigation,"Настройки",()=>ShowSettings("sound"));MenuButton(navigation,"Выйти",()=>Application.Quit());
            Small(body,"Выберите проверку. Сцена готовится сразу; действия, анимации и последствия работают как в игре.",18,paper);
            string buildStamp=TesterBuildStamp();if(buildStamp.Length>0)Small(body,buildStamp,15,sage);
            if(testerCategory=="latest")BuildTesterLatest(body);
            else if(testerCategory=="texts")BuildTesterTexts(body);
            else if(testerCategory=="mechanics")
            {
                foreach(var entry in testerMechanics){string id=entry.Key;MenuButton(body,entry.Value,()=>LaunchTesterScenario("mechanics",id));}
                Small(body,"Поздние физические работы — подготовка сумок, бумаги, маршрут, роли, засов, спасение — ниже.",16,warm);
                foreach(var stage in TesterStages().Where(s=>List(Get(s,"actions")).Select(Map).Any(a=>MainlineWorkSystem.Kind(Str(s,"id"),Str(a,"id"))!="")))
                {string id=Str(stage,"id");MenuButton(body,Str(stage,"title",id),()=>LaunchTesterScenario("work",id));}
            }
            else if(testerCategory=="animation"||testerCategory=="dialogues")
            {
                if(testerCategory=="animation")
                {
                    Small(body,"Портреты: спокойствие, настороженность, речь; Хозяин: восемь поз. Движение предметов проверяется в «Механиках».",17,warm);
                    MenuButton(body,"Хозяин / все восемь поз",()=>LaunchTesterScenario("animation","host"));
                    MenuButton(body,"Чёрная карточка / печать текста",()=>LaunchTesterScenario("animation","cinematic"));
                    foreach(string room in new[]{"kitchen","bedroom","infirmary","storage"}){string id=room;MenuButton(body,"Живые персонажи / "+TesterRoomName(id),()=>LaunchTesterScenario("room",id));}
                }
                foreach(var npc in List(Get(TesterContent,"npcs")).Select(Map))
                {string id=Str(npc,"id");if(id=="host")continue;MenuButton(body,Str(npc,"name",id),()=>LaunchTesterScenario(testerCategory=="animation"?"animation":"dialogues",id));}
            }
            else if(testerCategory=="story")
            {
                MenuButton(body,"Вступление / физический пролог",()=>LaunchTesterScenario("story","prologue"));
                foreach(var stage in TesterStages()){string id=Str(stage,"id");MenuButton(body,Str(stage,"title",id),()=>LaunchTesterScenario("stage",id));}
                Small(body,"Все события и варианты ответа",20,warm);
                foreach(var ev in List(Get(TesterContent,"events")).Select(Map)){string id=Str(ev,"id");MenuButton(body,Str(ev,"title",id),()=>LaunchTesterScenario("event",id));}
            }
            else
            {
                foreach(string room in new[]{"kitchen","bedroom","infirmary","storage"}){string id=room;MenuButton(body,TesterRoomName(id),()=>LaunchTesterScenario("room",id));}
                MenuButton(body,"Подвал / насос и генератор",()=>LaunchTesterScenario("world","basement"));
                foreach(var item in new[]{new[]{"day","День"},new[]{"evening","Вечер"},new[]{"night","Ночь"}}){string id=item[0];MenuButton(body,"Коридор / "+item[1],()=>LaunchTesterScenario("world",id));}
            }
            modalBody=body;SyncInput();EnsureTesterToolbar();
        }

        IEnumerable<Dictionary<string,object>> TesterStages()=>List(Get(MainlineSystem.Definition(TesterContent),"stages")).Select(Map);
        string TesterRoomName(string id)=>RoomName(id);
        void EnsureTesterToolbar()
        {
            if(testerToolbar==null)
            {
                testerToolbar=Node("Tester toolbar",canvasRoot);testerToolbar.anchorMin=new Vector2(1,1);testerToolbar.anchorMax=Vector2.one;testerToolbar.pivot=Vector2.one;
                testerToolbar.sizeDelta=new Vector2(540,42);testerToolbar.anchoredPosition=new Vector2(-18,-12);
                var row=testerToolbar.gameObject.AddComponent<HorizontalLayoutGroup>();row.spacing=8;row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=true;
                Choice(testerToolbar,"Каталог · F1",OpenTesterMenu,false,15);
                Choice(testerToolbar,"Заново",()=>{if(testerLastId.Length>0)LaunchTesterScenario(testerLastCategory,testerLastId);else OpenTesterMenu();},false,15);
                Choice(testerToolbar,"Замечание · F2",OpenTesterFeedback,false,15);
            }
            testerToolbar.SetAsLastSibling();
        }
        void UpdateTester()
        {
            if(!TesterMode)return;
            if(Input.GetKeyDown(KeyCode.F1)){OpenTesterMenu();return;}
            if(Input.GetKeyDown(KeyCode.F2)){OpenTesterFeedback();return;}
            if(testerToolbar!=null)testerToolbar.SetAsLastSibling();
        }

        void PrepareTester()
        {
            ClearThoughts();ReturnToCorridor();Model.Changed-=Refresh;
            try
            {
                MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Radio(Model);
                var flags=Map(Get(Model.State,"flags"));flags["basement_unlocked"]=true;flags["generator_wrench_owned"]=true;flags["clock_seen"]=true;
                flags["opening_prologue_finished"]=true;flags["opening_complete"]=true;
                foreach(string npc in new[]{"vera","lev","nina","pavel","arkady","asya","tamara","savva","efim","stepan","roman","ilya","anya","grigory"})
                {var person=AfterTheKnock.C.Npc(Model.State,npc);if(person.Count>0){person["status"]="resident";person["location"]="kitchen";person["current_task"]="";}}
                RoomPlacementSystem.Normalize(Model.State,Model.Content);
                Model.State["pending_event"]=new Dictionary<string,object>();Model.State["visitor"]="";
            }
            finally{Model.Changed+=Refresh;}
            playing=true;menuUI.SetActive(false);transitioning=false;CloseModal();CloseRoom();FocusId="hub";Refresh();SyncInput();EnsureTesterToolbar();
        }

        public void LaunchTesterScenario(string category,string id)
        {
            if(!TesterMode)return;
            testerLastCategory=category;testerLastId=id;
            try
            {
                PrepareTester();
                testerSelectedTextId="";testerSelectedDialogueScene="";
                if(category=="latest"||category=="mechanics"&&(id=="main_breaker"||id=="cistern"||id=="fuel_inspection"||id=="map"||id=="music"||id=="medicine_cabinet"||id=="alarm_clock"||id=="ration_crate"||id=="fuel_transfer"))OpenTesterLatest(id=="map"?"map_inspection":id=="music"?"record_player":id);
                else if(category=="text")OpenTesterText(TesterCatalog.Texts(TesterContent).First(e=>Str(e,"id")==id),testerTextSpeaker);
                else if(category=="work"||category=="stage")
                {
                    if(id=="early_facts")foreach(string flag in new[]{"mainline_clue_lev","mainline_clue_nina","mainline_clues_compared"})Map(Get(Model.State,"flags"))[flag]=true;
                    Model.Changed-=Refresh;
                    try{MainlinePresentationFixture.Work(Model,id);}finally{Model.Changed+=Refresh;}
                    if(id=="denis_decision"||id=="bunker_group")Map(Get(Model.State,"flags"))["mainline_operation_active"]=true;
                    Refresh();var stage=Model.MainlineSnapshot();var option=List(Get(stage,"actions")).Select(Map).FirstOrDefault(a=>category!="work"||MainlineWorkSystem.Kind(id,Str(a,"id"))!="");
                    string room=Str(option,"room",Str(stage,"room"));
                    if(MainlineOperationSceneActive)OpenMainlineOperationScene();
                    else if(IsRoom(room))OpenRoom(room);
                    else World.FocusPointForCapture(room);
                    if(category=="work"&&option!=null)
                    {
                        if(!TryOpenPhysicalMainlineWork(stage,option,room))throw new InvalidOperationException("Физическая работа недоступна: "+id);
                        if(modalKind!="mainline_work")throw new InvalidOperationException("Сцена работы не открылась: "+id);
                    }
                    else OpenMainlinePoint(room);
                }
                else if(category=="room")OpenRoom(id);
                else if(category=="world")
                {
                    if(id=="basement"){OpenBasement();World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);}
                    else{Model.State["minute"]=id=="night"?1260:id=="evening"?1080:600;Map(Get(Model.State,"flags"))["cycle_phase"]=id=="night"?"night":id=="evening"?"evening":"morning";Refresh();}
                }
                else if(category=="animation")OpenTesterAnimation(id);
                else if(category=="dialogues")OpenTesterDialogues(id);
                else if(category=="event")
                {
                    var ev=List(Get(TesterContent,"events")).Select(Map).First(e=>Str(e,"id")==id);
                    Model.Content["events"]=new List<object>{AfterTheKnock.D.Clone(ev)};
                    Model.State["day"]=Int(ev,"day",2);Model.State["minute"]=Int(ev,"minute",480);Model.State["pending_event"]=AfterTheKnock.D.Clone(ev);ShowEvent(Map(Get(Model.State,"pending_event")));
                }
                else if(category=="story")ReplayPrologue();
                else
                {
                    if(id=="toolbox"){Map(Get(Model.State,"flags"))["generator_wrench_owned"]=false;OpenToolboxInteraction();}
                    else if(id=="neighbor_signal")
                    {
                        var request=List(Get(Map(Get(Model.Content,"exterior")),"neighbor")).Select(Map).First(e=>Str(e,"id")=="neighbor_request");
                        Model.State["day"]=Int(request,"day");Model.State["minute"]=Int(request,"minute");Refresh();OpenItemInteraction(id);
                    }
                    else if(new[]{"generator","pump","radio","storage","infirmary"}.Contains(id))
                    {
                        if(id=="generator"){Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Model.State["minute"]=1080;Model.State["generator"]=68d;}
                        if(id=="storage"||id=="infirmary")OpenRoom(id);OpenItemInteraction(id);
                        if(modalKind!="item")throw new InvalidOperationException(noticeText!=null?noticeText.text:"Предмет не открылся: "+id);
                    }
                    else if(id=="supply")
                    {
                        Model.Changed-=Refresh;try{MainlinePresentationFixture.Work(Model,"pavel_useful");}finally{Model.Changed+=Refresh;}
                        var flags=Map(Get(Model.State,"flags"));flags["mainline_pharmacy_verified"]=true;flags["mainline_host_waiting"]=false;flags["mainline_operation_active"]=false;flags["cycle_phase"]="night";Model.State["minute"]=1260;
                        OpenRoom("storage");OpenSupplyTripPrepare();
                    }
                    else if(id=="duties"){Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Model.State["minute"]=1080;OpenRoom("kitchen");OpenDutyBoard();}
                    else if(id=="sleep"){OpenRoom("bedroom");OpenManualSleep();}
                    else if(id=="prayer"){Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Model.State["minute"]=1080;OpenRoom("bedroom");OpenPrayerBook();}
                    else if(id=="door")
                    {
                        Map(Get(Model.State,"flags"))["cycle_phase"]="night";Model.State["minute"]=1260;
                        foreach(var person in Map(Get(Model.State,"npcs")).Values.Select(Map))
                        {string personId=Str(person,"id");person["status"]=personId=="vera"?"resident":personId=="lev"?"visitor":"outside";person["location"]=personId=="vera"?"bedroom":"outside";person["room_slot"]="";}
                        RoomPlacementSystem.Normalize(Model.State,Model.Content);Model.State["visitor"]="lev";SelectObject("door");
                    }
                    else SelectObject(id);
                }
                EnsureTesterToolbar();Debug.Log("TESTER_SCENARIO_OK: "+category+"/"+id);
            }
            catch(Exception error)
            {
                Debug.LogException(error);var body=Overlay("tester_error",850);Heading(body,"Проверка не открылась",36);Paragraph(body,error.Message,20);Choice(body,"Вернуться в каталог",OpenTesterMenu,true,21);
            }
        }

        void OpenTesterAnimation(string id)
        {
            if(id=="cinematic"){ShowCinematicCard("Я всё ещё помню тишину перед первым стуком.",()=>OpenTesterAnimation("cinematic"));return;}
            var body=Overlay("npc",820);Heading(body,id=="host"?"Хозяин / анимации":Str(Npc(id),"name",id),40);
            if(id=="host")
            {
                IllustrationAside(Art(CharacterArtwork.DoorPath(id),()=>null),true);
                var portrait=modalUI.GetComponentsInChildren<Image>().First(i=>i.name=="Conversation illustration");
                activePortrait=portrait.gameObject.AddComponent<PortraitMotion>();activePortrait.ConfigureDoor(portrait,id,"neutral");
                for(int pose=1;pose<=8;pose++){int selected=pose;Choice(body,"Поза "+pose,()=>activePortrait.SetHostPose(selected),false,20);}
            }
            else
            {
                PortraitAside(id);Choice(body,"Спокойное состояние",()=>activePortrait?.SetMood(id,"neutral"),false,21);Choice(body,"Настороженность",()=>activePortrait?.SetMood(id,"alert"),false,21);
                var line=Paragraph(body,"",22);MakeDialogue(line,id,"Проверка живого портрета: я говорю, двигаюсь и реагирую. Можно сверить дыхание, движение и смену состояния.");
                Choice(body,"Повторить речь",()=>MakeDialogue(line,id,"Проверка живого портрета: я говорю, двигаюсь и реагирую."),false,21);
            }
            Choice(body,"Каталог",OpenTesterMenu,false,19);
        }

        void OpenTesterDialogues(string id)
        {
            var body=Overlay("tester_dialogues",900);Heading(body,Str(Npc(id),"name",id),40);
            Small(body,"Предпросмотр реплик: выберите любую сцену и ответ.",17,warm);
            Choice(body,"Разговор в игровом состоянии",()=>OpenNpc(id),true,21);
            var story=Model.PersonalStoryDefinition(id);
            foreach(var scene in List(Get(story,"scenes")).Select(Map))
            {
                var selected=scene;Choice(body,Str(scene,"title",Str(scene,"id","Сцена")),()=>OpenTesterDialogueScene(id,selected),false,20);
            }
            foreach(var entry in TesterCatalog.Texts(TesterContent,Str(Npc(id),"name",id)).Where(e=>Str(e,"id").Contains("npcs")||Str(e,"id").Contains("character_stories")))
            {var selected=entry;Choice(body,TesterCaption(Str(entry,"title")),()=>OpenTesterText(selected,id),false,18);}
            Choice(body,"Каталог",OpenTesterMenu,false,19);
        }
        void OpenTesterDialogueScene(string id,Dictionary<string,object> scene,string reply="")
        {
            testerSelectedDialogueScene=id+"/"+Str(scene,"id");
            var body=Overlay("npc",850);PortraitAside(id);Heading(body,Str(scene,"title",Str(Npc(id),"name",id)),38);
            string text=reply.Length>0?reply:Str(scene,"opening",Str(scene,"text"));
            var line=Paragraph(body,"",22);MakeDialogue(line,id,text);
            foreach(var option in List(Get(scene,"choices")).Select(Map))
            {
                var selected=option;Choice(body,Str(option,"text",Str(option,"label","Ответ")),()=>OpenTesterDialogueScene(id,scene,Str(selected,"npc_reply",Str(selected,"result",Str(selected,"text")))),false,20);
            }
            Choice(body,"Повторить сцену",()=>OpenTesterDialogueScene(id,scene),false,19);Choice(body,"Другие диалоги",()=>OpenTesterDialogues(id),false,19);
        }

        string TesterCaption(string title)=>title.Length>95?title.Substring(0,92)+"…":title;
        void BuildTesterTexts(RectTransform body)
        {
            Small(body,"Поиск по словам, персонажу или названию. Enter применяет поиск. Тексты взяты из текущего содержимого игры.",16,warm);
            Small(body,"Введите слова для поиска:",15,paper);
            var inputRoot=Node("Tester text search",body);inputRoot.gameObject.AddComponent<LayoutElement>().preferredHeight=48;
            inputRoot.gameObject.AddComponent<Image>().color=new Color(.12f,.14f,.13f,1);
            var input=inputRoot.gameObject.AddComponent<InputField>();var line=Text("",inputRoot,20,paper,bodyFont);Fill(line.rectTransform,12,8,12,8);input.textComponent=line;
            input.text=testerQuery;input.onEndEdit.AddListener(value=>{if(TesterFeedbackActive||!input.gameObject.activeInHierarchy||modalKind!="tester"||testerCategory!="texts"||value==testerQuery)return;testerQuery=value;testerPage=0;StartCoroutine(ApplyTesterSearch());});
            testerTexts=TesterCatalog.Texts(TesterContent,testerQuery);int pages=Math.Max(1,(testerTexts.Count+23)/24);testerPage=Mathf.Clamp(testerPage,0,pages-1);
            Small(body,"Найдено: "+testerTexts.Count+" · страница "+(testerPage+1)+" / "+pages,17,paper);
            if(testerPage>0)MenuButton(body,"← Предыдущие",()=>{testerPage--;OpenTesterMenu();});
            foreach(var entry in testerTexts.Skip(testerPage*24).Take(24)){var selected=entry;MenuButton(body,TesterCaption(Str(entry,"title")),()=>OpenTesterText(selected));}
            if(testerPage<pages-1)MenuButton(body,"Следующие →",()=>{testerPage++;OpenTesterMenu();});
        }
        void OpenTesterText(Dictionary<string,object> entry,string speaker="")
        {
            testerLastCategory="text";testerLastId=Str(entry,"id");testerSelectedTextId=Str(entry,"id");testerTextSpeaker=speaker;
            var body=Overlay("tester_text",1000);Heading(body,TesterCaption(Str(entry,"title")),31);Small(body,Str(entry,"id"),13,sage);
            // Full text stays readable at once; optional preview uses actual game pacing.
            Paragraph(body,Str(entry,"text"),22);
            Choice(body,"Как в игре / печать и страницы",()=>{
                var preview=Overlay("npc",850);if(speaker.Length>0)PortraitAside(speaker);Heading(preview,TesterCaption(Str(entry,"title")),30);
                MakeDialogue(Paragraph(preview,"",22),speaker,Str(entry,"text"));Choice(preview,"Полный текст",()=>OpenTesterText(entry,speaker),false,20);
            },true,20);
            Choice(body,speaker.Length>0?"К диалогам":"К поиску",()=>{if(speaker.Length>0)OpenTesterDialogues(speaker);else OpenTesterMenu();},false,20);
        }
        System.Collections.IEnumerator ApplyTesterSearch()
        {
            yield return null;
            if(modalKind=="tester"&&testerCategory=="texts")OpenTesterMenu();
        }
    }
}
