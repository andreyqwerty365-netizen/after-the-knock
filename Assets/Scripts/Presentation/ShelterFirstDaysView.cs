using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        Text firstDaysHint,soundCaption;RectTransform soundCaptionRoot;float soundCaptionUntil;int prologueGeneration;
        void BuildFirstDaysHUD()
        {
            firstDaysHint=At("",canvasRoot,993,70,700,30,14,paper);firstDaysHint.name="First days quiet guidance";firstDaysHint.alignment=TextAnchor.MiddleRight;firstDaysHint.raycastTarget=false;firstDaysHint.rectTransform.anchorMin=firstDaysHint.rectTransform.anchorMax=Vector2.one;firstDaysHint.rectTransform.pivot=Vector2.one;firstDaysHint.rectTransform.anchoredPosition=new Vector2(-48,-70);Shadow(firstDaysHint);
            soundCaptionRoot=Node("Sound caption overlay",canvasRoot);Bottom(soundCaptionRoot,0,210,880,42);
            var backing=soundCaptionRoot.gameObject.AddComponent<Image>();backing.color=new Color(.025f,.03f,.028f,.85f);backing.raycastTarget=false;
            soundCaption=Text("",soundCaptionRoot,15,paper);soundCaption.name="Sound subtitles";Fill(soundCaption.rectTransform,12,4,12,4);soundCaption.alignment=TextAnchor.MiddleCenter;soundCaption.raycastTarget=false;Shadow(soundCaption);soundCaptionRoot.gameObject.SetActive(false);
        }
        void RefreshFirstDaysHUD()
        {
            if(Model==null)return;RefreshSituationThoughts();string goal=CompactHudGoal();
            if(firstDaysHint==null)return;
            firstDaysHint.text=goal;
            firstDaysHint.gameObject.SetActive(playing&&!transitioning&&!cinematicActive&&modalUI==null&&goal.Length>0);
        }
        string CompactHudGoal()
        {
            string goal="";
            if(OpeningSystem.Active(Model.State)){string step=OpeningSystem.NextStep(Model.State);goal=step=="generator"&&MainBreakerSystem.Enabled(Model.State)&&FirstDaysSystem.GeneratorRunning(Model.State)?"Подключить дом · рубильник у лестницы":OpeningHudGoal(step);}
            else if(Model.MainlineEnabled)
            {
                var stage=Model.MainlineSnapshot();goal=Str(stage,"title");
                if(goal.Length>0)goal+=" · "+(Bool(stage,"can_wait")?(StoryMode?"перейти к следующему событию":"дождаться назначенного времени"):MainlinePlaceName(Str(stage,"next_room",Str(stage,"room"))));
            }
            else goal=Str(FirstDaysSystem.Checklist(Model.State).FirstOrDefault(t=>!Bool(t,"done")),"label");
            if(goal.Length==0)return "";
            string shortcut=" · "+GamePreferences.KeyLabel("plan")+" — план";int limit=Mathf.Max(1,80-shortcut.Length);
            if(goal.Length>limit)goal=goal.Substring(0,limit-1).TrimEnd()+"…";
            return goal+shortcut;
        }
        static string OpeningHudGoal(string step)
        {
            switch(step)
            {
                case "prologue":return "Послушать рацию и дойти до усадьбы";
                case "vera":return "Поговорить с Верой · кухня";
                case "water":return "Проверить цистерну · подвал";
                case "fuel":return "Проверить бак генератора · подвал";
                case "generator":return "Запустить генератор · подвал";
                case "repair":return "Починить генератор · подвал";
                case "bunker_contact":return "Передать отчёт в бункер · радио на кухне";
                case "radio":return "Принять сводку · радио в коридоре";
                case "fresh_radio":return "Принять свежую сводку · радио";
                case "sky":return "Проверить двор · окно на кухне";
                case "window_close":return "Закрыть окно во двор · кухня";
                case "neighbor_close":return "Закрыть окно соседа · у входной двери";
                case "night_fuel":return "Подготовить топливо через фильтр · генератор в подвале";
                case "night_rations":return "Разобрать банки в ящике · пайки на кухне";
                case "ration":return "Выбрать паёк · кухня";
                case "watch":return "Договориться о дежурстве · спальня";
                case "night_start":return "Завершить вечер · кровать в спальне";
                case "night_wait":return "Дождаться стука · часы и входная дверь";
                case "visitor":return "Ответить на стук · входная дверь";
                case "night_rest":return "Отдохнуть до утра · спальня";
                case "morning_after":return "Поговорить с Верой · кухня";
                default:return "";
            }
        }
        void SoundSubtitle(string text)
        {if(soundCaption==null||PlayerPrefs.GetFloat("sound_subtitles",1)<.5f)return;soundCaption.text=text;soundCaptionUntil=TesterPresentationPause.Time(this)+4;soundCaptionRoot.gameObject.SetActive(playing);soundCaptionRoot.SetAsLastSibling();}
        void UpdateFirstDaysHUD(){ArrangeRoomControls();if(firstDaysHint!=null)firstDaysHint.gameObject.SetActive(playing&&!transitioning&&!cinematicActive&&modalUI==null&&firstDaysHint.text.Length>0);if(firstDaysHint!=null&&firstDaysHint.gameObject.activeSelf)firstDaysHint.transform.SetAsLastSibling();if(soundCaption==null)return;Bottom(soundCaptionRoot,0,210,Mathf.Min(880,canvasRoot.rect.width-40),42);if(TesterPresentationPause.Time(this)>soundCaptionUntil||PlayerPrefs.GetFloat("sound_subtitles",1)<.5f)soundCaption.text="";soundCaptionRoot.gameObject.SetActive(playing&&soundCaption.text.Length>0&&modalKind!="npc"&&modalKind!="intro");if(soundCaptionRoot.gameObject.activeSelf)soundCaptionRoot.SetAsLastSibling();}
        float ActualGeneratorPower()
        {return FirstDaysSystem.PowerOn(Model.State)&&Float(Model.State,"generator",68)>10&&Float(Map(Get(Model.State,"resources")),"fuel")>0?Mathf.Clamp01(Float(Model.State,"generator",68)/100f)*(Str(Map(Get(Model.State,"flags")),"power_route","corridor")=="corridor"?1f:.28f):0;}
        float EngineSoundPower
        {
            get
            {
                var source=prologueReplay&&replayOpening!=null?replayOpening:Model;if(!MainBreakerSystem.Enabled(source.State))return ActualGeneratorPower();
                var flags=Map(Get(source.State,"flags"));if(!Bool(flags,"opening_prologue_finished")&&Int(flags,"opening_prologue_step")<3)return 0;
                return FirstDaysSystem.GeneratorRunning(source.State)&&Float(source.State,"generator",68)>10&&Float(Map(Get(source.State,"resources")),"fuel")>0?Mathf.Clamp01(Float(source.State,"generator",68)/100f):0;
            }
        }
        void SyncCellarPower(){if(World?.Basement!=null){World.Basement.SetPower(FirstDaysSystem.PowerOn(Model.State)&&Float(Model.State,"generator",68)>10&&Float(Map(Get(Model.State,"resources")),"fuel")>0);World.Basement.SetElectricalLightEnabled(ElectricLightsOn);World.Basement.SetToolOwned(Bool(Map(Get(Model.State,"flags")),"generator_wrench_owned"));World.Basement.Toolbox?.SetState(Model.ToolboxSnapshot());atmosphere?.SetCellarLampPowered(World.Basement.HasPower&&World.Basement.SwitchOn&&ElectricLightsOn);}}
        void RestoreCellarSwitch(){var f=Map(Get(Model.State,"flags"));if(World?.Basement!=null)World.Basement.SetSwitch(!f.ContainsKey("basement_switch_on")||Bool(f,"basement_switch_on"));}

        void ShowPrologueScene(int index)
        {
            if(AuthoredPrologue){ShowAuthoredPrologueScene(index);return;}
            if(index>=4){FinishPrologue();return;}
            CloseModal(false);modalKind="intro";modalUI=Layer("Illustrated prologue",1);var expected=modalUI;int generation=++prologueGeneration;
            var frame=Node("Prologue illustrated frame",modalUI.transform).gameObject.AddComponent<RawImage>();Fill(frame.rectTransform);frame.texture=Resources.Load<Texture2D>("Art/Events/prologue_atlas");frame.raycastTarget=false;
            frame.uvRect=new Rect(index%2*.5f,index<2?.5f:0,.5f,.5f);
            var shade=Image("Prologue bottom shade",modalUI.transform,FadeSprite(true));BottomFull(shade.rectTransform,0,380);shade.color=new Color(0,0,0,.94f);
            string[] titles={"Последняя еда","На поверхности","Не оглядывайся","Дом без света"};
            string[] lines={"В бункере закончились запасы. Радио обещало убежище в старой усадьбе. Мы с Верой решили идти первыми.","Шлюз открылся. На поверхности было слишком тихо. Только адрес на клочке бумаги — и дорога через лес.","Между деревьями двигалась фигура. Вера ускорила шаг. За нашими спинами кто-то повторял звук её дыхания.","Ключ лежал под ковриком. Мы закрыли дверь изнутри. Дом пустовал, но из подвала доносилось ровное гудение двигателя. До первого стука ещё оставалось время."};
            var title=At(titles[index],modalUI.transform,92,585,1130,62,46,paper,displayFont);Shadow(title);
            var line=At(lines[index],modalUI.transform,97,659,1120,100,22,paper);Shadow(line);
            var controls=Node("Prologue controls",modalUI.transform);BottomLeft(controls,92,34,1240,55);Horizontal(controls,60);var next=Choice(controls,index==3?"Войти в дом":"Дальше",()=>ShowPrologueScene(index+1),true,23);Choice(controls,"Пропустить вступление",FinishPrologue,false,19);
            if(index==0||index==1||index==3)
            {
                next.interactable=false;string action=index==0?"Поймать сообщение радио":index==1?"Удерживать ручку шлюза":"Проверить выключатель";
                var actionRow=Node("Prologue short interaction",modalUI.transform);Box(actionRow,97,490,700,58);var button=Choice(actionRow,action,()=>{},true,19);Fill(button.GetComponent<RectTransform>());
                if(index==1){var hold=button.gameObject.AddComponent<ItemHoldInput>();hold.Holding=seconds=>line.text="Ручка идёт туго. Удерживайте её две секунды, пока шлюз не откроется.";hold.Released=seconds=>{if(seconds<1.8f){line.text="Шлюз ещё закрыт. Подержите ручку чуть дольше.";return;}line.text=lines[index];next.interactable=true;button.interactable=false;atmosphere?.PlayDoor(true);};}
                else button.onClick.AddListener(()=>{next.interactable=true;button.interactable=false;line.text=index==0?"«Старая усадьба у лесной дороги. В доме есть запас воды. Не открывайте после третьего стука». Адрес мы переписали на бумагу.":"Щелчок выключателя — лампочка загорается. Значит, генератор в подвале ещё работает.";if(index==0&&sounds&&radioNoise)sounds.PlayOneShot(radioNoise,.5f);else Tick();});
            }
            var count=At((index+1)+" / 4",modalUI.transform,1290,45,96,32,14,sage,utilityFont);SyncInput();
            if(Application.isPlaying)StartCoroutine(AdvancePrologue(expected,frame,index,generation));
        }
        IEnumerator AdvancePrologue(GameObject expected,RawImage frame,int index,int generation)
        {
            for(float t=0;t<7.5f&&modalUI==expected&&generation==prologueGeneration;t+=Time.unscaledDeltaTime)
            {
                float progress=Mathf.Clamp01(t/7.5f)*GamePreferences.MotionScale;frame.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,1.045f,progress);frame.rectTransform.anchoredPosition=new Vector2((index%2==0?1:-1)*progress*14,progress*5);yield return null;
            }
            if(modalUI!=expected||generation!=prologueGeneration)yield break;
            // Reading and the short actions determine when the player continues.
        }
        void FinishPrologue(){if(AuthoredPrologue){SkipAuthoredPrologue();return;}prologueGeneration++;CloseModal(false);if(prologueReplay){prologueReplay=false;SyncInput();return;}Model.NewGame();Model.Perform("tutorial_start");RestoreCellarSwitch();BeginGame();SoundSubtitle("[Вера тихо дышит рядом. В доме нет света.]");}

        string generatorMenuPage="service";
        void RenderGeneratorControls(Transform body)
        {
            bool first=!FirstDaysSystem.GeneratorRunning(Model.State);Eyebrow(body,"СОСТОЯНИЕ / "+Int(Model.State,"generator",68)+"%");
            if(OpeningSystem.Active(Model.State))
            {
                var flags=Map(Get(Model.State,"flags"));
                if(!Bool(flags,"opening_water_checked")){Paragraph(body,"В подвале, у насоса, цистерна с водой. Проверю её, прежде чем готовить дом к заселению.",21);Choice(body,"Проверить воду в цистерне",()=>FirstDaysAction("opening_check_water",null),true,22);return;}
                if(!Bool(flags,"opening_fuel_checked")){Paragraph(body,"Проверю уровень топлива в баке генератора — и заодно, нет ли утечки.",21);Choice(body,"Проверить бак генератора",()=>FirstDaysAction("opening_check_fuel",null),true,22);return;}
                if(first){Paragraph(body,"Корпус качается на опоре. Проверяю бак: топливо есть, трубка влажная. Сначала осмотрю крепление, потом уже потянусь к стартеру.",21);Small(body,(StoryMode?"Топливо уже в баке":"5 минут · топливо уже в баке"),16,warm);Choice(body,"Подготовить запуск",OpenGeneratorSequence,true,22);}
                else {Paragraph(body,FirstDaysSystem.PowerOn(Model.State)?"Двигатель держит обороты, свет есть. Поднимусь к радио — нужно понять, что вокруг творится. Большой ремонт пока не требуется.":"Двигатель работает. Свет отключён общим рубильником на верхней площадке лестницы — подключу его, прежде чем пользоваться электричеством. Ремонт двигателя сейчас не требуется.",21);Choice(body,"Вернуться к памятке",OpenFirstDaysPlan,true,21);}
                return;
            }
            var tabs=Row(body,44);foreach(string tab in new[]{"service","power","notes"}){string selected=tab;Choice(tabs,tab=="service"?"Ремонт":tab=="power"?"Питание":"Осмотр",()=>{generatorMenuPage=selected;RenderObject("generator");},generatorMenuPage==tab,18);}
            if(generatorMenuPage=="notes"){Choice(body,"Признаки и метка",()=>OpenAuthoredInvestigation("generator"),true,20);Choice(body,"Осмотреть следы"+DurationLabel(8),()=>InspectDevelopment("generator"),false,19);return;}
            if(generatorMenuPage=="service"){
            Paragraph(body,first?"Двигатель заглох. Подготовьте запуск по шагам.":"Осмотрите неисправность и подготовьте двигатель к запуску.",20);
            Small(body,first?(StoryMode?"Топливо уже в баке":"5 минут · топливо уже в баке")+EnergyLabel(OpeningSystem.Active(Model.State)?"opening_generator_start":"generator_sequence"):"Ремонт: 2 материала · 1 топливо"+DurationLabel(Model.ActionDuration("repair"))+EnergyLabel("repair"),16,warm);
            Choice(body,first?"Подготовить запуск":"Ремонтировать вручную",OpenGeneratorSequence,true,22);
            if(!first)Choice(body,"Выбрать механика",()=>OpenRoomTask("repair","basement"),false,20);
            if(!OpeningSystem.Active(Model.State)&&Float(Model.State,"generator")<90)AddStoryGeneratorDiagnostic(body);return;}
            if(!first){Heading(body,"Распределить питание",29);Small(body,"Усилена одна линия. Свечи продолжают гореть при отключении питания.",17,sage);
                foreach(string id in new[]{"corridor","infirmary","pump"}){string route=id;string label=id=="corridor"?"Коридор · ярче путь и замки":id=="infirmary"?"Лазарет · лечение +3 здоровья":"Насос · +1 вода при осмотре";Choice(body,label,()=>FirstDaysAction("power_route",Payload("room",route)),Str(Map(Get(Model.State,"flags")),"power_route","corridor")==id,19);}
            }else Small(body,"Сначала запустите генератор.",19,warm);
        }
        void OpenGeneratorSequence(){OpenItemInteraction("generator");}
        void FirstDaysAction(string action,Dictionary<string,object> payload)
        {if(action=="opening_check_water"&&CisternInspectionSystem.Enabled(Model.State)){OpenCisternInspection();return;}if(action=="opening_check_fuel"&&FuelInspectionSystem.Enabled(Model.State)){OpenFuelInspection();return;}var result=Model.Perform(action,payload);Refresh();if(modalKind=="event"||modalKind=="ending")return;if(result.Ok&&action=="generator_sequence")SoundSubtitle("[Генератор схватывает. Лампочка гудит.]");ShowTransientActionResult("firstdays_result",result.Ok?"Проверка завершена":"Пока не получилось",result.Message);}
        void ShowTransientActionResult(string kind,string title,string message)
        {
            var body=Overlay(kind,850);Heading(body,title,38);
            var line=Paragraph(body,"",22);line.name="Action result speech";
            MakeTransientDialogue(line,"",message,CloseModal);
        }
        void OpenPatrol(string room)
        {
            var body=Overlay("patrol",780);Heading(body,"Кто сейчас в комнате?",43);Paragraph(body,(StoryMode?"Осмотрите комнату и пересчитайте людей, включая изолированных. Ушедшие на вылазку здесь не находятся. Выберите число.":"Осмотрите комнату и пересчитайте людей, включая изолированных. Ушедшие на вылазку здесь не находятся. Выберите число; проверка займёт 5 минут."),21);
            int maximum=Mathf.Max(3,Model.Entities().Count(p=>AfterTheKnock.C.IsResident(p))+1);RectTransform row=null;
            for(int count=0;count<=maximum;count++){if(count%6==0)row=Row(body,52);int chosen=count;Choice(row,chosen.ToString(),()=>FirstDaysAction("patrol_check",new Dictionary<string,object>{{"room",room},{"count",chosen}}),false,20);}
            Choice(body,"Вернуться и пересчитать",CloseModal,true,20);
        }
        void AddRiskyTests(Transform body,string source)
        {
            if(OpeningSystem.Active(Model.State))return;
            if(!RoomPlacementSystem.Enabled(Model.Content))return;string[] tests=source=="radio"?new[]{"silence"}:source=="basement_tools"?new[]{"offering"}:new[]{"echo"};
            foreach(string test in tests){string selected=test;Choice(body,test=="silence"?"Опыт: оборвать эфир":test=="offering"?"Опыт: оставить предмет у шкафа":"Опыт: ответить на три удара",()=>OpenRiskForecast(selected),false,19);}
        }
        void OpenFirstDaysPlan()
        {
            var checklist=FirstDaysSystem.Checklist(Model.State);if(checklist.Count==0){OpenDayPlan();return;}
            var body=Overlay("firstdays_plan",880);Eyebrow(body,"ПЕРВЫЕ ДНИ / ДЕНЬ "+Int(Model.State,"day",1));Heading(body,"Освоиться в доме",46);Paragraph(body,FirstDaysSystem.Goal(Model.State),21);
            AddNightPreparationSummary(body);
            if(StoryMode)RenderStoryProgression(body);
            var shownSteps=OpeningSystem.Active(Model.State)?checklist.Where(step=>Bool(step,"done")).Reverse().Take(3).Reverse():checklist;
            foreach(var step in shownSteps)Small(body,(Bool(step,"done")?"✓ ":"○ ")+Str(step,"label")+(Bool(step,"optional")?" · по желанию":""),19,Bool(step,"done")?sage:paper);
            Gap(body,14);Small(body,OpeningSystem.Active(Model.State)?"Памятка сохраняет выполненное. Следующее дело появится после текущего.":"Памятка сохраняет выполненные шаги. Можно исследовать дом в своём порядке.",17,sage);
            if(OpeningSystem.Active(Model.State))
            {
                if(Model.TimeCycleEnabled){string step=OpeningSystem.NextStep(Model.State);if(step=="night_start"||step=="night_rest")Choice(body,"К своей кровати",()=>GoToActivityRoom("bedroom"),true,21);}
                else {if(Bool(Map(Get(Model.State,"flags")),"opening_prepared")&&!Bool(Map(Get(Model.State,"flags")),"opening_visitor_resolved"))Choice(body,"Передохнуть до первого стука",()=>{CloseModal();Act("next_night");},true,21);
                if(Bool(Map(Get(Model.State,"flags")),"opening_visitor_resolved"))Choice(body,"Передохнуть до утра",()=>{CloseModal();Act("next_morning");},true,21);}
                if(!Model.TimeCycleEnabled)Choice(body,"Завершить подсказки · я уже знаю дом",()=>{Act("opening_skip");CloseModal();},false,18);
            }
            else Choice(body,"Обычные дела усадьбы",OpenDayPlan,false,21);
            Choice(body,"Вернуться в дом",CloseModal,true,22);
        }
        void OpenRiskForecast(string test)
        {
            var body=Overlay("risk_forecast",790);Eyebrow(body,"ДОБРОВОЛЬНАЯ ПРОВЕРКА");Heading(body,"Дом может ответить",43);Paragraph(body,(StoryMode?"Риск известен заранее: −2 рассудка и усиление тревоги в доме. Проверка даст наблюдение, которое может помочь распознать источник звука. Её можно пропустить.":"Риск известен заранее: 10 минут, −2 рассудка и усиление тревоги в доме. Проверка даст наблюдение, которое может помочь распознать источник звука. Её можно пропустить."),21);
            Paragraph(body,test=="echo"?"Вы повторите три удара у двери и послушаете, откуда придёт ответ.":test=="offering"?"Вы оставите пуговицу у шкафа и проверите, сдвинул ли её кто-то без людей поблизости.":"Вы отключите радио посреди чужой фразы и прислушаетесь к тишине.",20);
            Choice(body,"Провести проверку"+EnergyLabel("risky_test",Payload("test",test)),()=>FirstDaysAction("risky_test",Payload("test",test)),true,21);Choice(body,"Оставить на потом",CloseModal,false,21);
        }
        bool SelectCellarObject(string id)
        {
            if(id=="fuel_inspection"||id=="generator"&&OpeningSystem.Active(Model.State)&&OpeningSystem.NextStep(Model.State)=="fuel"&&FuelInspectionSystem.Enabled(Model.State)){OpenFuelInspection();return true;}
            // Initial inspection and the authored repair keep priority over preparing a spare canister.
            if(id=="generator"&&Bool(Map(Get(Model.State,"flags")),"opening_fuel_checked")&&FirstDaysSystem.GeneratorRunning(Model.State)&&TryOpenNightPreparation("fuel"))return true;
            if(id=="main_breaker"){OpenMainBreakerInteraction();return true;}
            if(id=="cistern"){OpenCisternInspection();return true;}
            if(id=="basement"||id=="basement_stairs"){OpenBasement();return true;}
            if(id=="basement_switch")
            {
                World.Basement.ToggleSwitch();atmosphere?.SetCellarLampPowered(World.Basement.SwitchOn&&World.Basement.HasPower);Map(Get(Model.State,"flags"))["basement_switch_on"]=World.Basement.SwitchOn;
                SoundSubtitle(World.Basement.HasPower&&World.Basement.SwitchOn?"[Щелчок выключателя. Лампочка оживает.]":World.Basement.HasPower?"[Щелчок. Свет гаснет.]":"[Щелчок выключателя. Света нет.]");
                string noPower=MainBreakerSystem.Enabled(Model.State)&&FirstDaysSystem.GeneratorRunning(Model.State)&&!MainBreakerSystem.Connected(Model.State)?"Двигатель работает. Поднимите главный рубильник на верхней площадке лестницы в подвал.":Float(Map(Get(Model.State,"resources")),"fuel")<=0?"Нет топлива. Проверьте бак генератора.":"Нет питания. Сначала запустите генератор.";
                Notice(World.Basement.SwitchOn&&World.Basement.HasPower?"Лампочка включена.":World.Basement.HasPower?"Лампочка выключена.":noPower);return true;
            }
            if(id=="pump")
            {if(OpeningSystem.Active(Model.State)&&!Bool(Map(Get(Model.State,"flags")),"opening_water_checked")){if(CisternInspectionSystem.Enabled(Model.State))OpenCisternInspection();else FirstDaysAction("opening_check_water",null);return true;}if(!Bool(Map(Get(Model.State,"flags")),"basement_unlocked")){var result=Model.Perform("basement_unlock");if(!result.Ok){Notice(result.Message,warm);return true;}}OpenItemInteraction("pump");return true;}
            if(id=="basement_hatch"){mapPage="service_hatch";FocusId="map";RenderObject("map");return true;}
            if(id=="basement_cabinet"){var body=Overlay("cellar_cabinet",780);Heading(body,"Старый шкаф",45);Paragraph(body,"Дверцы разбухли от сырости. На ручке — обрывок тёмной ткани. На полу рядом — старые царапины.",21);Choice(body,"Отойти",CloseModal,true,20);return true;}
            if(id=="basement_tools"){OpenToolboxInteraction();return true;}
            if(id=="basement_wrench"){
                string phase=Model.Phase();int day=Int(Model.State,"day");
                System.Func<bool> relevant=()=>playing&&Int(Model.State,"day")==day&&Model.Phase()==phase&&FirstDaysSystem.WrenchHintRelevant(Model.State);
                if(Bool(Map(Get(Model.State,"flags")),"generator_wrench_owned")){ShowThought("Ключ при мне. Вернусь к генератору.",relevant);return true;}
                OpenToolboxInteraction();return true;
            }
            return false;
        }
        void AddSoundSubtitleSetting(Transform body){SoundCaptionToggle(body);}
    }
}
