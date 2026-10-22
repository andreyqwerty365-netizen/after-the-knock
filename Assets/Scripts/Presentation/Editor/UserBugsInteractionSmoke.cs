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
    public static class UserBugsInteractionSmoke
    {
        static int failures;
        static void Check(bool ok,string text){if(!ok){failures++;Debug.LogError("USER_BUG_REPRO: "+text);}}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("User interaction regressions");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                view.Model.Perform("tutorial_start");view.BeginGame();view.ReturnToCorridor();Physics.SyncTransforms();
                var engine=view.World.Basement.transform.Find("Cellar generator");var visible=engine.Find("Ready model: portable_generator");
                Check(visible.GetComponentsInChildren<MeshFilter>().All(m=>m.GetComponent<Collider>()!=null&&m.GetComponent<Collider>().enabled),"visible generator meshes must accept aim across their surface");
                var wrench=view.World.Basement.GetComponentsInChildren<Transform>().Single(t=>t.name=="Poly Haven / combination_wrench");
                var point=wrench.GetComponent<ShelterPoint>();Check(point!=null&&point.Id=="basement_wrench"&&wrench.GetComponentsInChildren<Collider>().Any(c=>c.enabled),"the visible wrench itself must be selectable");
                var tank=view.World.Basement.transform.Find("Pump pressure vessel");Physics.SyncTransforms();
                bool waterHit=Physics.Raycast(new Ray(tank.position-Vector3.forward*.8f,Vector3.forward),out var tankHit,1f);
                Check(waterHit&&tankHit.collider.GetComponentInParent<ShelterPoint>()?.Id=="pump","the visible water vessel itself must open the water check: "+(waterHit?tankHit.collider.name+" / "+tankHit.collider.GetComponentInParent<ShelterPoint>()?.Id:"no hit"));
                Call(view,"OpenItemInteraction","generator");var generator=engine.GetComponent<GeneratorMechanism>();var serviceKey=engine.Find("Service wrench pivot");
                generator.Set(.5f,0,0,true,false,true);generator.SendMessage("Update");var generatorCamera=view.World.Eye;
                Vector2 keyCentre=generatorCamera.WorldToScreenPoint(serviceKey.position);Vector2 keyBefore=(Vector2)generatorCamera.WorldToScreenPoint(serviceKey.TransformPoint(Vector3.right*.12f))-keyCentre;
                generator.Set(.5f,45,45,true,false,true);generator.SendMessage("Update");Vector2 keyAfter=(Vector2)generatorCamera.WorldToScreenPoint(serviceKey.TransformPoint(Vector3.right*.12f))-keyCentre;
                Check(Vector2.SignedAngle(keyBefore,keyAfter)<0,"clockwise repair input must visibly turn the wrench clockwise");Call(view,"CloseModal");
                Call(view,"OpenItemInteraction","radio");var spindle=view.World.GetComponentInChildren<HouseRadioSpindle>();
                var dial=spindle.Dial;spindle.Set(.3f);var cam=view.World.Eye;
                Vector2 centre=cam.WorldToScreenPoint(dial.position);Vector2 before=(Vector2)cam.WorldToScreenPoint(dial.TransformPoint(Vector3.right*.02f))-centre;
                spindle.Set(.325f);Vector2 after=(Vector2)cam.WorldToScreenPoint(dial.TransformPoint(Vector3.right*.02f))-centre;
                float angle=Vector2.SignedAngle(before,after);Check(angle<0,"clockwise pointer input must visibly turn the dial clockwise, angle="+angle);
                Call(view,"CloseModal");D.Map(D.Get(view.Model.State,"flags"))["generator_started"]=true;view.Model.State["generator"]=100d;root.SendMessage("Refresh");Call(view,"OpenItemInteraction","neighbor_signal");
                var lamps=view.World.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).ToArray();
                Check(lamps.Length>0&&lamps.All(l=>!l.enabled),"the house signal starts between flashes with the existing lights off");
                var signal=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="Physical neighbor signal input");signal.Press();Check(lamps.All(l=>l.enabled),"holding the wall switch lights the existing lamps");signal.Released(2f);Check(lamps.All(l=>!l.enabled),"releasing the wall switch ends the actual flash");
                Check(!view.World.GetComponentsInChildren<Transform>().Any(t=>t.name=="Actual signal lamp bulb"||t.name=="Signal lamp wooden base"),"neighbor signal needs the wall switch without an extra bulb on the wall");
                Call(view,"CloseModal");TimeCycleSystem.Begin(view.Model.State,view.Model.Content);view.SelectObject("window");var button=root.GetComponentsInChildren<Button>().Single(b=>b.name=="Window latch");
                var label=button.GetComponentInChildren<Text>();string old=label.text;button.onClick.Invoke();
                var current=root.GetComponentsInChildren<Button>().Single(b=>b.name=="Window latch");
                Check(current==button&&label.text!=old,"window toggling preserves the visible sash and updates the handle instead of rebuilding the scene");
                Check(root.GetComponentsInChildren<Text>().Single(t=>t.name=="Exterior description").text==D.S(view.Model.ExteriorSnapshot("window"),"description"),"window description immediately follows the changed latch state");
                Call(view,"CloseModal");view.Model.Perform("opening_start",new System.Collections.Generic.Dictionary<string,object>{{"manual_cycle",true}});var flags=D.Map(D.Get(view.Model.State,"flags"));
                flags["opening_prologue_finished"]=true;flags["opening_vera"]=true;flags["opening_water_checked"]=true;flags["opening_fuel_checked"]=true;flags["generator_started"]=true;
                Call(view,"OpenItemInteraction","radio");
                Check(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Opening bunker contact"),"radio must expose the promised bunker contact before the bulletin");
                Call(view,"CloseModal");Call(view,"OpenOpeningPreparation");
                Check(!root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Свет есть, двор проверили")),"early watch cannot claim unseen courtyard checks");
                Call(view,"OpenPrayerBook");Check(!root.GetComponentsInChildren<Transform>().Any(t=>t.name=="Prayer book physical page input")&&root.GetComponentsInChildren<Text>().Any(t=>t.text==OpeningSystem.Goal(view.Model.State)),"bedtime displays the current unfinished step before opening the book");
                Call(view,"OpenFirstDaysPlan");
                Check(root.GetComponentsInChildren<Text>().Any(t=>t.text==OpeningSystem.Goal(view.Model.State))&&!root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Завершить подсказки")||t.text.Contains("Окно и радио можно проверять свободно")||t.text.StartsWith("○ ")),"opening plan shows the current task without skipping preparation or listing future lessons");
                Call(view,"CloseModal");view.Model.NewGame();view.Model.Perform("tutorial_start");view.Model.State["visitor"]="lev";
                foreach(float scale in new[]{1f,1.4f})
                {
                    GamePreferences.Set("text_scale",scale);Call(view,"RenderExterior","door");
                    Check(view.DoorQuestionButtonCount<=2,"visitor questions are offered in small readable groups at text scale "+scale);
                    var firstQuestions=root.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Door question: ")).Select(b=>b.name).ToArray();
                    var next=root.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Visitor next topics");Check(next!=null,"additional relevant visitor questions have a reachable next page");
                    if(next!=null){next.onClick.Invoke();var nextQuestions=root.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Door question: ")).Select(b=>b.name).ToArray();Check(nextQuestions.Length>0&&!nextQuestions.Intersect(firstQuestions).Any(),"pagination actually exposes another set of questions");var previous=root.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Visitor previous topics");Check(previous!=null,"visitor question pages allow returning");previous?.onClick.Invoke();}
                    // Measure the final read page, when every response control becomes available.
                    for(int page=0;page<20&&(view.DialogueTyping||view.DialogueHasNext);page++){if(view.DialogueTyping)Call(view,"CompleteTyping");else view.AdvanceDialogue();}
                    var options=root.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Visitor response options");options.gameObject.SetActive(true);Canvas.ForceUpdateCanvases();
                    var reading=options.GetComponentInParent<ScrollRect>();Check(reading==null||reading.content.rect.height<=reading.viewport.rect.height+3,"visitor response pages fit the reading area at text scale "+scale);
                    var nextAfterReading=root.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Visitor next topics");
                    if(nextAfterReading!=null){string readPage=view.CurrentDialogueText;nextAfterReading.onClick.Invoke();Check(!view.DialogueTyping&&!view.DialogueHasNext&&view.CurrentDialogueText==readPage,"changing question pages preserves the already read reply without repeating its speech");}
                    Call(view,"CloseModal");
                }
                GamePreferences.Set("text_scale",1f);
                if(failures==0)Debug.Log("USER_BUG_INTERACTION_OK: generator surfaces, actual wrench, screen-space dial direction, wall switch, persistent window sash");
            }
            catch(Exception error){failures++;Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(failures==0?0:1);
        }
    }
}
#endif
