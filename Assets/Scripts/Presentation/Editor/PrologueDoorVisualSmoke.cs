#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public static class PrologueDoorVisualSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                BasementConcreteTextureImport.Prepare();BunkerDoorImport.EnsureImported();
                var root=new GameObject("Vault visual acceptance",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                var surface=new GameObject("Surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();surface.transform.SetParent(root.transform,false);
                surface.rectTransform.anchorMin=Vector2.zero;surface.rectTransform.anchorMax=Vector2.one;surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;
                Canvas.ForceUpdateCanvases();
                var flags=new Dictionary<string,object>();var stage=root.AddComponent<BunkerPrologueStage>();stage.Configure(surface,()=>flags,1);
                foreach(var renderer in stage.Door.Leaf.GetComponentsInChildren<Renderer>())
                    foreach(var material in renderer.sharedMaterials)
                    {
                        Need(!ShaderUtil.ShaderHasError(material.shader),"vault surface shader compiles");
                        if(material.shader.name=="AfterTheKnock/Vault Metal")
                        {
                            Need(material.GetTexture("_MainTex")==Resources.Load<Texture2D>("Art/PumpMetal/green_metal_rust/Diffuse"),"vault metal retains photographed wear after shader change");
                            Need(material.GetTexture("_RoughnessMap")!=null&&material.GetTexture("_OcclusionMap")!=null,"vault metal retains roughness and occlusion");
                        }
                    }
                Dump(stage.Door.Leaf.parent.Find("Downloaded circular frame"));
                Capture(stage,".runtime/door-visual-closed.png",true);
                var direct=surface.gameObject.AddComponent<PrologueDoorInput>();direct.Configure(surface,stage.Eye,stage.Door,()=>flags,(a,p)=>{if(a=="prologue_open")flags["opening_door_angle"]=Mathf.Clamp((float)D.F(flags,"opening_door_angle")+(float)D.F(p,"delta"),0,65);});
                var events=new GameObject("Door smoke events",typeof(EventSystem));
                try
                {
                    flags["opening_latch_stage"]=1;
                    var point=direct.ScreenBounds(stage.Wheel).center;var pointer=new PointerEventData(events.GetComponent<UnityEngine.EventSystems.EventSystem>()){position=point};
                    direct.OnPointerMove(pointer);
                    foreach(var renderer in stage.Wheel.GetComponentsInChildren<Renderer>())
                    {var properties=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);Need(properties.isEmpty,"wheel hover does not alter the material");}
                    foreach(float angle in new[]{0f,25f,55f,90f,110f})
                    {
                        flags["opening_latch_turn"]=(double)angle;stage.Door.Update(flags,0);
                        Need(direct.TargetAt(direct.ScreenBounds(stage.Wheel).center)==1,"rotating wheel remains grabbable at "+angle);
                        Capture(stage,".runtime/door-visual-wheel-"+angle+".png",true);
                    }
                    flags["opening_latch_stage"]=3;stage.Door.Update(flags,0);
                    Need(stage.Door.Edge.GetComponentsInChildren<Renderer>().Length>=3,"visible mounted pull handle");
                    var handle=direct.ScreenBounds(stage.Door.Edge).center;
                    Need(direct.TargetAt(handle+new Vector2(35,45))==3,"handle accepts a forgiving grab margin");
                    Need(direct.TargetAt(handle+new Vector2(140,140))==-1,"pull target remains local to handle");
                    var pull=new PointerEventData(events.GetComponent<UnityEngine.EventSystems.EventSystem>()){position=handle,button=PointerEventData.InputButton.Left};direct.OnPointerDown(pull);pull.position=handle+Vector2.left*220;direct.OnDrag(pull);direct.OnPointerUp(pull);
                    Need(D.F(flags,"opening_door_angle")>45,"Dragging left opens the door");
                    stage.Door.Update(flags,0);handle=direct.ScreenBounds(stage.Door.Edge).center;pull.position=handle;direct.OnPointerDown(pull);pull.position=handle+Vector2.right*100;direct.OnDrag(pull);direct.OnPointerUp(pull);Need(D.F(flags,"opening_door_angle")<30,"Reverse right drag brings the door back");
                }
                finally{UnityEngine.Object.DestroyImmediate(events);}
                flags["opening_latch_stage"]=3;flags["opening_latch_turn"]=110d;flags["opening_door_angle"]=65d;stage.Door.Update(flags,0);
                if(stage.Pin.gameObject.activeSelf)throw new InvalidOperationException("Extracted pin still floats over the wheel");
                Capture(stage,".runtime/door-visual-open.png");
                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("PROLOGUE_DOOR_VISUAL_OK: readable steel, wheel rotations without hover glow, mounted pull grip and generous target, extracted pin cleared, closed/open rendered");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Capture(BunkerPrologueStage stage,string path,bool checkSteel=false)
        {
            stage.Render();var rt=stage.Eye.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;
            var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());RenderTexture.active=old;
            try
            {
                if(checkSteel)
                {
                    var colors=pixels.GetPixels32();int black=0,total=0;
                    for(int y=rt.height*15/100;y<rt.height*85/100;y++)
                        for(int x=rt.width*15/100;x<rt.width*65/100;x++)
                        {var c=colors[y*rt.width+x];total++;if(Mathf.Max(c.r,Mathf.Max(c.g,c.b))<6)black++;}
                    double fraction=(double)black/total;Debug.Log("VAULT_BLACK_FACE_FRACTION: "+fraction);
                    Need(fraction<.02,"steel faces must not become pure black: "+fraction);
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(pixels);}
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("PROLOGUE_DOOR_VISUAL_FAIL: "+message);}
        static void Dump(Transform frame)
        {
            var text=new StringBuilder();int offset=1;
            foreach(var filter in frame.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;Debug.Log("VAULT_MESH: "+mesh.name+" vertices="+mesh.vertexCount+" triangles="+mesh.triangles.Length/3);
                foreach(var point in mesh.vertices){var p=filter.transform.TransformPoint(point);text.AppendFormat(CultureInfo.InvariantCulture,"v {0:R} {1:R} {2:R}\n",p.x,p.y,p.z);}
                var tris=mesh.triangles;for(int i=0;i<tris.Length;i+=3)text.AppendFormat("f {0} {1} {2}\n",tris[i]+offset,tris[i+1]+offset,tris[i+2]+offset);offset+=mesh.vertexCount;
            }
            File.WriteAllText(".runtime/door-imported-frame.obj",text.ToString());
        }
    }
}
#endif
