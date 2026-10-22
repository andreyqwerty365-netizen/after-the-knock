using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        readonly Color menuPanel=C("293134"),menuInset=C("11191b"),menuMuted=C("b4afa2");
        MenuBackdrop menuBackdrop;Font menuFont;
        KeyBindingCapture keyBindingCapture;
        public bool Rebinding=>keyBindingCapture!=null;

        void BuildMainMenu()
        {
            menuFont=Resources.Load<Font>("Fonts/RobotoSlab")??bodyFont;
            var background=Node("Menu corridor surface",canvasRoot);Fill(background);var image=background.gameObject.AddComponent<RawImage>();image.raycastTarget=false;background.SetAsFirstSibling();
            menuBackdrop=MenuBackdrop.Create(transform,image);
            menuUI=Layer("Главное меню",0);MenuBrand(menuUI.transform,"");
            var navigation=MenuNavigation(menuUI.transform);
            MenuButton(navigation,"Начать историю",ShowIntro,true);
            MenuButton(navigation,"Продолжить",Load);
            Gap(navigation,12);MenuButton(navigation,"Настройки",()=>ShowSettings("sound"));
            MenuButton(navigation,"Как играть",ShowHelp);MenuButton(navigation,"Найденные финалы",OpenCollection);MenuButton(navigation,"Повторить вступление",ReplayPrologue);
            Gap(navigation,12);MenuButton(navigation,"Выйти",()=>Application.Quit());
        }

        void BuildPauseMenu()
        {
            CloseModal(false);modalKind="pause";modalUI=Layer("Conversation: pause",.32f);MenuBrand(modalUI.transform,"Пауза");
            var navigation=MenuNavigation(modalUI.transform);
            MenuButton(navigation,"Продолжить",CloseModal,true);
            if(Model.CampaignEnabled)MenuButton(navigation,"Дела на сегодня",OpenDayPlan);
            Gap(navigation,12);MenuButton(navigation,"Сохранить",()=>OpenSaveSlots(true));MenuButton(navigation,"Загрузить",Load);
            Gap(navigation,12);MenuButton(navigation,"Настройки",()=>ShowSettings("sound"));MenuButton(navigation,"Как играть",ShowHelp);
            MenuButton(navigation,"Найденные финалы",OpenCollection);MenuButton(navigation,"Главное меню",ReturnToMenu);MenuButton(navigation,"Выйти",()=>Application.Quit());
            modalBody=navigation;SyncInput();FadeIn(modalUI,.18f);
        }

        void ShowSettings(string section)
        {
            if(keyBindingCapture!=null){keyBindingCapture.enabled=false;Destroy(keyBindingCapture);keyBindingCapture=null;}
            CloseModal(false);modalKind="settings";modalUI=Layer("Conversation: settings",.08f);
            RectTransform navigation;
            var body=MenuFrame(modalUI,"Настройки","ПОДСТРОЙТЕ ДОМ ПОД СЕБЯ","Изменения сохраняются автоматически.",out navigation);
            MenuButton(navigation,"Звук",()=>ShowSettings("sound"),section=="sound");
            MenuButton(navigation,"Изображение",()=>ShowSettings("image"),section=="image");
            MenuButton(navigation,"Экран",()=>ShowSettings("display"),section=="display");
            MenuButton(navigation,"Управление",()=>ShowSettings("controls"),section=="controls");
            Gap(navigation,18);MenuButton(navigation,playing?"Вернуться к паузе":"Вернуться в меню",BackFromSettings);
            if(section=="image")
            {
                var light=MenuBlock(body,"Видимость","Настройте яркость под свой экран.");
                VolumeSlider(light,"Яркость","image_brightness",.5f,(m,u,e)=>{World.Lighting.SetTime(Int(Model.State,"minute"),Str(Map(Get(Model.State,"weather")),"id"));roomStage?.SetState(Model.State);});
                var effects=MenuBlock(body,"Эффекты камеры","Каждый эффект настраивается отдельно.");
                VolumeSlider(effects,"Вспышки","image_flashes",.45f,(m,u,e)=>{});
                VolumeSlider(effects,"Движение камеры","image_shake",.25f,(m,u,e)=>{});
                VolumeSlider(effects,"Цветокоррекция","camera_grade",.45f,(m,u,e)=>{});
                VolumeSlider(effects,"Зерно","camera_grain",.08f,(m,u,e)=>{});
                VolumeSlider(effects,"Затемнение краёв","camera_vignette",.18f,(m,u,e)=>{});
                VolumeSlider(effects,"Размытие","camera_blur",0,(m,u,e)=>{});
                VolumeSlider(effects,"Искажения объектива","camera_distortion",0,(m,u,e)=>{});
                SettingsToggle(effects,"Ретро-изображение",GamePreferences.Retro,GamePreferences.SetRetro);
                Small(effects,"Обычный режим сохраняет чёткое изображение в выбранном разрешении.",13,menuMuted);
                MenuButton(body,"Восстановить изображение",()=>{GamePreferences.ResetImage();World.Lighting.SetTime(Int(Model.State,"minute"),Str(Map(Get(Model.State,"weather")),"id"));roomStage?.SetState(Model.State);ShowSettings("image");});
            }
            else if(section=="display")
            {
                BuildDisplaySettings(body);
            }
            else if(section=="controls")
            {
                var reading=MenuBlock(body,"Текст и обзор","");
                PreferenceSlider(reading,"Размер текста","text_scale",1,.85f,1.4f,()=>{});
                PreferenceSlider(reading,"Чувствительность мыши","mouse_sensitivity",1,.25f,2.5f,()=>{});
                var keys=MenuBlock(body,"Клавиши","Выберите действие и нажмите новую клавишу. Esc отменяет выбор.");
                foreach(string actionName in GamePreferences.Actions)
                {string inputAction=actionName;MenuButton(keys,GamePreferences.ActionLabel(inputAction)+"  ·  "+GamePreferences.KeyLabel(inputAction),()=>BeginRebind(inputAction));}
                Small(keys,"Esc — назад / пауза. В меню: стрелки, Enter. При совпадении назначений клавиши меняются местами.",13,menuMuted);
                MenuButton(body,"Восстановить управление",()=>{GamePreferences.ResetControls();ShowSettings("controls");});
            }
            else
            {
                var volumes=MenuBlock(body,"Громкость","Общая громкость влияет на все звуки игры.");
                VolumeSlider(volumes,"Общая","volume_master",.8f,(m,u,e)=>atmosphere?.SetVolumes(m,u,e));
                VolumeSlider(volumes,"Музыка","volume_music",.42f,(m,u,e)=>atmosphere?.SetVolumes(m,u,e));
                VolumeSlider(volumes,"Эффекты и голоса","volume_effects",.72f,(m,u,e)=>atmosphere?.SetVolumes(m,u,e));
                AddSoundSubtitleSetting(volumes);
                var row=MenuRow(body,48);
                MenuButton(row,"Проверить звук",()=>{atmosphere?.TestSound();Notice(atmosphere!=null&&atmosphere.MasterVolume==0?"Общая громкость установлена на 0%. Поднимите ползунок.":"Звук двери и голосовой сигнал.");});
                MenuButton(row,"Восстановить громкость",ResetSoundSettings);
            }
            modalBody=body;SyncInput();FadeIn(modalUI,.12f);
        }

        void BackFromSettings(){if(playing)ShowPause();else if(TesterMode)OpenTesterMenu();else CloseModal();}

        void SyncMenuBackdrop(){if(menuBackdrop!=null)menuBackdrop.SetVisible(!playing);if(World!=null&&World.Eye!=null)World.Eye.enabled=playing&&(roomUI==null||itemCameraActive);SelectMenuEntry();}
        void SelectMenuEntry()
        {
            var events=UnityEngine.EventSystems.EventSystem.current;if(events==null||Rebinding)return;
            GameObject root=modalKind=="settings"||modalKind=="pause"?modalUI:!playing&&modalUI==null?menuUI:null;if(root==null)return;
            var selected=events.currentSelectedGameObject;if(selected!=null&&selected.transform.IsChildOf(root.transform))return;
            foreach(var button in root.GetComponentsInChildren<Button>(true))if(button.interactable){events.SetSelectedGameObject(button.gameObject);break;}
        }

        void MenuBrand(Transform parent,string section)
        {
            var shade=Image("Menu text shadow",parent,MenuLeftFade());Fill(shade.rectTransform);shade.raycastTarget=false;
            var logo=Text("ПОСЛЕ\nСТУКА",parent,70,C("eee7d8"),menuFont);logo.lineSpacing=.88f;
            logo.rectTransform.anchorMin=logo.rectTransform.anchorMax=new Vector2(.055f,1);logo.rectTransform.pivot=new Vector2(0,1);logo.rectTransform.anchoredPosition=new Vector2(0,-35);logo.rectTransform.sizeDelta=new Vector2(420,176);Shadow(logo);
            Text caption=null;if(section.Length>0){caption=Text(section.ToUpperInvariant(),parent,18,warm,menuFont);caption.rectTransform.anchorMin=caption.rectTransform.anchorMax=new Vector2(.06f,1);caption.rectTransform.pivot=new Vector2(0,1);caption.rectTransform.anchoredPosition=new Vector2(0,-224);caption.rectTransform.sizeDelta=new Vector2(380,30);}
            parent.gameObject.AddComponent<MenuBrandLayout>().Configure(logo,caption);
        }
        Sprite MenuLeftFade()
        {
            if(artCache.TryGetValue("menu left fade",out var cached))return cached;
            var texture=new Texture2D(128,2,TextureFormat.RGBA32,false);
            for(int x=0;x<128;x++){float alpha=(1-Mathf.SmoothStep(0,.55f,x/127f))*.72f;texture.SetPixel(x,0,new Color(.008f,.005f,.003f,alpha));texture.SetPixel(x,1,new Color(.008f,.005f,.003f,alpha));}
            texture.Apply();return artCache["menu left fade"]=Sprite.Create(texture,new Rect(0,0,128,2),new Vector2(.5f,.5f));
        }
        RectTransform MenuNavigation(Transform parent)
        {
            var navigation=Node("Menu navigation",parent);navigation.anchorMin=new Vector2(.06f,0);navigation.anchorMax=new Vector2(.39f,1);navigation.offsetMin=new Vector2(0,24);navigation.offsetMax=new Vector2(0,-268);Vertical(navigation,2);parent.GetComponent<MenuBrandLayout>()?.SetNavigation(navigation);return navigation;
        }
        RectTransform MenuFrame(GameObject layer,string title,string eyebrow,string footer,out RectTransform navigation)
        {
            MenuBrand(layer.transform,title);navigation=MenuNavigation(layer.transform);
            var reading=Node("Menu section",layer.transform);reading.anchorMin=new Vector2(.48f,.08f);reading.anchorMax=new Vector2(.96f,.83f);reading.offsetMin=reading.offsetMax=Vector2.zero;
            var backdrop=reading.gameObject.AddComponent<Image>();backdrop.color=new Color(.025f,.033f,.035f,.80f);backdrop.raycastTarget=true;
            MenuOutline(reading);
            var scroll=reading.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;reading.gameObject.AddComponent<MenuSelectionScroll>();
            var viewport=Image("Menu viewport",reading);Fill(viewport.rectTransform,18,18,18,48);viewport.color=Color.clear;viewport.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;
            var content=Node("Menu content",viewport.transform);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.offsetMin=content.offsetMax=Vector2.zero;Vertical(content,12);content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;
            var note=Text(footer,reading,12,menuMuted);note.rectTransform.anchorMin=Vector2.zero;note.rectTransform.anchorMax=new Vector2(1,0);note.rectTransform.offsetMin=new Vector2(18,12);note.rectTransform.offsetMax=new Vector2(-18,32);
            return content;
        }
        void MenuOutline(RectTransform parent)
        {
            foreach(string edge in new[]{"top","bottom","left","right"})
            {
                var line=Image("Menu outline / "+edge,parent);line.color=new Color(paper.r,paper.g,paper.b,.26f);
                var rect=line.rectTransform;
                if(edge=="top"||edge=="bottom"){float y=edge=="top"?1:0;rect.anchorMin=new Vector2(0,y);rect.anchorMax=new Vector2(1,y);rect.sizeDelta=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;}
                else{float x=edge=="right"?1:0;rect.anchorMin=new Vector2(x,0);rect.anchorMax=new Vector2(x,1);rect.sizeDelta=new Vector2(1,0);rect.anchoredPosition=Vector2.zero;}
            }
        }
        RectTransform MenuBlock(Transform parent,string title,string description)
        {
            var block=Node("Menu block: "+title,parent);Vertical(block,5);block.gameObject.AddComponent<LayoutElement>();
            var heading=Small(block,title,20,paper,menuFont);
            if(description.Length>0)Small(block,description,15,menuMuted);return block;
        }
        RectTransform MenuRow(Transform parent,float height){var row=Row(parent,height);row.GetComponent<HorizontalLayoutGroup>().spacing=12;return row;}
        Button MenuButton(Transform parent,string label,Action action,bool primary=false)
        {
            var rect=Node("Choice: "+label,parent);var size=rect.gameObject.AddComponent<LayoutElement>();size.minHeight=size.preferredHeight=48;size.flexibleWidth=1;
            var hit=rect.gameObject.AddComponent<Image>();hit.color=new Color(.80f,.78f,.70f,primary?.10f:.025f);hit.raycastTarget=true;
            bool navigation=parent.name=="Menu navigation";
            if(navigation)hit.color=Color.clear;
            var text=Text(label,rect,navigation?23:17,primary?warm:paper,navigation?menuFont:bodyFont);Fill(text.rectTransform,10,5,10,5);text.alignment=TextAnchor.MiddleLeft;text.resizeTextForBestFit=true;text.resizeTextMinSize=navigation?19:14;text.resizeTextMaxSize=navigation?23:17;Shadow(text);
            var underline=Image("Selection underline",rect);underline.rectTransform.anchorMin=underline.rectTransform.anchorMax=Vector2.zero;underline.rectTransform.pivot=Vector2.zero;underline.rectTransform.sizeDelta=new Vector2(130,1);underline.rectTransform.anchoredPosition=Vector2.zero;underline.color=new Color(warm.r,warm.g,warm.b,0);
            var hover=rect.gameObject.AddComponent<ShelterTextHover>();hover.Label=text;hover.Line=underline;hover.BaseColor=primary?warm:paper;hover.HoverColor=C("fff0cb");
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=hit;Style(button);var stateColors=button.colors;stateColors.highlightedColor=C("fff3d5");stateColors.selectedColor=C("fff3d5");stateColors.disabledColor=new Color(.48f,.52f,.54f,.35f);button.colors=stateColors;button.onClick.AddListener(()=>{Tick();action();});return button;
        }

        void BuildDisplaySettings(Transform body)
        {
            var screen=MenuBlock(body,"Экран","Изменения применяются сразу.");
            int width=PlayerPrefs.GetInt("display_width",1920),height=PlayerPrefs.GetInt("display_height",1080);
            var sizes=new System.Collections.Generic.List<Vector2Int>{new Vector2Int(1280,720),new Vector2Int(1600,900),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(2560,1440),new Vector2Int(3840,2160)};
            foreach(var resolution in Screen.resolutions){var entry=new Vector2Int(resolution.width,resolution.height);if(entry.x>=1280&&entry.y>=720&&!sizes.Contains(entry))sizes.Add(entry);}
            sizes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
            int index=sizes.FindIndex(s=>s.x==width&&s.y==height);if(index<0)index=2;
            MenuButton(screen,"Разрешение: "+width+" × "+height,()=>{var next=sizes[(index+1)%sizes.Count];GamePreferences.SetDisplay(next.x,next.y,GamePreferences.WindowMode,GamePreferences.VSync,GamePreferences.FrameCap);ShowSettings("display");});
            string mode=GamePreferences.WindowMode==FullScreenMode.Windowed?"В окне":GamePreferences.WindowMode==FullScreenMode.ExclusiveFullScreen?"Полноэкранный":"Без рамки";
            MenuButton(screen,"Режим: "+mode,()=>{var next=GamePreferences.WindowMode==FullScreenMode.FullScreenWindow?FullScreenMode.Windowed:GamePreferences.WindowMode==FullScreenMode.Windowed?FullScreenMode.ExclusiveFullScreen:FullScreenMode.FullScreenWindow;GamePreferences.SetDisplay(width,height,next,GamePreferences.VSync,GamePreferences.FrameCap);ShowSettings("display");});
            SettingsToggle(screen,"Вертикальная синхронизация",GamePreferences.VSync,on=>GamePreferences.SetDisplay(width,height,GamePreferences.WindowMode,on,GamePreferences.FrameCap));
            int[] limits={30,60,90,120,144,0};int cap=GamePreferences.FrameCap;
            MenuButton(screen,"Частота кадров: "+(cap==0?"Без ограничения":cap.ToString()),()=>{int selected=Array.IndexOf(limits,cap);GamePreferences.SetDisplay(width,height,GamePreferences.WindowMode,GamePreferences.VSync,limits[(selected+1)%limits.Length]);ShowSettings("display");});
            Small(screen,"С синхронизацией частота кадров определяется экраном. Без неё действует выбранное ограничение.",14,menuMuted);
        }
        void BeginRebind(string action)
        {
            if(keyBindingCapture!=null)return;
            var instruction=MenuBlock(modalBody,"Нажмите клавишу",GamePreferences.ActionLabel(action)+" · Esc — отмена");instruction.SetAsFirstSibling();
            keyBindingCapture=modalUI.AddComponent<KeyBindingCapture>();
            keyBindingCapture.Accepted=key=>{if(keyBindingCapture==null)return;keyBindingCapture.enabled=false;Destroy(keyBindingCapture);keyBindingCapture=null;GamePreferences.Rebind(action,key);ShowSettings("controls");};
            keyBindingCapture.Cancelled=()=>{if(keyBindingCapture!=null){keyBindingCapture.enabled=false;Destroy(keyBindingCapture);keyBindingCapture=null;}ShowSettings("controls");};
        }
        void SettingsToggle(Transform parent,string label,bool enabled,Action<bool> changed)
        {
            var row=Node("Setting: "+(label=="Ретро-изображение"?"camera_retro":label),parent);row.gameObject.AddComponent<LayoutElement>().minHeight=48;
            var hit=row.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var box=Image("Checkbox",row);Box(box.rectTransform,0,12,24,24);box.color=menuPanel;
            var mark=Image("Checkbox enabled",box.transform);Fill(mark.rectTransform,5,5,5,5);mark.color=warm;
            var caption=Text(label,row,17,paper);Fill(caption.rectTransform,36,0,0,0);caption.alignment=TextAnchor.MiddleLeft;
            var toggle=row.gameObject.AddComponent<Toggle>();toggle.targetGraphic=box;toggle.graphic=mark;toggle.isOn=enabled;toggle.onValueChanged.AddListener(value=>changed(value));
        }
        void PreferenceSlider(Transform parent,string label,string key,float fallback,float min,float max,Action changed)
        {
            var group=Node("Setting: "+key,parent);Vertical(group,2);group.gameObject.AddComponent<LayoutElement>().minHeight=68;
            var labels=MenuRow(group,28);var caption=Small(labels,label,17,paper);caption.GetComponent<LayoutElement>().flexibleWidth=1;var amount=Small(labels,"",15,warm,utilityFont);amount.GetComponent<LayoutElement>().preferredWidth=64;amount.alignment=TextAnchor.MiddleRight;
            var slot=Node("Preference slider: "+key,group);slot.gameObject.AddComponent<LayoutElement>().preferredHeight=34;slot.gameObject.AddComponent<Image>().color=Color.clear;
            var slider=slot.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;
            var track=Image("Track",slot);track.rectTransform.anchorMin=new Vector2(0,.5f);track.rectTransform.anchorMax=new Vector2(1,.5f);track.rectTransform.offsetMin=new Vector2(8,-3);track.rectTransform.offsetMax=new Vector2(-8,3);track.color=menuPanel;
            var handles=Node("Handle area",slot);Fill(handles,8,5,8,5);var handle=Image("Handle",handles);handle.rectTransform.sizeDelta=new Vector2(16,0);handle.color=paper;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            slider.value=GamePreferences.Get(key,fallback,min,max);amount.text=Mathf.RoundToInt(slider.value*100)+"%";
            slider.onValueChanged.AddListener(value=>{amount.text=Mathf.RoundToInt(value*100)+"%";GamePreferences.Set(key,value);changed?.Invoke();});
        }

        void SoundCaptionToggle(Transform parent)
        {
            var row=Node("Sound captions toggle",parent);row.gameObject.AddComponent<LayoutElement>().minHeight=44;
            var hit=row.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var box=Image("Checkbox",row);Box(box.rectTransform,0,10,20,20);box.color=menuPanel;
            var mark=Image("Checkbox enabled",box.transform);Fill(mark.rectTransform,5,5,5,5);mark.color=warm;
            var label=Text("Показывать подписи звуков",row,14,paper);Fill(label.rectTransform,32,0,0,0);label.alignment=TextAnchor.MiddleLeft;
            var toggle=row.gameObject.AddComponent<Toggle>();toggle.targetGraphic=box;toggle.graphic=mark;toggle.isOn=PlayerPrefs.GetFloat("sound_subtitles",1)>=.5f;
            toggle.onValueChanged.AddListener(on=>{PlayerPrefs.SetFloat("sound_subtitles",on?1:0);PlayerPrefs.Save();});
        }
    }
    /// <summary>Reserves space for the scaled title, section caption and the navigation below them.</summary>
    public sealed class MenuBrandLayout:MonoBehaviour
    {
        Text logo,caption;RectTransform navigation;bool listening;
        public void Configure(Text title,Text section){logo=title;caption=section;Apply();}
        public void SetNavigation(RectTransform target){navigation=target;Apply();}
        void OnEnable(){if(!listening){GamePreferences.Changed+=Apply;listening=true;}Apply();}
        void OnDisable(){if(listening){GamePreferences.Changed-=Apply;listening=false;}}
        void Apply()
        {
            if(logo==null)return;float scale=GamePreferences.TextScale;
            // Refresh a hidden menu's heading when it becomes visible after a settings change.
            logo.GetComponent<PreferenceTextSize>()?.Configure(70);
            var titleSize=logo.rectTransform.sizeDelta;titleSize.y=176*scale;logo.rectTransform.sizeDelta=titleSize;
            float captionTop=35+titleSize.y+13,captionHeight=30*scale;
            if(caption!=null)
            {
                caption.GetComponent<PreferenceTextSize>()?.Configure(18);
                var position=caption.rectTransform.anchoredPosition;position.y=-captionTop;caption.rectTransform.anchoredPosition=position;
                var size=caption.rectTransform.sizeDelta;size.y=captionHeight;caption.rectTransform.sizeDelta=size;
            }
            if(navigation!=null){var offset=navigation.offsetMax;offset.y=-(captionTop+captionHeight+14);navigation.offsetMax=offset;}
        }
    }
    /// <summary>Keyboard focus remains visible inside a long settings section.</summary>
    public sealed class MenuSelectionScroll:MonoBehaviour
    {
        ScrollRect scroll;GameObject previous;
        void Awake(){scroll=GetComponent<ScrollRect>();}
        void LateUpdate()
        {
            var events=UnityEngine.EventSystems.EventSystem.current;if(events==null||scroll==null||scroll.viewport==null||scroll.content==null)return;
            var selected=events.currentSelectedGameObject;if(selected==null||selected==previous||!selected.transform.IsChildOf(scroll.content))return;previous=selected;
            Canvas.ForceUpdateCanvases();var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,selected.transform);var visible=scroll.viewport.rect;float shift=bounds.min.y<visible.yMin?visible.yMin-bounds.min.y:bounds.max.y>visible.yMax?visible.yMax-bounds.max.y:0;
            if(Mathf.Abs(shift)>.01f){scroll.StopMovement();scroll.content.anchoredPosition+=new Vector2(0,shift);}
        }
    }
}
