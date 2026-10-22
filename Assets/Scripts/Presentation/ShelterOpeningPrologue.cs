using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        GameModel replayOpening;
        Text prologueStatus,prologueSignal,prologueNarrator,prologueSpeechSpeaker;
        RectTransform prologueSpeechRoot;
        Button prologueNext,prologueArrivalSwitch;
        PrologueTextReveal prologueTransmission;
        Slider prologueTuning;
        bool prologueAddressReported,prologueSpeechActive,buildingPrologue;
        int radioSpeechPage,prologueSpeechPage;
        string prologueReceived="",prologueSpeechKey="";
        readonly OpeningSpeechTiming prologueSpeechTiming=new OpeningSpeechTiming();
        readonly List<KeyValuePair<string,string>> prologueCards=new List<KeyValuePair<string,string>>();
        const string PrologueBroadcast="«Всем выжившим. У лесной дороги, за старым мостом, есть усадьба. В доме — цистерна с питьевой водой и рабочий генератор. Приходите после заката: прямой солнечный свет обжигает, туман от него не защищает. Повторяю: усадьба за старым мостом».";
        const string PrologueVeraReply="«Так раньше служебные сводки читали. Сначала ориентир, потом адрес ещё раз. Может, там и правда кто-то остался».";
        const string PrologueHeroReply="Я нажал передачу на переносной рации, назвал ориентиры бункера и имена оставшихся. В ответ: «Виктор. Принял». Теперь о нас знают. Надеюсь, помогут.";
        bool PrologueNarrationComplete=>!prologueSpeechActive||prologueNarrator!=null&&prologueNarrator.GetComponent<PrologueTextReveal>().IsComplete;
        bool AuthoredPrologue=>!DiagnosticCapture||Array.IndexOf(Environment.GetCommandLineArgs(),"-firstHourCapture")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-mainBreakerCapture")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-cisternCapture")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-fuelInspectionCapture")>=0;
        GameModel PrologueModel=>prologueReplay?replayOpening:Model;
        Dictionary<string,object> PrologueFlags=>Map(Get(PrologueModel.State,"flags"));
        void PrepareAuthoredPrologue()
        {
            bool physicalArrival=Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyOpeningCapture")<0;
            if(prologueReplay){replayOpening=new GameModel(Model.Content,"unused-replay");replayOpening.NewGame();}
            else {playing=false;Model.NewGame();}
            PrologueModel.Perform("opening_start",AfterTheKnock.C.Obj("story_progression",true,"manual_cycle",true,"night_preparation",true,"radio_episodes",physicalArrival,"alarm_episodes",physicalArrival,"record_episodes",physicalArrival,"temperature_episodes",physicalArrival,"mirror_episodes",physicalArrival,"rats_episodes",physicalArrival,"window_episodes",physicalArrival,"neighbor_episodes",physicalArrival,"peephole_episodes",physicalArrival,"prayer_episodes",physicalArrival,"bolt_episodes",physicalArrival,"water_episodes",physicalArrival,"pump_episodes",physicalArrival,"hatch_episodes",physicalArrival));
            if(physicalArrival){PrologueModel.Perform("opening_main_breaker_enable");PrologueModel.Perform("opening_cistern_inspection_enable");PrologueModel.Perform("opening_fuel_inspection_enable");}
            if(Map(Get(PrologueModel.Content,"mainline")).Count>0)PrologueModel.Perform("mainline_start",AfterTheKnock.C.Obj("item_episodes",true));
        }
        void SavePrologue(){if(Application.isPlaying&&!prologueReplay&&!DiagnosticCapture)Model.AutoSave();}
        static void PrologueTop(RectTransform rect,float left,float top,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(left,-top);rect.sizeDelta=new Vector2(width,height);
        }
        void AuthoredPrologueAction(string action,Dictionary<string,object> p=null)
        {
            var result=PrologueModel.Perform(action,p);if(!result.Ok&&prologueStatus!=null)prologueStatus.text=result.Message;
            UpdateAuthoredPrologue();SavePrologue();
        }
        void ShowAuthoredPrologueScene(int index)
        {
            if(index>=4){FinishAuthoredPrologue();return;}if(PrologueModel==null)return;
            buildingPrologue=true;StopHeroVoice();CloseModal(false);modalKind="intro";modalUI=Layer("First hour playable prologue",1);prologueGeneration++;
            prologueNext=null;prologueStatus=null;prologueSpeechKey="";prologueSpeechActive=false;prologueCards.Clear();
            PrologueModel.Perform("prologue_step",Payload("index",index));SavePrologue();
            var surface=Node("Prologue native frame",modalUI.transform).gameObject.AddComponent<RawImage>();Fill(surface.rectTransform);surface.raycastTarget=false;
            if(index<=1)modalUI.AddComponent<BunkerPrologueStage>().Configure(surface,()=>PrologueFlags,index);
            else if(index==2){surface.texture=Resources.Load<Texture2D>("Art/Events/first_hour_forest");surface.uvRect=new Rect(0,0,1,1);if(Application.isPlaying)StartCoroutine(AdvancePrologue(modalUI,surface,index,prologueGeneration));}
            else
            {
                var arrival=modalUI.AddComponent<PrologueArrivalCamera>();arrival.Configure(World.Eye,surface);
                if(Bool(PrologueFlags,"main_breaker_flow"))ConfigureMainBreaker(arrival.Eye,true,surface);
            }
            var haze=Node("Prologue feathered reading edge",modalUI.transform).gameObject.AddComponent<PrologueReadingShade>();Fill(haze.rectTransform);haze.raycastTarget=false;
            var shade=Node("Prologue open typography",modalUI.transform);shade.anchorMin=new Vector2(1,0);shade.anchorMax=Vector2.one;shade.offsetMin=new Vector2(-444,30);shade.offsetMax=new Vector2(-38,-30);
            prologueSpeechRoot=Node("Prologue single speech block",shade);Fill(prologueSpeechRoot,0,0,0,index==0?210:170);
            var speechHit=prologueSpeechRoot.gameObject.AddComponent<Image>();speechHit.color=Color.clear;
            var speechClick=prologueSpeechRoot.gameObject.AddComponent<Button>();speechClick.targetGraphic=speechHit;speechClick.onClick.AddListener(AdvancePrologueSpeech);
            string[] titles={"Голос в помехах","Тяжёлый засов","Лесная дорога","Чужой дом"};
            var title=Text(titles[index],prologueSpeechRoot,31,paper,displayFont);title.name="Prologue speech title";PrologueTop(title.rectTransform,0,0,406,50);
            prologueSpeechSpeaker=Text("",prologueSpeechRoot,14,warm);prologueSpeechSpeaker.name="Prologue caption source";PrologueTop(prologueSpeechSpeaker.rectTransform,0,53,406,26);
            prologueNarrator=Text("",prologueSpeechRoot,21,paper);prologueNarrator.name="Prologue first-person narration";Fill(prologueNarrator.rectTransform,0,88,0,0);prologueNarrator.alignment=TextAnchor.UpperLeft;Shadow(prologueNarrator);
            var reveal=prologueNarrator.gameObject.AddComponent<PrologueTextReveal>();reveal.CompletionInputEnabled=false;
            string[] descriptions={
                "Четыре года мы жили под землёй. К этому уже привыкли, а вот вода заканчивается. Денис слишком слаб для разведки. С ним остаются Михаил, Ольга, Сергей и Раиса — мы с Верой идём вдвоём. Переносную рацию проверили: связь с бункером двусторонняя.\n\nВера вслушалась в эфир: «Там был адрес. Поверни ручку — медленно».",
                "Денис: «Найдёте дом — сначала проверьте. Если там пусто, до следующего я уже не дойду».\nЯ: «Вернёмся за вами. Только сами по адресу пока не выходите».\nВера: «Как доберёмся, вызовем в условленное время».\nДенис: «Тогда не тяни со своим “ещё немного”, ладно?»\nЯ: «Помню. На этот раз вернусь вовремя».\n\nМы с Денисом работали в одной автомастерской. Не первый раз обещаем друг другу помощь. Я взялся за холодный засов. Слова уже сказаны — теперь бы вернуться вовремя.",
                "Мы вышли после заката. Небо давит — отвык я от него за четыре года под землёй. Иду за Верой, и каждый шорох будто по нервам.\n\nЗа деревьями хрустнуло ещё раз. Мы остановились. Движение тоже замерло. И это молчание хуже самого звука: непонятно, кто кого ждёт.",
                "20:20. Я нашёл ключ под разбитым горшком. Заперли за собой дверь. В прихожей пахнет сыростью.\n\nСначала проверим цистерну и топливо. Потом запустим двигатель. И сообщим нашим, что здесь есть на самом деле."
            };
            if(index==3&&Bool(PrologueFlags,"main_breaker_flow"))descriptions[3]="20:20. Я нашёл ключ под разбитым горшком. Заперли за собой дверь. В прихожей пахнет сыростью. Из подвала доносится ровный гул двигателя, но лампы не горят.\n\nПрошли по коридору к лестнице. На верхней площадке — металлический щиток. Открою крышку и подниму общий рубильник. Потом осмотрим кухню, цистерну и запас топлива.";
            if(PrologueModel.StoryProgressionEnabled&&index==3)descriptions[3]=descriptions[3].Replace("20:20. ","Вечер. ");
            if(index==0)
            {
                prologueCards.Add(new KeyValuePair<string,string>("Я",descriptions[0]));
                prologueCards.Add(new KeyValuePair<string,string>("Из эфира",PrologueBroadcast));
                prologueCards.Add(new KeyValuePair<string,string>("Вера",PrologueVeraReply));
                prologueCards.Add(new KeyValuePair<string,string>("Я",PrologueHeroReply));
                int fallback=Bool(PrologueFlags,"opening_bunker_coordinates_shared")?4:0;
                radioSpeechPage=Mathf.Clamp(Int(PrologueFlags,"opening_radio_speech_page",fallback),0,4);prologueSpeechPage=radioSpeechPage;
            }
            else if(index==1)
            {
                foreach(string line in descriptions[1].Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries))
                {
                    int colon=line.IndexOf(':');string speaker=colon>0&&colon<12?line.Substring(0,colon):"Я";
                    prologueCards.Add(new KeyValuePair<string,string>(speaker,colon>0&&colon<12?line.Substring(colon+1).Trim():line.Trim()));
                }
                prologueSpeechPage=Mathf.Clamp(Int(PrologueFlags,"opening_scene_speech_"+index),0,prologueCards.Count);
            }
            else
            {
                prologueCards.Add(new KeyValuePair<string,string>("Я",descriptions[index]));
                prologueSpeechPage=Mathf.Clamp(Int(PrologueFlags,"opening_scene_speech_"+index),0,1);
            }
            prologueAddressReported=Bool(PrologueFlags,"opening_bunker_coordinates_shared");prologueTuning=null;prologueSignal=null;prologueArrivalSwitch=null;prologueReceived="";
            prologueStatus=Text("",shade,17,sage);prologueStatus.name="Playable prologue feedback";Bottom(prologueStatus.rectTransform,0,105,406,48);prologueStatus.raycastTarget=false;
            prologueTransmission=prologueStatus.gameObject.AddComponent<PrologueTextReveal>();prologueTransmission.CompletionInputEnabled=false;
            if(index==0)
            {
                prologueStatus.gameObject.SetActive(false);
                var inputs=Node("Prologue compact tuning",shade);inputs.anchorMin=Vector2.zero;inputs.anchorMax=new Vector2(1,0);inputs.offsetMin=new Vector2(0,100);inputs.offsetMax=new Vector2(0,190);
                prologueSignal=Text("",inputs,13,warm,utilityFont);PrologueTop(prologueSignal.rectTransform,0,0,406,22);
                var dial=Node("Prologue radio dial",inputs);dial.anchorMin=Vector2.zero;dial.anchorMax=new Vector2(1,0);dial.offsetMin=new Vector2(0,30);dial.offsetMax=new Vector2(0,54);
                prologueTuning=dial.gameObject.AddComponent<Slider>();prologueTuning.minValue=0;prologueTuning.maxValue=1;
                var track=Image("Bunker frequency scale",dial);Fill(track.rectTransform,0,10,0,10);track.color=new Color(.29f,.33f,.28f);track.raycastTarget=true;
                var handleArea=Node("Frequency marker travel",dial);Fill(handleArea,7,2,7,2);
                var handle=Image("Bunker dial handle",handleArea);handle.rectTransform.sizeDelta=new Vector2(6,0);handle.color=warm;handle.raycastTarget=true;prologueTuning.handleRect=handle.rectTransform;prologueTuning.targetGraphic=handle;
                prologueTuning.SetValueWithoutNotify(Float(PrologueFlags,"opening_prologue_tuning",.22f));prologueTuning.onValueChanged.AddListener(TunePrologueRadio);
                var hint=Text("Зажми ручку и веди мышь влево / вправо · удерживай ← / →",inputs,14,sage);Fill(hint.rectTransform,0,58,0,0);
                var stage=modalUI.GetComponent<BunkerPrologueStage>();
                var target=Node("Radio physical dial target",modalUI.transform);target.gameObject.AddComponent<PrologueDialTarget>().Configure(stage,surface);
                var drag=target.gameObject.AddComponent<ItemRotationInput>();drag.Pivot=stage.TuningDial;drag.ViewCamera=stage.Eye;drag.ViewSurface=surface;drag.Turn=delta=>TunePrologueRadio(Float(PrologueFlags,"opening_prologue_tuning",.22f)+delta/720f);
                if(Application.isPlaying)modalUI.AddComponent<ItemUpdate>().Step=seconds=>{
                    if(Input.GetKey(KeyCode.LeftArrow))TunePrologueRadio(Float(PrologueFlags,"opening_prologue_tuning",.22f)-seconds*.10f);
                    if(Input.GetKey(KeyCode.RightArrow))TunePrologueRadio(Float(PrologueFlags,"opening_prologue_tuning",.22f)+seconds*.10f);
                    bool heard=Bool(PrologueFlags,"opening_prologue_heard");PrologueModel.Perform("prologue_signal",Payload("seconds",seconds));if(!heard&&Bool(PrologueFlags,"opening_prologue_heard"))SavePrologue();UpdateAuthoredPrologue();};
            }
            else if(index==1)
            {
                var stage=modalUI.GetComponent<BunkerPrologueStage>();surface.gameObject.AddComponent<PrologueDoorInput>().Configure(surface,stage.Eye,stage.Door,()=>PrologueFlags,AuthoredPrologueAction,ShowPrologueDoorHint);
            }
            else if(index==3&&!Bool(PrologueFlags,"main_breaker_flow"))
            {
                var switchArea=Node("Prologue arrival action",shade);Bottom(switchArea,0,158,406,50);Vertical(switchArea,0);
                prologueArrivalSwitch=Choice(switchArea,"Проверить выключатель",AdvancePrologueArrival,true,19);prologueArrivalSwitch.name="Prologue arrival switch";
            }
            var footer=Node("Prologue fixed actions",shade);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.offsetMin=Vector2.zero;footer.offsetMax=new Vector2(0,94);Vertical(footer,4);
            prologueNext=Choice(footer,"Дальше",HandlePrologueNext,true,20);prologueNext.name="Prologue continue";
            Choice(footer,"Пропустить вступление",SkipAuthoredPrologue,false,15).name="Prologue skip";
            if(Application.isPlaying)modalUI.AddComponent<ItemUpdate>().Step=UpdatePrologueSpeech;
            buildingPrologue=false;UpdateAuthoredPrologue();SyncInput();
            if(prologueSpeechActive&&prologueSpeechPage==0&&(index==0||index==2||index==3))PlayHeroPrologue(index,descriptions[index]);
        }
        bool PrologueMechanicalReady()
        {
            var f=PrologueFlags;int index=Int(f,"opening_prologue_step");
            return index==0?Bool(f,"opening_prologue_heard")&&radioSpeechPage>=4&&prologueAddressReported:
                index==1?Int(f,"opening_latch_stage")==3&&Float(f,"opening_door_angle")>=55:
                index==2|| (Bool(f,"main_breaker_flow")?Bool(f,"main_breaker_first_on")&&FirstDaysSystem.PowerOn(PrologueModel.State):Bool(f,"opening_arrival_reported"));
        }
        void UpdateAuthoredPrologue()
        {
            if(buildingPrologue||modalKind!="intro"||prologueNext==null||prologueStatus==null)return;
            var f=PrologueFlags;int index=Int(f,"opening_prologue_step");
            bool waiting=index==0&&prologueSpeechPage==1&&!Bool(f,"opening_prologue_heard");
            bool active=prologueSpeechPage<prologueCards.Count&&!waiting;
            string key=index+":"+prologueSpeechPage+":"+active;
            if(key!=prologueSpeechKey)
            {
                prologueSpeechKey=key;prologueSpeechActive=active;prologueSpeechRoot.gameObject.SetActive(active);
                if(active)
                {
                    var card=prologueCards[prologueSpeechPage];prologueSpeechSpeaker.text=card.Key;prologueSpeechTiming.Reset(card.Value);
                    Action pulse=index==0&&prologueSpeechPage==1?(Action)PlayPrologueRadioSyllable:null;
                    prologueNarrator.GetComponent<PrologueTextReveal>().Set(prologueNarrator,card.Value,pulse,()=>{prologueSpeechTiming.Reveal();UpdateAuthoredPrologue();});
                }
                else {prologueSpeechSpeaker.text="";prologueNarrator.text="";prologueSpeechTiming.Reset("");}
            }
            if(index==0)
            {
                float frequency=Float(f,"opening_prologue_tuning",.22f),strength=Mathf.Clamp01(1-Mathf.Abs(frequency-.64f)/.15f);atmosphere?.SetRadio(strength);
                var stage=modalUI.GetComponent<BunkerPrologueStage>();if(stage!=null&&stage.TuningDial!=null)atmosphere?.SetRadioDirection(stage.Eye,stage.TuningDial.position);
                prologueTuning?.SetValueWithoutNotify(frequency);
                if(prologueSignal!=null)prologueSignal.text=(3.2f+frequency*2).ToString("F2")+" МГц · "+(Bool(f,"opening_prologue_heard")?"АДРЕС ПРИНЯТ":strength>.76f?"УДЕРЖИ ЧИСТЫЙ СИГНАЛ":"ПОИСК СИГНАЛА");
            }
            else
            {
                string status=index==1?PrologueDoorStepHint():index==3?(Bool(f,"main_breaker_flow")?(PrologueMechanicalReady()?"Дом подключён. Можно войти.":MainBreakerGesture()):Str(f,"opening_arrival_caption","Сначала проверю свет у входа.")):"";
                if(prologueReceived!=status){prologueReceived=status;prologueTransmission.Set(prologueStatus,status);prologueTransmission.Complete();}
                prologueStatus.gameObject.SetActive(status.Length>0);
                if(prologueArrivalSwitch!=null)
                {
                    prologueArrivalSwitch.gameObject.SetActive(!PrologueMechanicalReady());
                    var label=prologueArrivalSwitch.GetComponentInChildren<Text>();if(label!=null)label.text=!Bool(f,"opening_prologue_switch")?"Проверить выключатель":!Bool(f,"opening_water_checked")?"Проверить цистерну":!Bool(f,"opening_fuel_checked")?"Проверить топливо":!Bool(f,"generator_started")?"Запустить двигатель":"Связаться с Денисом";
                }
            }
            prologueNext.interactable=active||PrologueMechanicalReady();
            prologueNext.GetComponentInChildren<Text>().text=active?"Дальше":index==3?"Осмотреть дом":"Продолжить путь";
        }
        void UpdatePrologueSpeech(float seconds)
        {
            if(modalKind!="intro"||buildingPrologue||Application.isPlaying&&!Application.isFocused)return;
            if(GamePreferences.Down("complete")||Input.GetKeyDown(KeyCode.Return)){HandlePrologueNext();return;}
            if(!prologueSpeechActive)return;
            prologueSpeechTiming.Advance(seconds);
            if(PrologueNarrationComplete)prologueSpeechTiming.Reveal();
            bool voiced=protagonistVoice!=null&&protagonistVoice.VoiceSource!=null&&protagonistVoice.VoiceSource.isPlaying&&!protagonistVoice.VoiceSource.loop;
            if(prologueSpeechTiming.AutoAdvanceReady&&!voiced)AdvancePrologueSpeech();
        }
        void AdvancePrologueSpeech()
        {
            if(!prologueSpeechActive)return;
            var reveal=prologueNarrator.GetComponent<PrologueTextReveal>();if(!reveal.IsComplete){reveal.Complete();return;}
            int index=Int(PrologueFlags,"opening_prologue_step");
            if(index==0&&prologueSpeechPage==3){ReportPrologueAddress();if(!prologueAddressReported)return;}
            StopHeroVoice();prologueSpeechPage++;
            if(index==0){radioSpeechPage=prologueSpeechPage;PrologueFlags["opening_radio_speech_page"]=radioSpeechPage;}
            else PrologueFlags["opening_scene_speech_"+index]=prologueSpeechPage;
            SavePrologue();UpdateAuthoredPrologue();
        }
        void HandlePrologueNext()
        {
            if(prologueSpeechActive){AdvancePrologueSpeech();return;}
            if(PrologueMechanicalReady())ShowPrologueScene(Int(PrologueFlags,"opening_prologue_step")+1);
        }
        string PrologueDoorStepHint()
        {
            int step=Int(PrologueFlags,"opening_latch_stage");return step==0?"Зажму стопор над колесом и потяну вверх.":step==1?"Стопор поднят. Зажму колесо и поведу мышь вправо.":step==2?"Прижим отпустил. Зажму засов и сдвину влево.":Float(PrologueFlags,"opening_door_angle")>=55?"Дверь открыта. Можно идти дальше.":"Засов свободен. Зажму ручку справа и потяну влево — дверь откроется.";
        }
        void ShowPrologueDoorHint(string hint)
        {
            if(prologueStatus==null||prologueTransmission==null)return;prologueTransmission.Set(prologueStatus,hint.Length>0?hint:PrologueDoorStepHint());prologueTransmission.Complete();
        }
        void ReportPrologueAddress()
        {
            if(prologueAddressReported)return;
            if(!Bool(PrologueFlags,"opening_bunker_coordinates_shared"))
            {
                var result=PrologueModel.Perform("prologue_reply");if(!result.Ok){Notice(result.Message,warm);return;}
            }
            prologueAddressReported=true;SavePrologue();
        }
        void AdvancePrologueArrival()
        {
            var f=PrologueFlags;
            if(!Bool(f,"opening_prologue_switch")){f["opening_prologue_switch"]=true;f["opening_arrival_caption"]="Щелчок — лампочка осталась тёмной. Сначала проверю цистерну.";atmosphere?.PlayEnvironment("switch",.65f);}
            else
            {
                string action=!Bool(f,"opening_water_checked")?"opening_check_water":!Bool(f,"opening_fuel_checked")?"opening_check_fuel":!Bool(f,"generator_started")?"opening_generator_start":"opening_bunker_contact";
                var result=PrologueModel.Perform(action);if(!result.Ok){prologueStatus.text=result.Message;return;}f["opening_arrival_caption"]=result.Message;
            }
            UpdateAuthoredPrologue();SavePrologue();
        }
        void TunePrologueRadio(float value)
        {
            float next=Mathf.Clamp01(value);if(Mathf.Abs(next-Float(PrologueFlags,"opening_prologue_tuning",.22f))<.0001f)return;
            atmosphere?.PlayRadioDialClick();AuthoredPrologueAction("prologue_tune",Payload("value",next));
        }
        void FinishAuthoredPrologue()
        {
            if(!prologueReplay){var result=Model.Perform("opening_arrive");if(!result.Ok){ShowPrologueDoorHint(result.Message);return;}}
            prologueGeneration++;CloseModal(false);
            if(prologueReplay){prologueReplay=false;replayOpening=null;SyncInput();return;}
            RestoreCellarSwitch();BeginGame();SavePrologue();SoundSubtitle("С кухни донёсся голос Веры: «Подойди, прежде чем что-нибудь открывать».");
            if(Bool(Map(Get(Model.State,"flags")),"main_breaker_flow"))World.PlacePlayer(new Vector3(0,.06f,2.4f),180);
        }
        void SkipAuthoredPrologue()
        {
            if(Bool(PrologueFlags,"main_breaker_flow")&&(!Bool(PrologueFlags,"main_breaker_first_on")||!FirstDaysSystem.PowerOn(PrologueModel.State)))
            {
                PrologueModel.Perform("main_breaker_move",AfterTheKnock.C.Obj("source","main_breaker","part","cover","value",1d));
                PrologueModel.Perform("main_breaker_move",AfterTheKnock.C.Obj("source","main_breaker","part","lever","value",1d));
            }
            FinishAuthoredPrologue();
        }
    }
}
