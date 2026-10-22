#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class FuelInspectionSmoke
    {
        static object Call(ShelterView v,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(v,args);
        static Dictionary<string,object> Snapshot(ShelterView v)=>(Dictionary<string,object>)typeof(GameModel).GetMethod("FuelInspectionSnapshot").Invoke(v.Model,null);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            GameObject root=null;string save=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Fuel inspection acceptance");var v=root.AddComponent<ShelterView>();Call(v,"Start");Call(v,"PrepareAuthoredPrologue");
                Need(v.Model.Perform("opening_fuel_inspection_enable").Ok,"fresh route opts into fuel inspection");Call(v,"Refresh");
                var engine=v.World.Basement.transform.Find("Cellar generator");foreach(var r in engine.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).OrderByDescending(r=>r.bounds.size.sqrMagnitude).Take(8))Debug.Log("FUEL_ASSET_GEOMETRY: "+r.name+" localCenter="+engine.InverseTransformPoint(r.bounds.center)+" size="+r.bounds.size+" top="+engine.InverseTransformPoint(r.bounds.max).y);
                var property=typeof(CorridorWorld).GetProperty("FuelInspection");var actor=property?.GetValue(v.World) as Component;Need(actor!=null,"opt-in fuel probe is actual generator geometry");
                Call(v,"ShowPrologueScene",3);if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                Need((bool)Call(v,"BreakerPointerMove","cover",1f)&&(bool)Call(v,"BreakerPointerMove","lever",1f),"existing breaker connects house");Call(v,"FinishAuthoredPrologue");
                foreach(string topic in new[]{"sit","plan"})Need(v.Model.Perform("conversation_question",new Dictionary<string,object>{{"npc","vera"},{"topic",topic}}).Ok,"Vera inspection introduction");
                v.SelectObject("pump");Need((bool)Call(v,"CisternPointerMove",1f)&&(bool)Call(v,"CisternPointerObserve",.8f),"existing water inspection precedes fuel");Call(v,"CloseModal");
                var pos=v.World.Eye.transform.position;var rot=v.World.Eye.transform.rotation;float fov=v.World.Eye.fieldOfView;v.SelectObject("generator");
                Need(v.FocusId=="fuel_inspection"&&root.GetComponentsInChildren<FuelPartInput>().Length==2,"current required fuel inspection opens from actual generator before optional night reserve");
                var controls=root.GetComponentsInChildren<FuelPartInput>();var capControl=controls.Single(c=>c.Part=="cap");var gripControl=controls.Single(c=>c.Part=="rod");var capShapes=capControl.Mechanism.Surfaces.Where(shape=>shape.transform.IsChildOf(capControl.Target)).ToArray();var capBounds=PhysicalPointerHit.ScreenBounds(capControl.Eye,capControl.Target,capControl.HitShape,capShapes);int visibleCapPoints=0,stolenCapPoints=0;
                for(int y=0;y<9;y++)for(int x=0;x<9;x++){var point=new Vector2(Mathf.Lerp(capBounds.xMin,capBounds.xMax,(x+.5f)/9),Mathf.Lerp(capBounds.yMin,capBounds.yMax,(y+.5f)/9));if(!PhysicalPointerHit.Accept(capControl.Eye,capControl.Target,capControl.HitShape,capControl.Mechanism.Surfaces,point,0,capShapes))continue;visibleCapPoints++;if(gripControl.IsRaycastLocationValid(point,null))stolenCapPoints++;}
                Debug.Log("FUEL_NEIGHBOUR_TARGETS: actualVisibleCapPixels="+visibleCapPoints+" stolenByGripPadding="+stolenCapPoints);Need(visibleCapPoints>0,"Cap has visible actual surface pixels");Need(stolenCapPoints==0,"Raised grip padding must not steal presses on the visible cap");
                Need(!(bool)Call(v,"FuelPointerMove","rod",1f),"sealed cap blocks real probe pull");
                Need((bool)Call(v,"FuelPointerRadial","cap",true)&&D.F(Snapshot(v),"cap")==0,"cap tap cannot unscrew the tank");
                Need((bool)Call(v,"FuelPointerRadial","cap",false)&&D.F(Snapshot(v),"cap")==0,"radial cap drag cannot unscrew the tank");
                Need((bool)Call(v,"FuelPointerMove","cap",.46f)&&Math.Abs(D.F(Snapshot(v),"cap")-.46)<.03,"real circular pointer unscrews partially");
                save=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","fuel-smoke-"+Guid.NewGuid().ToString("N")+".json"));Need(v.Model.SaveGame(save),"partial cap saves");Call(v,"CloseModal");v.World.Points.Remove("fuel_inspection");UnityEngine.Object.DestroyImmediate(actor.gameObject);
                Need(v.Model.LoadGame(save),"partial cap reloads");v.SelectObject("generator");Need((bool)Call(v,"FuelPointerMove","cap",1f),"fresh saved hinge stays rotatable");
                Need((bool)Call(v,"FuelPointerMove","rod",1f)&&D.B(Snapshot(v),"observed")&&!D.B(Snapshot(v),"checked")&&FirstDaysSystem.PowerOn(v.Model.State),"visible fuel mark does not prematurely trigger failure");
                Need(!(bool)Call(v,"FuelPointerMove","cap",-1f),"raised probe prevents retightening");Need((bool)Call(v,"FuelPointerMove","rod",-1f)&&(bool)Call(v,"FuelPointerMove","cap",-1f),"real gestures return probe and seal cap");
                Need(D.B(Snapshot(v),"checked")&&!FirstDaysSystem.PowerOn(v.Model.State)&&D.S(v.Model.State,"visitor")=="lev","sealed inspection triggers existing outage and Lev exactly at completion");Call(v,"CloseModal");
                Need(Vector3.Distance(pos,v.World.Eye.transform.position)<.001f&&Quaternion.Angle(rot,v.World.Eye.transform.rotation)<.01f&&Math.Abs(fov-v.World.Eye.fieldOfView)<.001f,"camera restored");
                Debug.Log("FUEL_INSPECTION_SMOKE_OK: cap circular gesture, probe pull-return, physical gates, partial fresh reload, sealed story commit, camera");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(save!=null)foreach(string s in new[]{"",".bak"})if(File.Exists(save+s))File.Delete(save+s);}
        }
    }
}
#endif
