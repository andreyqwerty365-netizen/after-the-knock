#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class BasementSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Basement acceptance");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                Need(world.Points.ContainsKey("generator")&&world.Points["generator"].transform.position.y<-1.8f,"generator must be physically downstairs");
                var cellar=world.transform.Find("Walkable basement");Need(cellar!=null,"continuous walkable basement");
                ValidateAppearance(world,cellar);
                Need(cellar.GetComponentsInChildren<Light>(true).Length==1,"one light bulb in basement");
                Need(world.Points.ContainsKey("basement_switch")&&world.Points.ContainsKey("pump"),"switch and pump use real physical interactions");
                Need(cellar.Find("Screamer reserve")!=null,"empty future screamer reserve");
                Physics.SyncTransforms();
                var entrance=new Vector3(3.25f,-1.08f,9.65f);var cabinet=cellar.Find("Corner cabinet");Need(cabinet!=null,"cabinet visible from threshold");
                Need(!Physics.Linecast(entrance,cabinet.position+Vector3.up*.2f,out var front)||front.collider.transform.IsChildOf(cabinet),"cabinet visible from threshold");
                Need(Physics.Linecast(entrance,cellar.Find("Screamer reserve").position,out var hidden)&&hidden.collider.transform.IsChildOf(cabinet),"cabinet conceals reserve from threshold");
                world.Lighting.SetTime(1320,"clear");typeof(CorridorLighting).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(world.Lighting,null);
                var light=cellar.GetComponentInChildren<Light>();Need(light.enabled&&light.intensity>.1f,"corridor night lighting must preserve cellar bulb");
                world.SetInputEnabled(true);world.PlacePlayer(new Vector3(0,.06f,2.4f),0);
                float tinyStart=world.Controller.transform.position.z;
                for(int tiny=0;tiny<200;tiny++)world.MovePlayer(Vector2.up,.0001f);
                Need(world.Controller.transform.position.z-tinyStart>.045f,"small frame steps must retain movement: minMove="+world.Controller.minMoveDistance);
                world.PlacePlayer(new Vector3(0,.06f,2.4f),0);
                Walk(world,new Vector3(0,0,3.88f));Walk(world,new Vector3(3.25f,0,3.88f));Walk(world,new Vector3(3.25f,0,10.0f));
                Need(Mathf.Abs(world.Controller.transform.position.y-BasementWorld.Floor)<.13f,"real controller descends to cellar floor");
                Walk(world,new Vector3(3.25f,0,3.88f));Walk(world,new Vector3(0,0,3.88f));Walk(world,new Vector3(0,0,2.4f));
                Need(world.Controller.transform.position.y>-.12f,"stairs allow walking back upstairs");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("BASEMENT_SMOKE_OK: relocated generator, single bulb, physical controls and occluded reserve");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("BASEMENT_FAIL: "+message);}
        public static void ValidateAppearance(CorridorWorld world,Transform cellar)
        {
            Physics.SyncTransforms();
            foreach(string name in new[]{"Turn outer wall","Turn front wall","Turn east wall","Turn ceiling"})
            {
                var renderer=cellar.Find(name).GetComponent<Renderer>();
                Need(renderer.bounds.min.z>=3.19f-.0001f,name+" must remain behind corridor plaster rear face");
            }
            Need(cellar.Find("Turn front wall").GetComponent<Renderer>().bounds.min.x>=.9f-.0001f,"full stair opening must remain clear");
            var landing=cellar.Find("Turn landing").GetComponent<Renderer>().bounds;
            Need(Mathf.Abs(landing.min.z-3.10f)<.0001f&&Mathf.Abs(landing.max.y)<.0001f,"level floor slab must meet hallway without overlapping top faces");
            Need(!Physics.Raycast(new Vector3(0,1.2f,2.5f),Vector3.forward,1.3f),"walkable opening must stay clear at player torso height");
            foreach(float x in new[]{-1.0f,1.0f})
            {
                Need(Physics.Raycast(new Vector3(x,1.6f,2.4f),Vector3.forward,out var seam,.9f),"hall rear plaster must cover seam");
                Need(!seam.collider.transform.IsChildOf(cellar),"basement concrete must not appear in front of hall rear plaster");
            }
            var material=cellar.Find("Turn outer wall").GetComponent<Renderer>().sharedMaterial;
            Need(material.name.Contains("concrete_wall_009"),"new cast concrete must be used on actual stair walls");
            foreach(string map in new[]{"Diffuse","nor_gl","Rough","AO"})
            {
                var texture=Resources.Load<Texture2D>(BasementConcreteMaterials.ResourcePath+map);
                Need(texture!=null&&texture.width==4096&&texture.height==4096,"original 4K cast concrete map: "+map);
                var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                Need(importer!=null&&importer.maxTextureSize==4096&&importer.anisoLevel==16,"close-view texture import: "+map);
                Need(importer.sRGBTexture==(map=="Diffuse"),"correct PBR color space: "+map);
                Need((importer.textureType==TextureImporterType.NormalMap)==(map=="nor_gl"),"correct PBR normal import: "+map);
            }
            Debug.Log("BASEMENT_APPEARANCE_OK: unobstructed stair opening, separated corridor seam and original 4K cast concrete");
        }
        static void Walk(CorridorWorld world,Vector3 destination)
        {
            for(int i=0;i<360;i++)
            {
                var delta=destination-world.Controller.transform.position;delta.y=0;if(delta.magnitude<.08f)return;
                world.MovePlayer(new Vector2(delta.x,delta.z).normalized,.02f);Physics.SyncTransforms();
            }
            throw new InvalidOperationException("BASEMENT_FAIL: blocked walking route "+destination+" actual "+world.Controller.transform.position);
        }
        public static void RunCamera()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Camera acceptance");var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                Need(world.Eye.GetComponents<MonoBehaviour>().Any(c=>c.GetType().Name=="HorrorCameraEffect"),"walking camera has depth darkness, soft blur and lens effect");
                Need(Resources.Load<Shader>("Shaders/HorrorCamera")!=null,"camera shader must ship in Resources");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("CAMERA_MOOD_SMOKE_OK: lens and depth effect present");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
