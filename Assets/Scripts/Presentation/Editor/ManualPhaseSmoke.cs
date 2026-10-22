#if UNITY_EDITOR
using System;
using System.Linq;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class ManualPhaseSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new Exception("MANUAL_PHASE_FAIL: "+message);}
        static void Call(ShelterView view,string method,params object[] args){typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,args);}
        static void Frame(RoomStage stage,string name)
        {
            stage.Eye.Render();var previous=RenderTexture.active;RenderTexture.active=stage.Texture;
            var texture=new Texture2D(stage.Texture.width,stage.Texture.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);texture.Apply();RenderTexture.active=previous;
            Directory.CreateDirectory(".runtime");File.WriteAllBytes(".runtime/"+name+".png",texture.EncodeToPNG());
            if(name=="manual-phase-book")foreach(var label in new[]{"Правая страница","Левая страница"}){var renderer=stage.ObjectTarget(label).GetComponent<Renderer>();var uv=stage.Eye.WorldToViewportPoint(renderer.transform.TransformPoint(new Vector3(.27f,.51f,-.32f)));var color=texture.GetPixel(Mathf.RoundToInt(uv.x*texture.width),Mathf.RoundToInt(uv.y*texture.height));Need(color.r+color.g+color.b>.6f,"Held book paper is visible by candlelight: "+label);}
            UnityEngine.Object.DestroyImmediate(texture);
        }
        static void Pointer(ShelterView view,RoomStage stage,RoomObjectTarget target,string inputName)
        {
            Canvas.ForceUpdateCanvases();var input=view.GetComponentsInChildren<MonoBehaviour>().Single(i=>(i is RoomObjectInput||i is PrayerBookInput)&&i.name==inputName);var rect=input.GetComponent<RectTransform>();
            var uv=stage.Eye.WorldToViewportPoint(target.GetComponent<Renderer>().bounds.center);var point=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));
            var screen=RectTransformUtility.WorldToScreenPoint(null,point);var actual=input is RoomObjectInput room?room.Pick(screen):((PrayerBookInput)input).Pick(screen);Physics.Raycast(stage.Eye.ViewportPointToRay(uv),out var physical,stage.Eye.farClipPlane,1<<RoomStage.StageLayer,QueryTriggerInteraction.Ignore);Debug.Log("MANUAL_POINTER: target="+target.Label+" center="+stage.transform.InverseTransformPoint(target.GetComponent<Renderer>().bounds.center)+" uv="+uv+" hit="+(physical.collider!=null?physical.collider.name:"none")+" actual="+(actual!=null?actual.Label:"none"));
            Need(actual==target,"Real object raycast selects "+target.Label);
        }
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Manual phase acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.BeginGame();
                view.Model.Perform("opening_start",new System.Collections.Generic.Dictionary<string,object>{{"manual_cycle",true}});
                // This fixture is an established household; FirstHourCapture verifies real preparation.
                var flags=D.Map(D.Get(view.Model.State,"flags"));flags["opening_complete"]=true;foreach(var flag in new[]{"guide_read_rest","guide_read_watch","guide_read_radio","guide_read_window","opening_vera","generator_started","first_night_generator_failed","opening_radio","opening_sky","opening_ration","opening_prepared","opening_neighbor_greeted"})flags[flag]=true;
                view.OpenRoom("bedroom");var stage=root.GetComponentInChildren<RoomStage>();
                Need(stage.ObjectTarget("Молитвенник")!=null,"Prayer book is attached to the existing player bed");
                Need(stage.ObjectTarget("Выключатель")!=null,"Physical electrical switch exists");
                Frame(stage,"manual-phase-bedroom");
                Pointer(view,stage,stage.ObjectTarget("Молитвенник"),"Room artwork");
                Need(root.GetComponentsInChildren<Text>().Any(t=>t.name=="Manual phase HUD"&&t.text.Contains("Энергия")),"Phase and energy are visible inside room");
                Call(view,"SleepDialog");Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Спать 8 часов")),"Manual cycle has no hourly sleep");
                Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Взять молитвенник")),"Evening bedtime opens the prayer book");
                view.OpenRoom("bedroom");stage=root.GetComponentInChildren<RoomStage>();stage.ObjectTarget("Молитвенник").Click();
                var right=stage.ObjectTarget("Правая страница");Need(right!=null&&right.Activate!=null,"Right page is a separate clickable target");
                Frame(stage,"manual-phase-book");Pointer(view,stage,right,"Prayer book physical page input");
                stage.ObjectTarget("Левая страница").Click();Need(view.Model.Phase()=="Вечер","Left page does not end the evening");right.Click();
                Need(view.Model.Phase()=="Ночь","One right-page click completes automatic reading and ends evening");
                view.OpenRoom("bedroom");Call(view,"SleepDialog");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Спать до утра"),"Night has sleep until morning");
                Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Спать 8 часов")),"Night also has no hourly sleep");
                view.ReturnToCorridor();Need(view.World.Points.ContainsKey("electric_lights"),"Corridor physical switch is reachable");
                var generator=D.F(view.Model.State,"generator");view.SelectObject("electric_lights");Need(D.F(view.Model.State,"generator")==generator,"Electrical switch keeps generator running");
                Need(view.World.MainLamp.enabled&&view.World.MainLamp.intensity>0,"Candles continue burning");
                Need(!view.World.Basement.Bulb.enabled&&view.World.Basement.HasPower,"Basement electrical lamp is off while generator power remains available");
                view.SelectObject("window");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Window latch"),"Window has a physical latch control");
                view.ReturnToCorridor();view.Model.NewGame();Need(!view.World.Points.ContainsKey("electric_lights"),"Legacy game does not retain manual-only controls");D.Map(D.Get(view.Model.State,"flags"))["guide_read_rest"]=true;view.OpenRoom("bedroom");Call(view,"SleepDialog");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Спать 8 часов"),"Legacy game retains hourly sleep");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("MANUAL_PHASE_OK: player bed/book/right pages, phase sleep, HUD, switches, window latch, candles");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
