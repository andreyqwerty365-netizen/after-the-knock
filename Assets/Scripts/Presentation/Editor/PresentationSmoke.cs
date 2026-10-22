#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class PresentationSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Presentation smoke");
                var view=go.AddComponent<ShelterView>();
                go.SendMessage("Start");
                Require(view.Model!=null,"GameModel must load from packaged content");
                Require(go.GetComponentsInChildren<CharacterController>().Length==1,"Free first-person corridor requires one CharacterController, not camera-position clamping");
                Require(go.GetComponentsInChildren<Collider>().Count(x=>!(x is CharacterController)&&!x.isTrigger)>=5,"Corridor floor and walls must provide physical collision");
                Require(view.InteractableCount>=8,"Corridor retains meaningful world interactions");
                Require(view.World.Eye!=null,"Corridor must contain a first-person 3D camera");
                Require(Property<bool>(view,"UsesCorridorWorld"),"Presentation must use replaceable CorridorWorld");
                view.BeginGame();Require(!view.ClockSeen,"Exact time is private until clock inspection");
                Require(Property<bool>(view,"MovementEnabled"),"Movement enabled after entering corridor");
                Require(!Property<bool>(view,"RoomOverlayActive"),"Corridor begins without fullscreen room overlay");
                foreach(var scroll in go.GetComponentsInChildren<ScrollRect>())Require(scroll.viewport.GetComponent<Image>().raycastTarget,"Transparent scroll viewport must receive pointer events over paragraphs");
                var corridorType=typeof(ShelterView).Assembly.GetType("AfterTheKnock.CorridorWorld");
                Require(corridorType!=null,"CorridorWorld runtime component must exist");
                var corridor=go.GetComponentInChildren(corridorType);
                Require(corridor!=null,"CorridorWorld must be attached to presentation");
                Require(corridorType.GetMethod("BeginDoor",BindingFlags.Public|BindingFlags.Instance)!=null,"Four rooms must be entered through animated BeginDoor(room) transition");
                TestWallCollision(go.GetComponentInChildren<CharacterController>());
                view.SelectObject("clock");view.Act("clock");Require(view.ClockSeen,"Clock action must reveal precise time");
                foreach(string room in new[]{"kitchen","infirmary","bedroom","storage"})
                {
                    view.OpenRoom(room);Require(view.FocusId==room,"Room illustration independently selectable: "+room);
                    Require(Property<bool>(view,"RoomOverlayActive")&&Property<bool>(view,"RoomOverlayFullscreen"),"Room art must fill screen: "+room);
                    var artwork=go.GetComponentsInChildren<RawImage>().SingleOrDefault(x=>x.gameObject.name=="Room artwork");
                    Require(artwork!=null&&artwork.texture is RenderTexture&&artwork.texture.width>=400&&artwork.rectTransform.anchorMin==Vector2.zero&&artwork.rectTransform.anchorMax==Vector2.one,"3D room camera must fill the canvas: "+room);
                    Require(go.GetComponentsInChildren<RoomStage>().Length==1,"Room must use its furnished 3D stage: "+room);
                    Require(!go.GetComponentsInChildren<Button>().Any(x=>x.gameObject.name.StartsWith("Hotspot: ")),"Room has no floating label inputs: "+room);
                    Require(go.GetComponentInChildren<RoomStage>().GetComponentsInChildren<RoomObjectTarget>().Count(x=>x.Activate!=null)>=(room=="kitchen"?2:3),"Room retains physically bound object actions: "+room);
                    Require(!Property<bool>(view,"MovementEnabled"),"Modal room releases first-person input: "+room);
                    Invoke(view,"ReturnToCorridor");Require(!Property<bool>(view,"RoomOverlayActive")&&Property<bool>(view,"MovementEnabled"),"Returning from room restores corridor controls");
                }
                view.OpenPeople();Require(view.FocusId=="people","Portrait dialogue opens");Require(!Property<bool>(view,"MovementEnabled"),"Portrait menu suspends first-person input");
                Invoke(view,"ReturnToCorridor");view.OpenJournal();Require(view.FocusId=="journal","Knowledge overlay opens");Require(!Property<bool>(view,"MovementEnabled"),"Knowledge overlay suspends first-person input");
                var journalScroll=go.GetComponentInChildren<ScrollRect>();Require(journalScroll!=null&&journalScroll.viewport.GetComponent<Image>().raycastTarget,"Knowledge paragraph viewport must actually receive scroll input");
                Invoke(view,"ReturnToCorridor");view.SelectObject("door");Require(view.FocusId=="door","Entrance interaction opens");
                view.OpenRoom("kitchen");view.SelectObject("generator");
                var resources=D.Map(D.Get(view.Model.State,"resources"));resources["materials"]=0;resources["fuel"]=0;
                view.Act("repair");
                Require(go.GetComponentsInChildren<Text>().Any(x=>x.text=="Нужны два материала и одно топливо."&&x.gameObject.activeInHierarchy),"Refused action reason must stay visible above a room/modal with corridor HUD hidden");
                Invoke(view,"ReturnToCorridor");
                var thermometerEntry=D.List(D.Get(view.Model.Content,"journal")).Select(D.Map).Single(x=>D.S(x,"id")=="observation_thermometer");
                string nativeThermometerText=D.S(thermometerEntry,"text");
                thermometerEntry["source"]="Термометр у окна";
                thermometerEntry["text"]="Показание изменилось с +12°C до +7°C. Датчик окислен; одного показания недостаточно.";
                view.Act("thermometer");view.SelectObject("thermometer");
                Require(go.GetComponentsInChildren<Text>().Any(x=>x.fontSize==67&&x.text.Replace(" ","")=="+7°C"),"First thermometer heading must show latest +7°C from 'Термометр у окна', not initial +12°C or unknown");
                Invoke(view,"ReturnToCorridor");
                thermometerEntry["text"]=nativeThermometerText;view.Model.NewGame();view.Act("thermometer");view.SelectObject("thermometer");
                Require(go.GetComponentsInChildren<Text>().Any(x=>x.fontSize==67&&x.text.Replace(" ","")=="+7°C"),"Packaged first thermometer observation without degree units must still display latest +7°C");
                Invoke(view,"ReturnToCorridor");
                D.Map(D.Get(view.Model.State,"flags"))["hallucination"]=true;go.SendMessage("Refresh");Require(view.VisualDisturbanceCount==1,"Hallucination flag triggers one visual disturbance");go.SendMessage("Refresh");Require(view.VisualDisturbanceCount==1,"One-shot visual disturbance must not repeat every refresh");
                UnityEngine.Object.DestroyImmediate(go);
                Debug.Log("PRESENTATION_SMOKE_OK: physical first-person corridor, wall collision, clock privacy, four fullscreen room illustrations, portrait/knowledge input suspension and return");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static T Property<T>(object source,string name)
        {
            var property=source.GetType().GetProperty(name,BindingFlags.Public|BindingFlags.Instance);
            Require(property!=null,"Presentation must expose behavioral property "+name);
            return (T)property.GetValue(source,null);
        }
        static void Invoke(object source,string name)
        {
            var method=source.GetType().GetMethod(name,BindingFlags.Public|BindingFlags.Instance);
            Require(method!=null,"Presentation must expose interaction "+name);method.Invoke(source,null);
        }
        static void TestWallCollision(CharacterController controller)
        {
            Require(controller!=null&&controller.enabled,"Player collision capsule must be enabled");
            Physics.SyncTransforms();var start=controller.transform.position;var direction=Vector3.right;
            var origin=controller.bounds.center;
            var hit=Physics.RaycastAll(origin,direction,30,~0,QueryTriggerInteraction.Ignore).Where(x=>x.collider!=controller&&x.collider.gameObject!=controller.gameObject).OrderBy(x=>x.distance).FirstOrDefault();
            Require(hit.collider!=null,"Physical wall must bound the narrow corridor to the right");
            controller.Move(direction*(hit.distance+2));Physics.SyncTransforms();
            float traveled=Vector3.Dot(controller.transform.position-start,direction);
            Require(traveled<=hit.distance-controller.radius+.25f,"CharacterController movement must stop at real wall collision");
            Require(traveled>=-.1f,"Collision must not teleport player behind starting point");
            controller.enabled=false;controller.transform.position=start;controller.enabled=true;Physics.SyncTransforms();
        }
        static void Require(bool condition,string message){if(!condition)throw new Exception("PRESENTATION_SMOKE_FAIL: "+message);}
    }
}
#endif
