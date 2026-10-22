#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public static class MedicineMeshySmoke
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException("MEDICINE_MESHY_FAIL: "+message);}
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static MedicineCabinetMechanism Actor(ShelterView view)=>Field<MedicineCabinetMechanism>(view,"activeMedicineCabinet");
        static void Settle(ShelterView view){Actor(view).Apply(view.Model.MedicineCabinetSnapshot(),true);Call(view,"UpdateMedicineCabinet");}
        static MedicineCabinetInput Control(ShelterView view,string part)=>Field<GameObject>(view,"modalUI").GetComponentsInChildren<MedicineCabinetInput>().Single(c=>c.Part==part);
        static PointerEventData Pointer(ShelterView view,string part)
        {
            Physics.SyncTransforms();foreach(var control in Field<GameObject>(view,"modalUI").GetComponentsInChildren<MedicineCabinetInput>())control.UpdateProjection();
            Canvas.ForceUpdateCanvases();view.World.Eye.Render();Canvas.ForceUpdateCanvases();
            var input=Control(view,part);var bounds=input.HitShape.bounds;
            for(int y=0;y<31;y++)for(int x=0;x<31;x++)
            {
                var point=bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-15)*.05f+input.Eye.transform.up*bounds.extents.magnitude*(y-15)*.05f;
                var data=new PointerEventData(EventSystem.current){position=input.Eye.WorldToScreenPoint(point),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject==input.gameObject&&input.IsRaycastLocationValid(data.position,null))return data;
            }
            throw new InvalidOperationException("MEDICINE_MESHY_FAIL: actual UI raycaster cannot reach "+part);
        }
        static void Gesture(ShelterView view,string part,Vector2 drag)
        {
            var pointer=Pointer(view,part);var input=Control(view,part);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);Need(input.PointerActivated,"actual pointer accepts "+part);
            if(drag.sqrMagnitude>0){pointer.position+=drag;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            var actor=Actor(view);var advance=typeof(MedicineCabinetMechanism).GetMethod("AdvancePose",BindingFlags.Instance|BindingFlags.NonPublic);
            for(int frame=0;frame<80;frame++){advance.Invoke(actor,new object[]{.02f});Need(actor.CheckClearances(),"Meshy bottle clears cabinet throughout "+part+" frame "+frame);}
            Need(actor.IsSettled,"animated gesture settles "+part);Call(view,"UpdateMedicineCabinet");
        }
        static void CheckSourceAndStatuses(MedicineCabinetMechanism actor,int restoreTarget)
        {
            var source=Resources.Load<GameObject>("Environment/MeshyInteractive/Bottle");Need(source!=null,"dedicated imported Meshy bottle exists");
            var sourceMeshes=source.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray();
            Need(sourceMeshes.Length>0&&sourceMeshes.All(m=>m!=null&&m.triangles.Length/3>500),"Meshy geometry replaces every old 500-triangle bottle");
            for(int index=0;index<3;index++)
            {
                var bottle=actor.Part("bottle_"+index);var sourceGeometry=bottle.GetComponentsInChildren<MeshFilter>().Where(f=>sourceMeshes.Contains(f.sharedMesh)).ToArray();
                Need(sourceGeometry.Length==sourceMeshes.Length,"shelf "+index+" instantiates the Meshy prefab meshes");
                Need(sourceGeometry.All(f=>f.GetComponent<MeshCollider>()!=null&&f.GetComponent<MeshCollider>().sharedMesh==f.sharedMesh),"source triangle colliders pick actual Meshy surface "+index);
            }
            for(int target=0;target<3;target++)
            {
                actor.SetStockLayout(target);
                for(int index=0;index<3;index++)
                {
                    int status=(index-target+3)%3;var bottle=actor.Part("bottle_"+index);
                    var label=bottle.GetComponentsInChildren<TextMesh>().Single(t=>t.name=="Readable stock label");
                    Need(label.text.StartsWith(status==0?"ГОДЕН":status==1?"ПОВРЕЖДЕНА":"СПИСАНО",StringComparison.Ordinal),"stock tag follows randomized status");
                    Need(bottle.Find("Controlled intact tamper seal")?.gameObject.activeSelf==(status==0),"only usable medicine carries an intact seal");
                    Need(bottle.Find("Controlled broken tamper seal")?.gameObject.activeSelf==(status==1),"damaged medicine carries visibly broken seal");
                    Need(bottle.Find("Controlled withdrawn tamper seal")?.gameObject.activeSelf==(status==2),"withdrawn medicine carries cancellation seal");
                    if(status==1)
                    {
                        var broken=bottle.Find("Controlled broken tamper seal");var upper=broken.Find("Upper torn seal").GetComponent<MeshFilter>().sharedMesh.bounds;var lower=broken.Find("Lower torn seal").GetComponent<MeshFilter>().sharedMesh.bounds;
                        Need(upper.min.y-lower.max.y>.002f,"damaged seal has an actual visible gap between torn pieces");
                    }
                }
            }
            actor.SetStockLayout(restoreTarget);
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                AudioListener.volume=0;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Meshy medicine interaction acceptance");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(EventSystem.current==null)typeof(EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<EventSystem>(),null);
                if(RaycasterManager.GetRaycasters().Count==0)foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>())typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                view.LaunchTesterScenario("latest","medicine_cabinet");var actor=Actor(view);int good=D.I(view.Model.MedicineCabinetSnapshot(),"target_index"),bad=(good+1)%3;
                CheckSourceAndStatuses(actor,good);
                string resources=Json.Stringify(D.Get(view.Model.State,"resources")),tasks=Json.Stringify(D.Get(view.Model.State,"tasks"));int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;
                Gesture(view,"latch",Vector2.up*(Screen.height*.18f));Gesture(view,"door",Vector2.left*(Screen.height*.35f));
                Gesture(view,"bottle_"+bad,Vector2.zero);Need(actor.HeldIndex==bad,"Meshy damaged bottle lifts");Gesture(view,"shelf_"+bad,Vector2.zero);Need(actor.HeldIndex==-1,"unread damaged bottle returns");
                Gesture(view,"bottle_"+good,Vector2.zero);Gesture(view,"bottle_"+good,Vector2.right*(Screen.height*.18f));
                Need(D.B(view.Model.MedicineCabinetSnapshot(),"read_"+good),"actual half-turn reveals readable stock tag");
                Gesture(view,"tray",Vector2.zero);Need(D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)==good&&actor.HeldIndex==-1,"read usable Meshy bottle reaches tray");
                var saved=D.Clone(view.Model.MedicineCabinetSnapshot());
                string saveDirectory=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","editor-smoke-profiles","meshy-medicine-"+Guid.NewGuid().ToString("N"))),savePath=Path.Combine(saveDirectory,"medicine.save.json");
                Need(view.Model.SaveGame(savePath),"actual save stores Meshy inspection state");var restored=new GameModel(view.Model.Content,saveDirectory);Need(restored.LoadGame(savePath),"actual save reloads Meshy inspection state");
                Need(Json.Stringify(saved)==Json.Stringify(restored.MedicineCabinetSnapshot()),"save/load preserves stock layout, read flags, selected bottle and rotations");
                Call(view,"OpenMedicineCabinet");Settle(view);actor=Actor(view);
                Need(D.I(saved,"selected",-1)==D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)&&Mathf.Abs((float)D.F(saved,"angle_"+good)-actor.BottleAngle(good))<.001f,"reopened view restores selection and rotation from persisted model state");
                Gesture(view,"bottle_"+good,Vector2.zero);Gesture(view,"shelf_"+good,Vector2.zero);Need(actor.HeldIndex==-1&&D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)==-1,"tray bottle picks up and returns to shelf");
                Need(resources==Json.Stringify(D.Get(view.Model.State,"resources"))&&tasks==Json.Stringify(D.Get(view.Model.State,"tasks"))&&minute==D.I(view.Model.State,"minute")&&energy==view.Model.Energy,"inspection preserves resources, assignments, time and energy");
                Debug.Log("MEDICINE_MESHY_SMOKE_OK: Meshy source/colliders, randomized tags and seals, real muted gestures, animated clearances, rotation, tray, return and restored state");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
