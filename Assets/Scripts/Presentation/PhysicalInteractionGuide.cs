using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    // Small labels belong to the actual input surfaces. They never receive raycasts.
    // Captured feedback is separate from legacy hover events, which can fire as a part moves.
    public sealed class PhysicalInteractionGuide : MonoBehaviour
    {
        readonly List<PhysicalControlCue> controls=new List<PhysicalControlCue>();
        readonly List<RaycastResult> pointerHits=new List<RaycastResult>();PointerEventData pointerData;
        RectTransform overlay;Font font;Text prompt;float nextScan;
        public static PhysicalInteractionGuide Install(GameObject root,Font textFont)
        {var guide=root.GetComponent<PhysicalInteractionGuide>()??root.AddComponent<PhysicalInteractionGuide>();guide.font=textFont;return guide;}
        void Start(){RefreshControls();}
        void Update(){if(TesterPresentationPause.IsPaused(this))return;if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+.35f;RefreshControls();}}
        void LateUpdate()
        {
            if(overlay==null||TesterPresentationPause.IsPaused(this)||UIEventSystem.current==null)return;
            if(pointerData==null)pointerData=new PointerEventData(UIEventSystem.current);pointerData.position=Input.mousePosition;pointerHits.Clear();UIEventSystem.current.RaycastAll(pointerData,pointerHits);
            var current=pointerHits.Count>0?pointerHits[0].gameObject.GetComponent<PhysicalControlCue>():null;
            foreach(var control in controls)if(control!=null)control.SetPointerFocus(control==current);
            var active=controls.Find(c=>c!=null&&c.Held)??current;if(active!=null)Show(active);else Clear(null);
        }
        void EnsureOverlay()
        {
            if(overlay!=null)return;
            overlay=new GameObject("Physical control guidance",typeof(RectTransform)).GetComponent<RectTransform>();overlay.SetParent(transform,false);overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
            var bar=new GameObject("Current gesture",typeof(RectTransform),typeof(Image));bar.transform.SetParent(overlay,false);var r=(RectTransform)bar.transform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(24,-16);r.sizeDelta=new Vector2(Mathf.Min(400,((RectTransform)transform).rect.width*.56f-24),64);bar.GetComponent<Image>().color=new Color(.025f,.031f,.028f,.94f);bar.GetComponent<Image>().raycastTarget=false;
            prompt=MakeText("Gesture instruction",bar.transform,18);prompt.rectTransform.anchorMin=Vector2.zero;prompt.rectTransform.anchorMax=Vector2.one;prompt.rectTransform.offsetMin=new Vector2(10,2);prompt.rectTransform.offsetMax=new Vector2(-10,-2);prompt.alignment=TextAnchor.MiddleCenter;prompt.text="Наведите на подписанную деталь · зажмите ЛКМ и двигайте мышь";
        }
        internal Text MakeText(string name,Transform parent,int size)
        {var t=new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<Text>();t.transform.SetParent(parent,false);t.font=font??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;t.color=new Color(1,.88f,.65f);t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        void Bind(MonoBehaviour input,Func<Transform> target,Func<Vector2> center,Func<string> label,Func<string> gesture,Func<Vector2,bool> hit=null,Func<bool> accepted=null)
        {
            if(input.GetComponent<PhysicalControlCue>()!=null)return;EnsureOverlay();
            var cue=input.gameObject.AddComponent<PhysicalControlCue>();cue.Configure(this,target,center,label,gesture,hit,accepted,overlay);controls.Add(cue);
        }
        static Vector2 At(Transform target,Collider shape,Camera eye)=>eye==null||target==null?Vector2.zero:(Vector2)eye.WorldToScreenPoint(shape!=null?shape.bounds.center:target.position);
        static Vector2 AtUI(Component component)=>RectTransformUtility.WorldToScreenPoint(null,((RectTransform)component.transform).TransformPoint(((RectTransform)component.transform).rect.center));
        public void RefreshControls()
        {
            controls.RemoveAll(c=>c==null);
            foreach(var input in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(input==null||input.GetComponent<PhysicalControlCue>()!=null)continue;
                if(input is PhysicalEquipmentInput p)
                {
                    bool radio=p.GetComponent<ItemRotationInput>()!=null;
                    Bind(p,()=>p.Target,()=>At(p.Target,p.HitShape,p.Eye),()=>radio?"Настройка":PhysicalLabel(p),()=>radio||p.Mode=="rotate"?"ЛКМ + мышь влево / вправо":p.Mode=="pull"?"ЛКМ + потяните вниз":p.Mode=="hold"?"Удерживайте ЛКМ · отпустите для окончания":"Щёлкните ЛКМ",q=>p.IsRaycastLocationValid(q,null),()=>p.PointerActivated);
                }
                else if(input is AlarmClockInput a)Bind(a,()=>a.Target,()=>At(a.Target,a.HitShape,a.Eye),()=>a.Part=="turn"?"Развернуть":a.Part=="wind"?"Завод":a.Part=="setting"?"Стрелка":"Звонок",()=>a.Part=="wind"?"ЛКМ + круг по часовой стрелке · 2 оборота":a.Part=="setting"?"ЛКМ + круг · выставите красную стрелку":"ЛКМ + мышь влево / вправо",q=>a.IsRaycastLocationValid(q,null),()=>a.PointerActivated);
                else if(input is FuelPartInput f)Bind(f,()=>f.Target,()=>At(f.Target,f.HitShape,f.Eye),()=>f.Part=="cap"?"Пробка":"Щуп",()=>f.Part=="cap"?"ЛКМ + круг: против часовой — открыть, по часовой — закрыть":"ЛКМ + потяните вверх / вниз",q=>f.IsRaycastLocationValid(q,null),()=>f.PointerActivated);
                else if(input is ToolboxPartInput t)Bind(t,()=>t.Target,()=>At(t.Target,t.HitShape,t.Eye),()=>t.Target==t.Mechanism.Lid?"Крышка":t.Target==t.Mechanism.Tray?"Лоток":t.Target==t.Mechanism.Left?"Левая защёлка":t.Target==t.Mechanism.Right?"Правая защёлка":"Ключ",()=>t.DragControl?"ЛКМ + потяните вверх / вниз":t.Target==t.Mechanism.Wrench?"Щёлкните ЛКМ — взять ключ":"Щёлкните ЛКМ — открыть / закрыть защёлку",q=>t.IsRaycastLocationValid(q,null),()=>t.PointerActivated);
                else if(input is MainBreakerPartInput b)Bind(b,()=>b.Target,()=>b.ScreenPoint(b.HitShape.bounds.center),()=>b.Target==b.Mechanism.Cover?"Крышка щитка":"Рубильник",()=>Mathf.Abs(b.Direction.x)>Mathf.Abs(b.Direction.y)?"ЛКМ + потяните влево / вправо":"ЛКМ + потяните вверх / вниз",q=>b.IsRaycastLocationValid(q,null),()=>b.PointerActivated);
                else if(input is CisternPartInput c)Bind(c,()=>c.Target,()=>At(c.Target,c.HitShape,c.Eye),()=>c.Observation?"Вода":"Крышка",()=>c.Observation?"Удерживайте ЛКМ, чтобы рассмотреть воду":"ЛКМ + потяните вверх / вниз",q=>c.IsRaycastLocationValid(q,null),()=>c.PointerActivated);
                else if(input is MapPartInput m)Bind(m,()=>m.Target,()=>At(m.Target,m.HitShape,m.Eye),()=>m.Part=="marker"?"Маркер":m.Part=="clip"?"Зажим карты":m.Part=="first"?"Левый сгиб":"Правый сгиб",()=>m.Part=="marker"?"ЛКМ + перенесите маркер на маршрут":m.Part=="first"?"ЛКМ + потяните влево / вправо":"ЛКМ + потяните вправо / влево",q=>m.IsRaycastLocationValid(q,null),()=>m.PointerActivated);
                else if(input is MedicineCabinetInput mci)Bind(mci,()=>mci.Target,()=>At(mci.Target,mci.HitShape,mci.Eye),()=>mci.Part.StartsWith("bottle_")?"Флакон":mci.Part=="door"?"Дверца":mci.Part=="latch"?"Защёлка":"Место флакона",()=>mci.Part.StartsWith("bottle_")?(mci.Mechanism.HeldIndex==int.Parse(mci.Part.Substring(7))?"ЛКМ + мышь вбок — повернуть этикетку":"Щёлкните ЛКМ — взять; затем ведите мышь вбок"):mci.Part=="door"?"ЛКМ + потяните влево / вправо":mci.Part=="latch"?"ЛКМ + потяните вверх / вниз":"Щёлкните ЛКМ — поставить взятый флакон",q=>mci.IsRaycastLocationValid(q,null),()=>mci.PointerActivated);
                else if(input is RationCrateInput r)Bind(r,()=>r.Target,()=>At(r.Target,r.HitShape,r.Eye),()=>r.Part.StartsWith("package_")?"Упаковка":r.Part.StartsWith("latch_")?"Защёлка":r.Part=="lid"?"Крышка":"Лоток",()=>r.Part.StartsWith("package_")?"ЛКМ + перенесите в нужный лоток · или щёлкните и выберите лоток":r.Part.EndsWith("_destination")?"Щёлкните ЛКМ — положить взятую упаковку":r.Part=="lid"?"ЛКМ + потяните крышку · или щёлкните":"Щёлкните ЛКМ — открыть / закрыть",q=>r.IsRaycastLocationValid(q,null),()=>r.PointerActivated);
                else if(input is RecordPartInput rec)Bind(rec,()=>rec.Target,()=>At(rec.Target,rec.HitShape,rec.Eye),()=>RecordLabel(rec.Part),()=>rec.Part=="disc"?"Щёлкните ЛКМ — взять пластинку; затем щёлкните по диску проигрывателя":rec.Part=="platter"||rec.Part=="tray"?"Щёлкните ЛКМ — положить взятую пластинку":rec.Part=="needle"?"ЛКМ + потяните вниз / вверх":"ЛКМ + мышь влево / вправо",q=>rec.IsRaycastLocationValid(q,null),()=>rec.PointerActivated);
                else if(input is FuelTransferInput ft)Bind(ft,()=>ft.Part.EndsWith("_destination")?null:ft.Target,()=>ft.Part.EndsWith("_destination")?(Vector2)ft.Eye.WorldToScreenPoint(ft.Mechanism.transform.TransformPoint(ft.Mechanism.DropPosition(ft.Part.Substring(0,ft.Part.Length-12)))):At(ft.Target,ft.HitShape,ft.Eye),()=>ft.Part.EndsWith("_destination")?"Поставить сюда":ft.Part.StartsWith("cap")?"Пробка":ft.Part.StartsWith("filter")?"Воронка":ft.Part=="tilt"?"Наклон":"Канистра",()=>ft.Part.EndsWith("_destination")?"Щёлкните по метке места — поставить взятый предмет":ft.Part=="cap"&&!ft.Mechanism.IsCarrying?"ЛКМ + круг против часовой — открутить; затем перенесите пробку":ft.Part=="tilt"?"ЛКМ + мышь вправо — наливать; влево — остановить":"Щёлкните ЛКМ — взять; перенесите к отмеченному месту",q=>ft.IsRaycastLocationValid(q,null),()=>ft.PointerActivated);
                else if(input is DoorBoltInput db)Bind(db,()=>db.Part=="bar"?db.Stage.Bar:db.Stage.Catch,()=>db.Stage.ScreenPoint(db.Part),()=>db.Part=="bar"?"Засов":"Фиксатор",()=>db.Part=="catch"?"ЛКМ + потяните вверх / вниз":db.Stage.CatchUp?"ЛКМ + потяните влево / вправо до упора":"Удерживайте ЛКМ на засове · прогресс справа",q=>db.IsRaycastLocationValid(q,null),()=>db.PointerActivated);
                else if(input is StoryHatchInput h)Bind(h,()=>h.Stage.Part(h.Part),()=>h.Stage.ScreenPoint(h.Part),()=>h.Part=="handle"?"Ручка":"Осмотреть",()=>h.Part=="handle"?"ЛКМ + потяните вниз до упора и удерживайте":"Щёлкните ЛКМ — осмотреть",q=>h.IsRaycastLocationValid(q,null),()=>h.PointerActivated);
                else if(input is StoryPumpInput sp)Bind(sp,()=>sp.Stage.Part(sp.Part),()=>sp.Stage.ScreenPoint(sp.Part),()=>sp.Part=="valve"?"Вентиль":"Рычаг",()=>sp.Part=="valve"?"ЛКМ + круг против часовой — открыть; по часовой — закрыть":"ЛКМ + полный ход вниз, затем вверх",q=>sp.IsRaycastLocationValid(q,null),()=>sp.PointerActivated);
                else if(input is PrologueDoorInput pd)Bind(pd,()=>pd.CurrentPart,()=>pd.ScreenBounds(pd.CurrentPart).center,()=>new[]{"Стопор","Колесо","Засов","Ручка двери"}[pd.CurrentStage],()=>new[]{"ЛКМ + потяните стопор вверх","ЛКМ + ведите мышь вправо","ЛКМ + сдвиньте засов влево","ЛКМ + потяните ручку влево"}[pd.CurrentStage],q=>pd.TargetAt(q)>=0);
                else if(input is ItemRotationInput rot)Bind(rot,()=>rot.Pivot,()=>rot.ScreenCenter(),()=>"Настройка",()=>"ЛКМ + мышь влево / вправо",null,()=>rot.Allowed==null||rot.Allowed());
                else if(input is ItemHoldInput hold)Bind(hold,()=>null,()=>AtUI(hold),()=>"Удерживать",()=>"Удерживайте ЛКМ · можно отпустить и продолжить",null,()=>hold.PointerActivated);
                else if(input is MainlineDragItem drag)Bind(drag,()=>null,()=>AtUI(drag),()=>"Перенести",()=>"ЛКМ + перетащите к месту с такой же подписью",q=>!drag.Placed);
            }
            if(overlay!=null)overlay.SetAsLastSibling();
        }
        static string RecordLabel(string part)=>part=="disc"?"Пластинка":part=="platter"?"Диск проигрывателя":part=="tray"?"Подставка":part=="needle"?"Игла":part=="arm"?"Тонарм":part=="power"?"Питание":"Громкость";
        static string PhysicalLabel(PhysicalEquipmentInput input)=>input.name.Contains("Wrench")?"Ключ":input.name.Contains("primer")?"Ручная помпа":input.name.Contains("starter")?"Стартер":input.name.Contains("fuel valve")?"Топливный кран":input.name.Contains("breaker")?"Размыкатель":input.name.Contains("neighbor")?"Сигнал":"Рукоять";
        internal void Show(PhysicalControlCue cue){if(prompt!=null)prompt.text=cue.Label+" · "+cue.Gesture;}
        internal void Clear(PhysicalControlCue cue){if(prompt!=null)prompt.text="Наведите на подписанную деталь · зажмите ЛКМ и двигайте мышь";}
    }

    public sealed class PhysicalControlCue : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        PhysicalInteractionGuide guide;Func<Transform> target;Func<Vector2> center;Func<string> label,gesture;Func<Vector2,bool> hit;Func<bool> accepted;
        RectTransform pin,dot;Text caption;ObjectContour contour;bool hovered;Vector2 pointer;
        public bool Held{get;private set;}
        public string Label=>label();public string Gesture=>gesture();
        public void Configure(PhysicalInteractionGuide owner,Func<Transform> part,Func<Vector2> point,Func<string> name,Func<string> action,Func<Vector2,bool> valid,Func<bool> activated,RectTransform overlay)
        {
            guide=owner;target=part;center=point;label=name;gesture=action;hit=valid;accepted=activated;
            caption=guide.MakeText("Control label",overlay,15);pin=caption.rectTransform;pin.pivot=new Vector2(.5f,0);pin.sizeDelta=new Vector2(150,26);caption.alignment=TextAnchor.MiddleCenter;
            var marker=new GameObject("Physical control point",typeof(RectTransform),typeof(Image)).GetComponent<Image>();marker.transform.SetParent(overlay,false);marker.raycastTarget=false;marker.color=new Color(1,.8f,.42f,.9f);dot=marker.rectTransform;dot.sizeDelta=Vector2.one*4;
            var shadow=caption.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.95f);shadow.effectDistance=new Vector2(1,-1);
            RefreshVisual();
        }
        public void OnPointerEnter(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;hovered=true;pointer=e.position;RefreshVisual();}
        public void OnPointerExit(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;hovered=false;if(!Held)guide.Clear(this);RefreshVisual();}
        public void OnPointerDown(PointerEventData e){if(TesterPresentationPause.IsPaused(this)||e.button!=PointerEventData.InputButton.Left)return;pointer=e.position;Held=(accepted==null||accepted())&&(hit==null||hit(pointer));RefreshVisual();}
        public void OnPointerUp(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;Held=false;if(e!=null)pointer=e.position;hovered=hit!=null?hit(pointer):RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,pointer,null);RefreshVisual();if(!hovered)guide.Clear(this);}
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e){pointer=e.position;}
        public void OnEndDrag(PointerEventData e){Held=false;pointer=e.position;RefreshVisual();}
        void LateUpdate(){if(!TesterPresentationPause.IsPaused(this))RefreshVisual();}
        public void ResumeTesterInput(){if(Held&&!Input.GetMouseButton(0))Held=false;hovered=false;}
        public void SetPointerFocus(bool value){hovered=value;RefreshVisual();}
        void OnEnable(){if(Application.isPlaying)ResumeTesterInput();}
        public void RefreshVisual()
        {
            if(pin==null||guide==null)return;var part=target();var at=center();bool visible=isActiveAndEnabled&&(Held||hit==null||hit(at));
            pin.gameObject.SetActive(visible);dot.gameObject.SetActive(visible);if(!visible){contour?.SetGuidance(this,false);return;}
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)dot.parent,at,null,out var dotPosition);dot.localPosition=new Vector3(dotPosition.x,dotPosition.y,0);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)pin.parent,at+Vector2.up*18,null,out var local);pin.localPosition=new Vector3(local.x,local.y,0);caption.text="· "+Label;caption.color=Held||hovered?new Color(1,.91f,.69f):new Color(.96f,.82f,.59f,.9f);
            if(part!=null)
            {
                var next=part.GetComponent<ObjectContour>();
                if(next==null){var medicine=GetComponent<MedicineCabinetInput>();next=medicine!=null?medicine.Mechanism.InstallContour(part,.0015f):ObjectContour.Install(part,.0015f);}
                if(contour!=next){contour?.SetGuidance(this,false);contour=next;}contour.SetGuidance(this,Held||hovered);
            }
            if(Held||hovered)guide.Show(this);
        }
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Held=hovered=false;contour?.SetGuidance(this,false);if(pin!=null)pin.gameObject.SetActive(false);if(dot!=null)dot.gameObject.SetActive(false);if(guide!=null)guide.Clear(this);}
        void OnDestroy(){contour?.SetGuidance(this,false);if(pin!=null)RoomStage.Dispose(pin.gameObject);if(dot!=null)RoomStage.Dispose(dot.gameObject);}
    }
}
