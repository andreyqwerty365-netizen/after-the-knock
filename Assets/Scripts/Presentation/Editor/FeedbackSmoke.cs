#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class FeedbackSmoke
    {
        static void Need(bool value,string message){if(!value)throw new Exception("FEEDBACK_FAIL: "+message);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                foreach(var name in new[]{"HorrorCamera","RoomMirror","WindowSurface"})
                    Need(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("Shaders/"+name)),name+" shader compiles");
                var root=new GameObject("Feedback acceptance");
                var raw=new GameObject("Room display",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();raw.transform.SetParent(root.transform,false);
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),System.IO.Path.Combine(Application.dataPath,"../.runtime/feedback-smoke"));model.NewGame();
                model.State["minute"]=1320;model.State["generator"]=0;D.Map(D.Get(model.State,"resources"))["fuel"]=0;
                var stage=RoomStage.Create(root.transform,"bedroom",raw);stage.SetState(model.State);
                Need(stage.GetComponentsInChildren<Light>().Any(l=>l.name.Contains("candle")&&l.intensity>.15f),"bedroom must retain visible candle light without a generator");
                var room=stage.transform.Find("Furnished interior");
                foreach(string id in new[]{"bedroom","kitchen","infirmary","storage"})
                {
                    var original=Resources.Load<GameObject>("Environment/Rooms/"+id);
                    var native=original.GetComponentsInChildren<Renderer>().Where(r=>r.name.Replace('_',' ').StartsWith("Room sidewall")||r.name.Replace('_',' ').StartsWith("Back wall with real aperture")||r.name.Replace('_',' ').StartsWith("FLOOR ")||r.name.Replace('_',' ')=="Kitchen left wall"||r.name.Replace('_',' ')=="Kitchen plaster back").ToArray();
                    var candidate=id=="bedroom"?stage:RoomStage.Create(root.transform,id,raw);
                    var actual=candidate.transform.Find("Furnished interior").GetComponentsInChildren<Renderer>(true);
                    Need(native.Length>0,"authored architectural surfaces exist: "+id);
                    foreach(var renderer in native)
                    {
                        var match=actual.First(r=>r.name==renderer.name);
                        Need(match.gameObject.activeInHierarchy&&match.sharedMaterials.SequenceEqual(renderer.sharedMaterials),"original wall and floor finishes retained: "+id+" / "+renderer.name);
                    }
                    if(id!="bedroom")UnityEngine.Object.DestroyImmediate(candidate.gameObject);
                }
                var lamp=room.GetComponentsInChildren<Renderer>().Where(r=>r.name.Replace('_',' ').StartsWith("Bedroom ribbed bedside lamp")).ToArray();
                var cabinet=room.GetComponentsInChildren<Renderer>().Where(r=>r.name.Replace('_',' ').StartsWith("Bedroom communal carved cabinet")).ToArray();
                Need(lamp.Length>0&&cabinet.Length>0,"authored lamp and cabinet remain");
                var a=lamp[0].bounds;foreach(var r in lamp.Skip(1))a.Encapsulate(r.bounds);
                var b=cabinet[0].bounds;foreach(var r in cabinet.Skip(1))b.Encapsulate(r.bounds);
                Need(Mathf.Abs(a.center.x-b.center.x)<.15f&&Mathf.Abs(a.min.y-b.max.y)<.04f,"lamp rests on the cabinet top");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",20),null,null);
                var face=world.transform.Find("Зеркало surface").GetComponent<Renderer>();
                Need(face.sharedMaterial.shader.name=="AfterTheKnock/RoomMirror","hall mirror uses a live reflection shader");
                Need(world.GetComponents<PlanarRoomMirror>().Length==1,"hall owns its reflection camera");
                Need(world.transform.Find("Карта вылазки surface").GetComponent<Renderer>().sharedMaterial.mainTextureScale.x<0,"wall map orientation matches the expanded map");
                Debug.Log("FEEDBACK_SMOKE_OK: emergency candles, supported lamp, live hall mirror and map orientation");
                UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
