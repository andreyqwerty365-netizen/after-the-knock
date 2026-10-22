using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock.EditorTools
{
    public static class PolyHavenModelSmoke
    {
        public static void Check()
        {
            var manifest=D.Map(Json.Parse(File.ReadAllText("docs/POLYHAVEN_MODELS.json")));
            if(D.List(D.Get(manifest,"assets")).Count!=9)throw new Exception("Nine selected real asset packages expected.");
            int renderers=0,vertices=0;var measured=new List<object>();var placements=new List<object>();
            foreach(var item in D.List(D.Get(manifest,"assets")))
            {
                var asset=D.Map(item);string id=D.S(asset,"id");var prefab=Resources.Load<GameObject>("Environment/PolyHaven/"+id);
                if(prefab==null)throw new Exception("Missing real model prefab: "+id);
                // FBX can export authoring curves which the reference glTF deliberately does not render.
                var source=D.Map(Json.Parse(File.ReadAllText(D.S(asset,"gltf"))));
                foreach(var rawNode in D.List(D.Get(source,"nodes")))
                {
                    var node=D.Map(rawNode);if(node.ContainsKey("mesh"))continue;
                    string nodeName=D.S(node,"name");
                    foreach(var transform in prefab.GetComponentsInChildren<Transform>())
                        if(transform.name==nodeName&&transform.GetComponent<Renderer>()!=null)throw new Exception("Non-rendering source guide was imported as visible geometry: "+id+"/"+nodeName);
                }
                var meshes=prefab.GetComponentsInChildren<MeshFilter>();var skins=prefab.GetComponentsInChildren<SkinnedMeshRenderer>();
                if(meshes.Length+skins.Length==0)throw new Exception("Empty imported model: "+id);
                foreach(var mesh in meshes){if(mesh.sharedMesh==null||mesh.sharedMesh.vertexCount<3)throw new Exception("Missing source geometry: "+id);vertices+=mesh.sharedMesh.vertexCount;}
                foreach(var skin in skins)
                {
                    if(skin.sharedMesh==null||skin.sharedMesh.vertexCount<3||skin.bones.Length==0||skin.bones.Any(b=>b==null))throw new Exception("Missing rigged source geometry: "+id+"/"+skin.name);
                    vertices+=skin.sharedMesh.vertexCount;
                }
                foreach(var renderer in prefab.GetComponentsInChildren<Renderer>())
                {
                    renderers++;foreach(var material in renderer.sharedMaterials)
                    {
                        if(material==null||material.shader==null||material.shader.name!="Standard")throw new Exception("Invalid PBR material: "+id);
                        if(material.name=="Default-Material")throw new Exception("Unmapped FBX material escaped validation: "+id);
                        if(!material.name.ToLowerInvariant().Contains("glass")&&material.mainTexture==null)throw new Exception("Missing real diffuse map: "+id);
                        foreach(string property in new[]{"_MainTex","_BumpMap","_MetallicGlossMap","_OcclusionMap"})
                        {
                            var texture=material.GetTexture(property);if(texture==null)continue;
                            var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                            if(importer==null||importer.maxTextureSize!=4096)throw new Exception("4K import cap not preserved: "+id+"/"+property);
                        }
                    }
                }
                var instance=UnityEngine.Object.Instantiate(prefab);try
                {
                    foreach(var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var baked=new Mesh();try
                        {
                            skin.BakeMesh(baked);if(baked.vertexCount<3||baked.bounds.size.sqrMagnitude<1e-12f)throw new Exception("Rigged source does not produce visible geometry: "+id+"/"+skin.name);
                        }
                        finally{UnityEngine.Object.DestroyImmediate(baked);}
                    }
                    var bounds=Measure(instance);float largest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                    var dimensions=D.List(D.Get(asset,"dimensions_mm"));float expected=(float)dimensions.Max(v=>Convert.ToDouble(v))*.001f;
                    if(Mathf.Abs(largest-expected)>Mathf.Max(.005f,expected*.02f)||Mathf.Abs(bounds.min.y)>.005f||Mathf.Abs(bounds.center.x)>.005f||Mathf.Abs(bounds.center.z)>.005f)throw new Exception("Imported physical bounds/anchor mismatch: "+id+" actual="+bounds+" expected longest side="+expected);
                    measured.Add(new Dictionary<string,object>{{"id",id},{"bounds_size_m",Vector(bounds.size)},{"bounds_center_m",Vector(bounds.center)},{"bottom_m",bounds.min.y},{"expected_longest_side_m",expected},{"static_meshes",meshes.Length},{"skinned_meshes",skins.Length},{"vertices",meshes.Sum(m=>m.sharedMesh.vertexCount)+skins.Sum(s=>s.sharedMesh.vertexCount)}});
                    Debug.Log("POLYHAVEN_PHYSICAL_BOUNDS: "+id+" size="+bounds.size.ToString("F4")+" bottom="+bounds.min.y.ToString("F5")+" static="+meshes.Length+" skinned="+skins.Length);
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }
            foreach(string room in new[]{"kitchen","bedroom","infirmary","storage","basement"})
            {
                var parent=new GameObject("PolyHaven placement test / "+room);try
                {
                    int installed=PolyHavenProps.Install(parent.transform,room);if(installed<1)throw new Exception("Room has no real props: "+room);
                    int again=PolyHavenProps.Install(parent.transform,room);if(again!=0)throw new Exception("Repeated installation duplicated props: "+room);
                    foreach(var renderer in parent.GetComponentsInChildren<Renderer>())if(renderer.gameObject.layer!=RoomStage.StageLayer)throw new Exception("Room prop escapes camera layer: "+room);
                    RecordPlacements(parent.transform,room,placements);
                }
                finally{UnityEngine.Object.DestroyImmediate(parent);}
            }
            var walkingParent=new GameObject("PolyHaven furnished walking rooms test");try
            {
                var world=CorridorWorld.Build(walkingParent.transform,null,_=>{},_=>{});
                var radioRoot=world.transform.Find("Poly Haven real props");if(radioRoot==null||radioRoot.childCount!=1)throw new Exception("Real radio missing from furnished corridor");
                var oldRadio=world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Radio cabinet");
                if(oldRadio==null||oldRadio.GetComponent<Collider>()==null||oldRadio.GetComponent<ShelterPoint>()==null)throw new Exception("Radio interaction/collider was lost while replacing its display");
                if(oldRadio.GetComponent<Renderer>()!=null&&oldRadio.GetComponent<Renderer>().enabled)throw new Exception("Legacy radio display overlaps real model");
                RecordPlacements(world.transform,"corridor",placements);RecordPlacements(world.Basement.transform,"walkable_basement",placements);
                if(world.Basement.transform.Find("Poly Haven real props").childCount!=3)throw new Exception("Walkable basement real props incomplete");
                foreach(var renderer in radioRoot.GetComponentsInChildren<Renderer>())if(renderer.gameObject.layer!=0)throw new Exception("Radio escaped the first-person camera layer");
            }
            finally{UnityEngine.Object.DestroyImmediate(walkingParent);}
            File.WriteAllText("docs/POLYHAVEN_IMPORT_VALIDATION.json",Json.Stringify(new Dictionary<string,object>{{"verified_utc",DateTime.UtcNow.ToString("O")},{"assets",measured},{"placements",placements},{"total_renderers",renderers},{"total_vertices",vertices},{"visual_render_and_frame_time_verified",false}}));
            Debug.Log("POLYHAVEN_MODELS_SMOKE_OK: 9 real 4K prefabs; renderers="+renderers+" vertices="+vertices+"; physical bounds, rigs and seven room placements verified");
        }
        static void RecordPlacements(Transform parent,string room,List<object> results)
        {
            var props=parent.Find("Poly Haven real props");if(props==null||props.childCount==0)throw new Exception("No real props installed: "+room);
            foreach(Transform prop in props)
            {
                var bounds=Measure(prop.gameObject);if(prop.GetComponentsInChildren<Collider>().Any(c=>c.enabled))throw new Exception("Small prop added a walking obstacle: "+room+"/"+prop.name);
                results.Add(new Dictionary<string,object>{{"room",room},{"asset",prop.name},{"position_m",Vector(prop.localPosition)},{"bounds_min_m",Vector(bounds.min)},{"bounds_max_m",Vector(bounds.max)}});
                Debug.Log("POLYHAVEN_PLACEMENT_BOUNDS: "+room+"/"+prop.name+" min="+bounds.min.ToString("F3")+" max="+bounds.max.ToString("F3"));
            }
        }
        static Bounds Measure(GameObject target)
        {
            var visible=target.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();if(visible.Length==0)throw new Exception("No visible renderers: "+target.name);
            var bounds=visible[0].bounds;foreach(var renderer in visible.Skip(1))bounds.Encapsulate(renderer.bounds);
            foreach(float value in new[]{bounds.min.x,bounds.min.y,bounds.min.z,bounds.max.x,bounds.max.y,bounds.max.z})if(float.IsNaN(value)||float.IsInfinity(value))throw new Exception("Non-finite model bounds: "+target.name);
            if(bounds.size.x<.0001f||bounds.size.y<.0001f||bounds.size.z<.0001f)throw new Exception("Flat/empty model bounds: "+target.name+" "+bounds);
            return bounds;
        }
        static List<object> Vector(Vector3 v)=>new List<object>{v.x,v.y,v.z};
        public static void Run(){try{Check();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}
