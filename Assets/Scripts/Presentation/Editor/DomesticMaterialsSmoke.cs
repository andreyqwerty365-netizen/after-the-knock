#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class DomesticMaterialsSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("DOMESTIC_MATERIALS_FAIL: "+message);}
        static Material Finish(Renderer renderer)=>renderer.sharedMaterial;
        public static void Run()
        {
            try
            {
                SurfaceTextureImport.ConfigureAll();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Domestic material acceptance");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),_=>{},_=>{});
                var corridor=world.transform.Find("Reference architecture");
                Need(Finish(corridor.Find("Shell plaster").GetComponent<Renderer>()).mainTexture==Resources.Load<Texture2D>("Art/Corridor/Plaster/Diffuse"),"corridor uses the requested aged plaster");
                Need(Finish(corridor.Find("Floorboards").GetComponent<Renderer>()).mainTexture==Resources.Load<Texture2D>("Art/Corridor/Floor/Diffuse"),"corridor floor uses 4K timber");
                var timber=Finish(corridor.Find("Wainscot timber").GetComponent<Renderer>());
                Need(timber==Finish(corridor.Find("Ceiling beams").GetComponent<Renderer>()),"lower panels match the ceiling's natural wood");
                Need(world.GetComponentsInChildren<Renderer>().Where(r=>r.transform.IsChildOf(world.transform.Find("Door hinge: kitchen"))).Any(r=>r.sharedMaterials.Contains(timber)),"carved room doors share the ceiling timber");
                foreach(string room in new[]{"bedroom","infirmary","kitchen"})
                {
                    var model=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Environment/Rooms/"+room),root.transform);
                    RoomSurfaceStyle.Install(model,room);
                    var walls=model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.Replace('_',' ').StartsWith("Room sidewall")||r.name.Replace('_',' ').StartsWith("Back wall with real aperture")||r.name.Replace('_',' ')=="Kitchen left wall"||r.name.Replace('_',' ')=="Kitchen plaster back"||r.name.Replace('_',' ')=="Kitchen side with real aperture").ToArray();
                    Need(walls.Length>=2,"room wall meshes present "+room);
                    Need(walls.All(r=>Finish(r).name.Contains(room=="bedroom"?"wallpaper":"paint")),"room-specific residential wall finish "+room);
                    Need(!walls.Any(r=>Finish(r).name=="Poly Haven / tile"||Finish(r).name=="Poly Haven / plaster"),"no ceramic or stained masonry residential walls "+room);
                    var floors=model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.Replace('_',' ').ToLowerInvariant().StartsWith("floor ")).ToArray();
                    Need(floors.Length>0&&floors.All(r=>Finish(r).name.Contains("woodfloor")),"warm timber flooring "+room);
                    var ceiling=model.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.Replace('_',' ')==(room=="bedroom"?"Bedroom plaster ceiling":room=="kitchen"?"Kitchen lime ceiling":"Infirmary white ceiling"));
                    Need(Finish(ceiling).name.Contains(room=="kitchen"?"wood":"paint"),"appropriate room ceiling "+room);
                    UnityEngine.Object.DestroyImmediate(model);
                }
                foreach(string key in new[]{"paint","woodfloor","joinery"})
                {
                    var material=ShelterSurfaceMaterials.Create(key,Color.white);
                    Need(material.mainTexture.width>=2048,"2k Poly Haven quality "+key);
                    Need(material.GetTexture("_BumpMap")!=null&&material.GetTexture("_RoughnessMap")!=null,"real normal and roughness maps "+key);
                    UnityEngine.Object.DestroyImmediate(material);
                }
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("DOMESTIC_MATERIALS_SMOKE_OK: reference plaster, matching natural timber doors/panels/beams, domestic rooms and PBR maps");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
