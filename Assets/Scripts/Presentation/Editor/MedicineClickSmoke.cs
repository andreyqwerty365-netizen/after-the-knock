#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public static class MedicineClickSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("MEDICINE_CLICK_REGRESSION_FAIL: "+message);}
        static void Settle(ShelterView view){Field<MedicineCabinetMechanism>(view,"activeMedicineCabinet").Apply(view.Model.MedicineCabinetSnapshot(),true);Call(view,"UpdateMedicineCabinet");}
        static PointerEventData Pointer(ShelterView view,string part)
        {
            var controls=Field<GameObject>(view,"modalUI").GetComponentsInChildren<MedicineCabinetInput>();
            Physics.SyncTransforms();foreach(var control in controls)control.UpdateProjection();Canvas.ForceUpdateCanvases();
            view.World.Eye.Render();Canvas.ForceUpdateCanvases();
            var input=controls.Single(c=>c.Part==part);var bounds=input.HitShape.bounds;int maxHits=0;string firstHit="none";int valid=0;
            for(int y=0;y<31;y++)for(int x=0;x<31;x++)
            {
                var sample=bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-15)*.05f+input.Eye.transform.up*bounds.extents.magnitude*(y-15)*.05f;
                var data=new PointerEventData(EventSystem.current){position=input.Eye.WorldToScreenPoint(sample),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>maxHits){maxHits=hits.Count;firstHit=hits[0].gameObject.name;}if(input.IsRaycastLocationValid(data.position,null))valid++;
                if(hits.Count>0&&hits[0].gameObject==input.gameObject&&input.IsRaycastLocationValid(data.position,null))return data;
            }
            throw new InvalidOperationException("MEDICINE_CLICK_REGRESSION_FAIL: real GraphicRaycaster cannot reach "+part+" depth="+input.GetComponent<UnityEngine.UI.Graphic>().depth+" registry="+RaycasterManager.GetRaycasters().Count+" hitCount="+maxHits+" first="+firstHit+" colliderValid="+valid+" pixelRect="+view.World.Eye.pixelRect+" screen="+Screen.width+"x"+Screen.height);
        }
        static void Click(ShelterView view,string part)
        {
            var data=Pointer(view,part);var input=Field<GameObject>(view,"modalUI").GetComponentsInChildren<MedicineCabinetInput>().Single(c=>c.Part==part);
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);Need(input.PointerActivated,"actual pointer down activates "+part);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);Settle(view);
        }
        static bool Highlight(MedicineCabinetMechanism actor,string part)
        {
            var method=actor.GetType().GetMethod("PlacementHighlighted");return method!=null&&(bool)method.Invoke(actor,new object[]{part});
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Medicine click placement regression");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(EventSystem.current==null)typeof(EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<EventSystem>(),null);
                if(RaycasterManager.GetRaycasters().Count==0)foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>())typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                view.LaunchTesterScenario("latest","medicine_cabinet");
                Need((bool)Call(view,"MedicinePointerMove","latch",1f,false),"open latch");Settle(view);Need((bool)Call(view,"MedicinePointerMove","door",1f,false),"open door");Settle(view);
                var actor=Field<MedicineCabinetMechanism>(view,"activeMedicineCabinet");int good=D.I(view.Model.MedicineCabinetSnapshot(),"target_index"),bad=(good+1)%3,other=(good+2)%3;string resources=Json.Stringify(D.Get(view.Model.State,"resources")),tasks=Json.Stringify(D.Get(view.Model.State,"tasks"));int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;
                Click(view,"bottle_"+bad);Need(actor.HeldIndex==bad,"ordinary click lifts bottle");
                Click(view,"bottle_"+bad);Need(actor.HeldIndex==bad,"second bottle click keeps it held; only an explicit destination puts it down");
                Need(Highlight(actor,"shelf_"+bad)&&!Highlight(actor,"shelf_"+good)&&!Highlight(actor,"tray"),"unread bottle highlights only its free original shelf");
                Click(view,"shelf_"+bad);Need(actor.HeldIndex==-1,"click highlighted shelf returns unread bottle freely");
                Click(view,"bottle_"+good);Need((bool)Call(view,"MedicinePointerMove","bottle_"+good,.5f,false),"held label still rotates by drag");Settle(view);
                Need(D.B(view.Model.MedicineCabinetSnapshot(),"read_"+good)&&Highlight(actor,"tray")&&Highlight(actor,"shelf_"+good),"read valid bottle highlights tray and its shelf");
                Click(view,"tray");Need(actor.HeldIndex==-1&&D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)==good,"ordinary click places read valid bottle on tray");
                Click(view,"bottle_"+good);Click(view,"shelf_"+good);Need(actor.HeldIndex==-1&&D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&!Highlight(actor,"tray")&&!Highlight(actor,"shelf_"+good),"tray bottle can be picked up and returned to shelf; idle destinations do not glow");
                Need(resources==Json.Stringify(D.Get(view.Model.State,"resources"))&&tasks==Json.Stringify(D.Get(view.Model.State,"tasks"))&&minute==D.I(view.Model.State,"minute")&&energy==view.Model.Energy,"click preparation has no medicine, assignment, time or energy costs");
                Debug.Log("MEDICINE_CLICK_REGRESSION_OK: real GraphicRaycaster clicks take, keep held, return unread, rotate label, highlight destinations and freely move tray bottle back to shelf without costs");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
