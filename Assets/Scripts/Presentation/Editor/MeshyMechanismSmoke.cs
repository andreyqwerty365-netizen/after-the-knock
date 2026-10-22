#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class MeshyMechanismSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("MESHY_MECHANISM_FAIL: "+message);}
        static Transform Node(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name==name);
        static void DiagnoseBolt(DoorBoltStage bolt,string part)
        {
            var pivot=bolt.ScreenPoint(part);var ray=bolt.PointerRay(pivot);
            Debug.Log("MESHY_BOLT_DIAGNOSTIC "+part+" pivot="+bolt.Part(part).localPosition+" screen="+pivot+" collider="+bolt.Shape(part).bounds);
            foreach(var shape in bolt.Bar.parent.GetComponentsInChildren<Collider>())if(shape.Raycast(ray,out var hit,4))Debug.Log("MESHY_BOLT_PIVOT_HIT "+shape.name+" distance="+hit.distance);
            var b=bolt.Shape(part).bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){var p=bolt.ScreenPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            int count=0;Vector2 nearest=Vector2.zero;float distance=float.MaxValue;
            for(int y=0;y<=24;y++)for(int x=0;x<=24;x++){var point=new Vector2(Mathf.Lerp(min.x,max.x,x/24f),Mathf.Lerp(min.y,max.y,y/24f));if(!bolt.Hit(part,point))continue;count++;if((point-pivot).sqrMagnitude<distance){nearest=point;distance=(point-pivot).sqrMagnitude;}}
            Debug.Log("MESHY_BOLT_VISIBLE_SAMPLES "+part+" count="+count+" nearest="+nearest+" pivotOffset="+(nearest-pivot));
            bolt.Render();var rt=bolt.Eye.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();System.IO.File.WriteAllBytes(".runtime/meshy-bolt-diagnostic.png",pixels.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);
        }
        static void Imported(Transform root)
        {
            var filters=root.GetComponentsInChildren<MeshFilter>();Need(filters.Length>0,"Meshy meshes installed");
            foreach(var filter in filters)
            {
                Need(filter.sharedMesh!=null&&filter.sharedMesh.isReadable,"CPU readable Meshy mesh: "+filter.name);
                Need(AssetDatabase.GetAssetPath(filter.sharedMesh).Contains("MeshyInteractive"),"rendered mesh is the imported Meshy asset: "+filter.name);
                var shape=filter.GetComponent<MeshCollider>();Need(shape!=null&&shape.sharedMesh==filter.sharedMesh,"mesh collider matches visible Meshy surface: "+filter.name);
                foreach(var material in filter.GetComponent<Renderer>().sharedMaterials)
                {
                    Need(material!=null&&material.shader.name=="Standard","Meshy Standard PBR material");
                    foreach(string slot in new[]{"_MainTex","_BumpMap","_MetallicGlossMap"})
                    {var texture=material.GetTexture(slot);Need(texture!=null&&texture.width==2048&&texture.height==2048,"Meshy 2K PBR map "+slot);}
                }
            }
        }
        public static void Run()
        {
            GameObject canvas=null,cellar=null;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                canvas=new GameObject("Meshy bolt acceptance",typeof(RectTransform),typeof(Canvas));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var image=new GameObject("Surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();image.transform.SetParent(canvas.transform,false);image.rectTransform.sizeDelta=new Vector2(1000,650);Canvas.ForceUpdateCanvases();
                var state=new Dictionary<string,object>{{"position",1d},{"catch_up",false}};var bolt=canvas.AddComponent<DoorBoltStage>();bolt.Configure(image,()=>state);
                var bar=Node(bolt.Bar,"Bar_Slide");var keeper=Node(bolt.Catch,"Catch_Lift");
                Need(bar!=null&&keeper!=null,"actual Meshy Bar_Slide and Catch_Lift replace procedural bolt");
                Imported(bar);Imported(keeper);
                var mounts=Node(bolt.Bar.parent,"Static_Mounts_Guides_Receiver");var fixedCatch=Node(bolt.Bar.parent,"Static_CatchKeeper");Need(mounts!=null&&fixedCatch!=null,"both source static bolt groups retained");Imported(mounts);Imported(fixedCatch);
                Vector3 fixedPosition=mounts.position,fixedKeeper=fixedCatch.position,barClosed=bolt.Bar.position,catchDown=bolt.Catch.position;
                foreach(string part in new[]{"bar","catch"}){bool hit=bolt.Hit(part,bolt.ScreenPoint(part));if(!hit)DiagnoseBolt(bolt,part);Need(hit,"closed Meshy bolt accepts real ray on "+part);}
                state["catch_up"]=true;bolt.Refresh();Need(Vector3.Distance(bolt.Bar.position,barClosed)<.0001f&&Mathf.Abs(Vector3.Distance(bolt.Catch.position,catchDown)-.18f)<.001f,"catch lifts independently by .18m");
                foreach(float value in new[]{1f,.75f,.5f,.25f,0f})
                {
                    state["position"]=(double)value;bolt.Refresh();Need(Mathf.Abs(Vector3.Distance(bolt.Bar.position,barClosed)-.55f*(1-value))<.001f,"complete .55m bar travel at "+value);
                    foreach(string part in new[]{"bar","catch"}){bool hit=bolt.Hit(part,bolt.ScreenPoint(part));if(!hit)DiagnoseBolt(bolt,part);Need(hit,"physical Meshy ray picks "+part+" at "+value);}
                    Need(Vector3.Distance(mounts.position,fixedPosition)<.0001f&&Vector3.Distance(fixedCatch.position,fixedKeeper)<.0001f,"static Meshy mounts remain fixed");
                    foreach(var renderer in bolt.Bar.GetComponentsInChildren<Renderer>().Concat(bolt.Catch.GetComponentsInChildren<Renderer>()))
                        for(int i=0;i<8;i++){var b=renderer.bounds;var p=bolt.Eye.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));Need(p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1,"moving Meshy bolt fits close-up");}
                }
                state["catch_up"]=false;bolt.Refresh();Need(Vector3.Distance(bolt.Catch.position,catchDown)<.0001f,"catch returns to original closed pose");
                foreach(string part in new[]{"bar","catch"})Need(bolt.Hit(part,bolt.ScreenPoint(part)),"open bolt with lowered catch accepts real ray on "+part);
                cellar=new GameObject("Meshy cistern acceptance");var cistern=CisternMechanism.Install(cellar.AddComponent<BasementWorld>());
                var tank=Node(cistern.transform,"Tank");Need(tank!=null&&cistern.Lid.name=="Lid","Meshy Tank and Lid replace procedural metal");Imported(tank);Imported(cistern.Lid);
                Need(Vector3.Distance(cistern.Lid.localPosition,new Vector3(0,.672f,-.27f))<.001f,"lid preserves authored hinge pivot");
                Vector3 water=cistern.Water.position,tankPosition=tank.position;var waterShape=CisternMechanism.ControlShape(cistern.Water);var lidShape=CisternMechanism.ControlShape(cistern.Lid);
                Need(waterShape is MeshCollider&&lidShape is MeshCollider,"controls retain actual CPU readable mesh geometry");
                var rootShape=cistern.GetComponent<MeshCollider>();
                Need(rootShape!=null&&rootShape.sharedMesh!=null&&rootShape.sharedMesh.isReadable,"root retains readable tank bounds collider for corridor targeting");
                Need(rootShape.sharedMesh.triangles.Length==tank.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length),"root collider contains only stationary Tank geometry, excluding Lid and Water");
                Need(cistern.Surfaces.OfType<MeshCollider>().All(s=>s.sharedMesh!=null&&s.sharedMesh.isReadable),"all cistern mesh surfaces readable");
                Need(Mathf.Abs(cistern.Water.GetComponent<Renderer>().bounds.size.x-.448f)<.001f&&Mathf.Abs(cistern.Water.localPosition.y-.58f)<.001f,"existing water diameter and level retained");
                var eye=new GameObject("Cistern acceptance eye").AddComponent<Camera>();eye.transform.SetParent(cellar.transform,false);eye.transform.position=cistern.transform.TransformPoint(new Vector3(0,1.48f,1.30f));eye.transform.LookAt(cistern.transform.TransformPoint(new Vector3(0,.64f,0)));eye.fieldOfView=52;
                foreach(float value in new[]{0f,.25f,.5f,.75f,1f,.5f,0f})
                {
                    cistern.PreviewLid(value);Physics.SyncTransforms();Need(Quaternion.Angle(cistern.Lid.localRotation,Quaternion.Euler(-105*value,0,0))<.01f,"full hinge path at "+value);
                    Need(Vector3.Distance(cistern.Water.position,water)<.0001f&&Vector3.Distance(tank.position,tankPosition)<.0001f,"lid never moves tank or water");
                    var p=PhysicalPointerHit.ScreenBounds(eye,cistern.Lid,lidShape).center;
                    Need(PhysicalPointerHit.Accept(eye,cistern.Lid,lidShape,cistern.Surfaces,p),"lid remains physically pickable along hinge path "+value);
                    p=eye.WorldToScreenPoint(cistern.Water.position);
                    bool visible=PhysicalPointerHit.Accept(eye,cistern.Water,waterShape,cistern.Surfaces,p);
                    if(value==0)Need(!visible,"closed Meshy lid occludes water");if(value==1)
                    {
                        Need(visible,"open Meshy lid exposes real water rays");
                        var openingRay=new Ray(cistern.transform.TransformPoint(new Vector3(0,1f,0)),-cistern.transform.up);
                        Need(!rootShape.Raycast(openingRay,out var phantomLid,.405f),"open tank root collider has no phantom closed lid across the opening");
                    }
                }
                Need(cistern.InspectionLight!=null&&!cistern.InspectionLight.enabled,"inspection light remains available and initially disabled");
                Debug.Log("MESHY_MECHANISM_SMOKE_OK: imported 2K PBR bolt/cistern, independent complete bar/catch/hinge travel, fixed mounts/water, real rays and water occlusion");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(canvas!=null)UnityEngine.Object.DestroyImmediate(canvas);if(cellar!=null)UnityEngine.Object.DestroyImmediate(cellar);}
        }
    }
}
#endif
