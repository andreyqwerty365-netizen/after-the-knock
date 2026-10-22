using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        MapInspectionMechanism mapInspectionMechanism;Text mapGestureHint;RectTransform mapDetails;
        void OpenMapInspection()
        {OpenMapInspection(false);}
        void OpenMapInspection(bool story)
        {
            var result=Model.Perform("map_inspection_enable");if(!result.Ok){Notice(result.Message,warm);return;}CloseModal(false);
            storyMapContext=story;
            if(mapInspectionMechanism==null)mapInspectionMechanism=MapInspectionMechanism.Install(World.transform);mapInspectionMechanism.gameObject.SetActive(true);mapInspectionMechanism.SetStoryContext(storyMapContext);mapInspectionMechanism.SetState(MapInspectionVisualSnapshot(),true);mapInspectionMechanism.SetRoutesKnown(storyMapContext?Bool(Map(Get(Model.State,"flags")),"story_items_map_briefed"):!OpeningSystem.Active(Model.State)&&Model.CampaignEnabled);
            mapInspectionMechanism.InspectionLight.enabled=true;FocusId="map";modalKind="map_inspection";modalUI=Layer("Physical folding route map",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            World.Eye.transform.position=mapInspectionMechanism.transform.TransformPoint(new Vector3(.1f,1.45f,-1.30f));World.Eye.transform.LookAt(mapInspectionMechanism.transform.TransformPoint(new Vector3(.35f,0,0)));World.Eye.fieldOfView=46;
            MapControl("second",mapInspectionMechanism.Second);MapControl("first",mapInspectionMechanism.First);MapControl("clip",mapInspectionMechanism.Clip);MapControl("marker",mapInspectionMechanism.Marker);
            foreach(var destination in mapInspectionMechanism.Destinations)
            {
                var tag=Image("Map route label: "+destination.Key,modalUI.transform,InteractionRoundedSprite());tag.type=UnityEngine.UI.Image.Type.Sliced;tag.color=new Color(.055f,.045f,.027f,.91f);tag.raycastTarget=false;tag.rectTransform.sizeDelta=new Vector2(112,32);
                if(storyMapContext)tag.rectTransform.sizeDelta=new Vector2(185,48);
                var caption=Text(storyMapContext?StoryItemSystem.MapPointLabel(destination.Key):destination.Key=="boardwalk"?"Настил":"Лаз",tag.transform,18,paper,bodyFont);Fill(caption.rectTransform,6,3,6,3);caption.alignment=TextAnchor.MiddleCenter;caption.raycastTarget=false;
                var label=tag.gameObject.AddComponent<MapRouteLabel>();label.Mechanism=mapInspectionMechanism;label.Eye=World.Eye;label.Anchor=destination.Value+Vector3.forward*.11f;
            }
            var panel=Image("Map route sidebar",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.95f);var pr=panel.rectTransform;pr.anchorMin=pr.anchorMax=new Vector2(1,.5f);pr.pivot=new Vector2(1,.5f);pr.sizeDelta=new Vector2(430,650);pr.anchoredPosition=new Vector2(-35,0);
            var content=Node("Map route contents",panel.transform);Fill(content,24,24,24,24);Vertical(content,9);Eyebrow(content,storyMapContext?"КАРТА / ВЕРХНЯЯ ТРОПА":"КАРТА / ПЛАН ВЫХОДА");mapGestureHint=Paragraph(content,"",19);Gap(content,8);mapDetails=Node("Map selected route conditions",content);Vertical(mapDetails,7);
            var exit=Node("Map put down",modalUI.transform);exit.anchorMin=exit.anchorMax=new Vector2(0,0);exit.pivot=Vector2.zero;exit.sizeDelta=new Vector2(245,60);exit.anchoredPosition=new Vector2(50,35);Vertical(exit,0);Choice(exit,"Убрать карту",CloseModal,false,20);
            RefreshMapInspectionHint();RefreshMapInspectionDetails();SyncInput();FadeIn(modalUI,.15f);
        }
        void MapControl(string part,Transform target)
        {
            var image=Image("Map input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
            var input=image.gameObject.AddComponent<MapPartInput>();input.Mechanism=mapInspectionMechanism;input.Target=target;input.HitShape=MainBreakerMechanism.ControlShape(target);input.Eye=World.Eye;input.Part=part;input.Read=()=>Float(Model.MapInspectionSnapshot(),part);
            input.Begin=()=>
            {
                var s=Model.MapInspectionSnapshot();string problem=part=="first"&&Float(s,"clip")<.95f?"Сначала сдвиньте металлический зажим вправо.":part=="second"&&Float(s,"first")<.95f?"Сначала разверните левый сгиб.":part=="first"&&Float(s,"second")>.05f?"Сначала сложите правую часть карты.":part=="clip"&&(Float(s,"first")>.05f||Float(s,"second")>.05f)?"Зажим ставят на сложенный лист.":part=="marker"&&!Bool(s,"ready")?"Сначала разверните карту полностью.":"";
                if(problem.Length>0){if(mapGestureHint!=null)mapGestureHint.text=problem;return false;}return true;
            };
            input.Preview=value=>mapInspectionMechanism.Preview(part,value);input.Commit=value=>MoveMapPart(part,value);input.Select=SelectMapRoute;
        }
        void MoveMapPart(string part,float value)
        {
            var before=Model.MapInspectionSnapshot();var result=Model.Perform("map_inspection_move",AfterTheKnock.C.Obj("source","map_inspection","part",part,"value",value));mapInspectionMechanism?.SetState(MapInspectionVisualSnapshot(),!Application.isPlaying);
            if(!result.Ok){if(mapGestureHint!=null)mapGestureHint.text=result.Message;return;}if(Mathf.Abs(Float(before,part)-value)>.04f)PlayMapGesture(part);RefreshMapInspectionHint();RefreshMapInspectionDetails();
        }
        void SelectMapRoute(string route)
        {
            if(route.Length==0){mapInspectionMechanism.SetState(MapInspectionVisualSnapshot(),true);if(mapGestureHint!=null)mapGestureHint.text=storyMapContext?"Перенесите метку внутрь кружка нужной отметки.":"Перенесите метку внутрь кружка маршрута. Выбор можно изменить.";return;}
            var result=storyMapContext?Model.Perform("story_map_mark",AfterTheKnock.C.Obj("stage","upper_route","point",route,"source","map_inspection")):Model.Perform("map_inspection_select",AfterTheKnock.C.Obj("source","map_inspection","route",route));mapInspectionMechanism.SetState(MapInspectionVisualSnapshot(),true);RefreshMapInspectionHint();RefreshMapInspectionDetails();if(!result.Ok&&mapGestureHint!=null)mapGestureHint.text=result.Message;else PlayMapGesture("clip");
        }
        void RefreshMapInspectionHint()
        {
            if(mapGestureHint==null)return;var s=Model.MapInspectionSnapshot();mapGestureHint.text=Float(s,"clip")<.95f?"Захватите зажим и сдвиньте вправо.":Float(s,"first")<.95f?"Потяните верхний сгиб влево.":Float(s,"second")<.95f?"Потяните оставшийся сгиб вправо.":storyMapContext?StoryItemSystem.Ready(Model.State,"map")?"Обе отметки сопоставлены. Подтвердите проверку тропы с Верой.":"Перенесите красную метку по очереди на верхнюю тропу и непроверенные опоры.":OpeningSystem.Active(Model.State)?"Карта раскрыта. Пока здесь только путь от бункера к усадьбе.":Str(s,"route").Length==0?"Перетащите красную метку на кружок нужного маршрута.":"Метка на карте показывает выбранный путь. Её можно перенести; выход подтверждается отдельно.";
        }
        void RefreshMapInspectionDetails()
        {
            if(mapDetails==null)return;foreach(Transform child in mapDetails)Kill(child.gameObject);if(storyMapContext){AddStoryMapDetails();return;}var s=Model.MapInspectionSnapshot();if(!Bool(s,"ready")){Small(mapDetails,"Разверните лист, чтобы прочитать план и выбрать путь.",18,sage);return;}
            if(OpeningSystem.Active(Model.State)){Paragraph(mapDetails,"Вера: «Сначала вода, свет и первая ночь. Завтра спросим у тех, кто знает дорогу».",19);return;}
            if(!Model.CampaignEnabled){Paragraph(mapDetails,"Маршрут обрывается у леса. Подготовку вылазок обсудим с жильцами.",19);Choice(mapDetails,"Жильцы",OpenPeople,false,19);return;}
            var finale=CampaignSystem.Finale(Model.State,Model.Campaign);Small(mapDetails,Str(finale,"objective"),17,sage);string selected=Str(s,"route");var route=List(Get(finale,"routes")).Select(Map).FirstOrDefault(r=>Str(r,"id")==selected);
            if(route!=null)
            {
                Heading(mapDetails,Str(route,"title"),27);var requirements=Map(Get(route,"requirements"));var flags=Map(Get(Model.State,"flags"));
                foreach(var raw in List(Get(requirements,"flags")))
                {
                    string key=Convert.ToString(raw);bool ready=key=="safe_weather"?!Bool(Map(Get(Model.State,"weather")),"danger"):Bool(flags,key);if(key=="generator_repaired")ready=ready&&Float(Model.State,"generator")>10&&Float(Map(Get(Model.State,"resources")),"fuel")>0;
                    string label=key=="route_known"?"Настил проверен":key=="radio_checked"?"Сигнал принят":key=="generator_repaired"?"Генератор работает":key=="group_ready"?"План согласован":key=="safe_weather"?"Погода позволяет выйти":key=="service_hatch_open"?"Лаз открыт":"Путь подготовлен";
                    Small(mapDetails,(ready?"✓  ":"○  ")+label,17,ready?sage:warm);
                }
                foreach(var cost in Map(Get(requirements,"resources"))){bool enough=Float(Map(Get(Model.State,"resources")),cost.Key)>=Convert.ToDouble(cost.Value);Small(mapDetails,(enough?"✓  ":"○  ")+StockText(AfterTheKnock.C.Obj(cost.Key,cost.Value),true),17,enough?sage:warm);}
                if(Float(requirements,"player_health")>0)Small(mapDetails,"Здоровье: "+Float(Map(Get(Model.State,"player")),"health")+" / "+Float(requirements,"player_health"),17,sage);
                var confirm=Choice(mapDetails,"Подтвердить выход",()=>BeginFinale(selected),Bool(route,"ready"),20);confirm.name="Map confirm departure";confirm.interactable=Bool(route,"ready");
            }
            if(Bool(Map(Get(Model.State,"flags")),"route_known")&&!Bool(Map(Get(Model.State,"flags")),"group_ready"))Choice(mapDetails,"Согласовать общий выход"+DurationLabel(60)+EnergyLabel("gather_group"),()=>{var result=Model.Perform("gather_group");Refresh();RefreshMapInspectionDetails();if(!result.Ok)Notice(result.Message,warm);},false,18);
            Choice(mapDetails,"Подготовить вылазку",OpenMapExpeditions,false,18);
        }
        void OpenMapExpeditions()
        {
            var body=Overlay("map_expeditions",760);Heading(body,"Подготовка вылазок",38);foreach(var entity in Model.Entities()){if(Str(entity,"status")!="resident")continue;string id=Str(entity,"entity_id");Choice(body,Str(entity,"name",id),()=>OpenExpeditionPreparation(id),false,20);}Choice(body,"К карте",()=>RenderObject("map"),false,20);
        }
        void PlayMapGesture(string part){var clip=Resources.Load<AudioClip>(part=="clip"?"Audio/Toolbox/latch":"Audio/Mixkit/page");if(clip!=null&&sounds!=null)sounds.PlayOneShot(clip,.30f);}
        void CloseMapInspection()
        {
            if(mapInspectionMechanism==null||!mapInspectionMechanism.gameObject.activeSelf)return;if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<MapPartInput>())input.Finish();mapInspectionMechanism.Previewing=false;mapInspectionMechanism.SetState(MapInspectionVisualSnapshot(),true);mapInspectionMechanism.InspectionLight.enabled=false;mapInspectionMechanism.gameObject.SetActive(false);mapGestureHint=null;mapDetails=null;storyMapContext=false;
        }
    }
}
