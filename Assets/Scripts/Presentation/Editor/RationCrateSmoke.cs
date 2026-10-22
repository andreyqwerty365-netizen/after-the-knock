#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class RationCrateSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void RunUsability()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Ration latch target regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();view.OpenRoom("storage");var job=view.Model.DayJobs().First(j=>D.F(D.Map(D.Get(j,"reward")),"food")>0);Call(view,"OpenSupplyWorkDetail",D.S(job,"id"),"storage");
                var events=root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>();typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(events,null);
                foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.EventSystems.BaseRaycaster>(true))typeof(UnityEngine.EventSystems.BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                var inputs=root.GetComponentsInChildren<RationCrateInput>();var canvas=inputs[0].GetComponentInParent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view.World.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();view.World.Eye.Render();canvas.renderMode=RenderMode.ScreenSpaceOverlay;Canvas.ForceUpdateCanvases();
                foreach(string part in new[]{"latch_left","latch_right"})
                {
                    var input=inputs.Single(i=>i.Part==part);Canvas.ForceUpdateCanvases();Physics.SyncTransforms();foreach(var control in inputs)control.UpdateProjection();Canvas.ForceUpdateCanvases();
                    var bounds=input.HitShape.bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
                    for(int corner=0;corner<8;corner++){Vector2 screen=input.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));min=Vector2.Min(min,screen);max=Vector2.Max(max,screen);}
                    var position=new Vector2(max.x+8,(min.y+max.y)*.5f);var data=new UnityEngine.EventSystems.PointerEventData(events){position=position,button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();events.RaycastAll(data,hits);
                    Debug.Log("RATION_LATCH_TARGET: "+part+" bounds="+min+".."+max+" point="+position+" first="+(hits.Count==0?"none":hits[0].gameObject.name));
                    Need(hits.Count>0&&hits[0].gameObject==input.gameObject,"Latch "+part+" accepts first press 8 screen pixels outside narrow visible metal via actual EventSystem");
                    UnityEngine.EventSystems.ExecuteEvents.Execute(input.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);Need(input.PointerActivated,"Comfortable latch target activates on first press");UnityEngine.EventSystems.ExecuteEvents.Execute(input.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);Need(D.F(view.Model.RationCrateSnapshot(),part)>.999,"Click opens intended latch without drag");
                }
                Need(!(bool)Call(view,"RationPointerPlace",0,"stock",false),"Larger latch targets do not expose packages through the closed lid");
                Debug.Log("RATION_CRATE_USABILITY_OK: comfortable physical latch targets, actual first-click toggle, hidden contents stay blocked");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Frame(ShelterView view,string name)
        {
            var target=new RenderTexture(1920,1080,24);target.Create();var old=view.World.Eye.targetTexture;var previous=RenderTexture.active;Texture2D pixels=null;
            try{view.World.Eye.targetTexture=target;view.World.Eye.Render();RenderTexture.active=target;pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();string dir=System.IO.Path.GetFullPath("tests/artifacts/ration-crate-editor");System.IO.Directory.CreateDirectory(dir);System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),pixels.EncodeToPNG());}
            finally{view.World.Eye.targetTexture=old;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);}
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Ration crate acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();
                view.OpenRoom("storage");var job=view.Model.DayJobs().First(j=>D.F(D.Map(D.Get(j,"reward")),"food")>0);Call(view,"OpenSupplyWorkDetail",D.S(job,"id"),"storage");
                var field=typeof(ShelterView).GetField("activeRationCrate",BindingFlags.Instance|BindingFlags.NonPublic);var actor=field?.GetValue(view) as Component;
                Need(actor!=null,"Food job opens a physical crate with movable lid and sortable packages instead of a text-only action");
                Need(!view.RoomOverlayActive,"Physical workbench is visible when opened from the real storage room");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                Need(!(bool)Call(view,"RationPointerMove","lid",1f)&&!(bool)Call(view,"RationPointerPlace",0,"stock",false),"closed lid blocks opening and hidden packages");Frame(view,"01_closed");
                Need((bool)Call(view,"RationPointerMove","latch_left",1f),"actual left latch opens");Need(!(bool)Call(view,"RationPointerMove","lid",1f),"second latch is required");
                Need((bool)Call(view,"RationPointerMove","latch_right",1f)&&(bool)Call(view,"RationPointerMove","lid",1f),"actual right latch and lid slide");
                Need(((RationCrateMechanism)actor).CheckClearances(),"open lid clears body, packages are supported and separated");Frame(view,"02_open");
                foreach(var input in root.GetComponentsInChildren<RationCrateInput>().Where(i=>i.Part.StartsWith("latch_")))Need(input.DragDirection()==Vector2.up,"Latch opening uses an upward mouse drag");
                Need((bool)Call(view,"RationPointerPlace",1,"reject",false),"any package may be first and use the separate tray");
                string before=Json.Stringify(view.Model.RationCrateSnapshot());Need((bool)Call(view,"RationPointerPlace",0,"reject",false)&&before==Json.Stringify(view.Model.RationCrateSnapshot()),"full separate tray returns package without mutation");
                Need((bool)Call(view,"RationPointerPlace",2,"stock",false)&&(bool)Call(view,"RationPointerPlace",0,"stock",false),"remaining packages reach freely chosen trays in arbitrary order");
                Need(((RationCrateMechanism)actor).CheckClearances(),"placed packages remain separated and rest on tray floors");Frame(view,"03_sorted");
                Need((bool)Call(view,"RationPointerMove","lid",-1f)&&(bool)Call(view,"RationPointerMove","latch_left",-1f)&&(bool)Call(view,"RationPointerMove","latch_right",-1f)&&D.B(view.Model.RationCrateSnapshot(),"ready"),"physical lid and both latches close to ready state");
                var repeat=D.Clone(view.Model.RationCrateSnapshot());repeat["repeat"]=true;((RationCrateMechanism)actor).Apply(repeat,true);Need(((RationCrateMechanism)actor).AnimationRate>1.6f,"saved repeat flag accelerates animations without changing sorted geometry");
                Call(view,"CloseModal");Need(view.RoomOverlayActive,"Closing physical work returns to actual storage room");Debug.Log("RATION_CRATE_SMOKE_OK: real latches, lid, packages, occlusion, wrong-bin return, supported trays and closed ready state");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
