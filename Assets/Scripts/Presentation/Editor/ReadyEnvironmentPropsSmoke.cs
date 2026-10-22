#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    public static class ReadyEnvironmentPropsSmoke
    {
        public static void Check()
        {
            var manifest=D.Map(Json.Parse(File.ReadAllText("docs/READY_ENVIRONMENT_MODELS.json")));
            foreach(var item in D.List(D.Get(manifest,"assets")))
            {
                string id=D.S(D.Map(item),"id");
                var prefab=Resources.Load<GameObject>("Environment/ReadyEnvironment/"+id);
                Need(prefab!=null,"ready-made prefab: "+id);
                Need(prefab.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.sharedMesh!=null&&m.sharedMesh.vertexCount>500),"original detailed mesh: "+id);
                foreach(var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    foreach(var material in renderer.sharedMaterials)
                    {
                        Need(material!=null,"original PBR material: "+id);
                        var diffuse=material.mainTexture;
                        if(diffuse==null)continue; // Generator's clear glass is a separate material.
                        Need(diffuse.width==4096&&diffuse.height==4096,"original 4K diffuse: "+id);
                        Need(material.GetTexture("_BumpMap")!=null&&material.GetTexture("_MetallicGlossMap")!=null,"complete PBR channels: "+id);
                    }
            }
            var root=new GameObject("Ready model integration acceptance");
            try
            {
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                ValidateInstalled(world);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            var materialProbe=new GameObject("Runtime clone lifecycle acceptance");
            var unchangedSource=Resources.Load<GameObject>("Environment/ArtecWaterPump/WaterPump").GetComponentInChildren<Renderer>().sharedMaterial;
            var ownedMaterial=materialProbe.AddComponent<ReadyPropMaterialOwner>().PaintedSteel(unchangedSource);
            UnityEngine.Object.DestroyImmediate(materialProbe);
            Need(ownedMaterial==null&&unchangedSource!=null,"owned material released while imported source remains alive");
            Debug.Log("READY_ENVIRONMENT_PROPS_OK: licensed models, preserved generator controls, previous cabinet and hatch, workshop table and steel Artec pump");
        }

        public static void ValidateInstalled(CorridorWorld world)
        {
            var journal=world.transform.Find("Ready corridor journal/Ready model: binder_notebook");
            Need(journal!=null,"ready-made open journal replaces console block");
            var journalPoint=world.Points["journal"];
            Need(journalPoint!=null&&journalPoint.GetComponent<Collider>()!=null,"original journal interaction preserved");
            Need(!journalPoint.GetComponent<Renderer>().enabled,"primitive journal hidden");
            Need(ReadyEnvironmentProps.InstallCorridor(world)==0,"journal installation is idempotent");
            var cellar=world.Basement.transform;
            var engine=cellar.Find("Cellar generator");
            Need(world.Points["generator"].transform==engine&&world.Points["generator"].Id=="generator","whole generator is the canonical interaction target");
            Need(world.Points["generator"].GetComponent<Collider>()!=null&&world.Points["generator"].GetComponent<Collider>().enabled,"visible generator exposes its complete interaction bounds");
            Need(engine.Find("Ready model: portable_generator")!=null,"downloaded generator replaces visible housing");
            foreach(string name in new[]{"Diesel housing","Fuel tank","Generator gauge"})
                Need(!engine.Find(name).GetComponent<Renderer>().enabled,"placeholder hidden: "+name);
            Need(engine.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled),"original generator hit collider preserved");
            GeneratorMechanism.Install(engine);
            foreach(string name in new[]{"Service panel","Mounting bolt","Manual primer handle","Analog pressure gauge","Isolation lever"})
                Need(engine.Find(name)!=null&&engine.Find(name).gameObject.activeInHierarchy,"actual generator service control preserved: "+name);
            var imported=engine.Find("Ready model: portable_generator");
            var frame=BoundsOf(imported);
            Need(engine.Find("Service panel").GetComponent<Renderer>().bounds.min.z<frame.min.z,"interactive service plate remains in front of imported frame");
            var cabinet=cellar.Find("Corner cabinet");
            Need(cabinet.Find("Ready model: painted_wooden_cabinet")==null,"previous closed cupboard restored");
            Need(cabinet.Find("Cabinet body").GetComponent<Renderer>().enabled,"previous cupboard body visible");
            var entrance=new Vector3(3.25f,-1.08f,9.65f);
            var reserve=cellar.Find("Screamer reserve").position;
            var ray=new Ray(entrance,(reserve-entrance).normalized);
            Need(BoundsOf(cabinet).IntersectRay(ray,out var distance)&&distance<Vector3.Distance(entrance,reserve),"closed cupboard bounds cover reserve sightline");
            Physics.SyncTransforms();
            Need(Physics.Linecast(entrance,reserve,out var hit)&&hit.collider.transform.IsChildOf(cabinet),"same cabinet collision still conceals reserve");
            Need(!cellar.Find("Loose oil can").GetComponent<Renderer>().enabled,"primitive oil block replaced");
            Need(!cellar.Find("Weathered wooden stool").GetComponent<Renderer>().enabled,"primitive stool block replaced");
            var bench=cellar.Find("Damp workbench");
            var table=bench.Find("Ready model: WoodenTable_03");
            Need(table!=null,"original downloaded workshop table replaces assembled blocks");
            Need(!bench.Find("Tool drawer").GetComponent<Renderer>().enabled,"primitive bench drawer hidden");
            Need(Mathf.Abs(BoundsOf(table).max.y-(BasementWorld.Floor+.838f))<.025f,"real table top supports existing downloaded tools");
            Need(cellar.Find("Sealed technical hatch").GetComponent<Renderer>().enabled,"previous rectangular hatch restored");
            Need(cellar.Find("Ready environment replacements/Ready model: CC0 inspection hatch")==null,"circular replacement removed");
            Need(world.Points["basement_hatch"].GetComponent<Collider>().enabled,"technical hatch interaction collision preserved");
            var pump=world.Points["pump"];
            Need(pump.transform==cellar.Find("Old water pump")&&pump.GetComponent<Collider>().enabled,"original pump interaction target and hit collider preserved");
            Need(!pump.GetComponent<Renderer>().enabled,"primitive pump body hidden");
            var pumpArt=pump.transform.Find("Ready model: Artec3D water pump");
            Need(pumpArt!=null,"actual downloaded Artec water pump installed");
            long pumpTriangles=0;
            foreach(var filter in pumpArt.GetComponentsInChildren<MeshFilter>())
                for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)pumpTriangles+=filter.sharedMesh.GetIndexCount(sub)/3;
            Need(pumpTriangles==100000,"original scan optimized to 100k triangles");
            var pumpMetal=pumpArt.GetComponentInChildren<Renderer>().sharedMaterial;
            var sourceMetal=Resources.Load<GameObject>("Environment/ArtecWaterPump/WaterPump").GetComponentInChildren<Renderer>().sharedMaterial;
            Need(pumpMetal!=sourceMetal&&pumpMetal.GetFloat("_Metallic")<=.25f,"previous worn steel preserves diffuse under single bulb");
            Need(pumpMetal.GetFloat("_AlbedoDetailStrength")==1f&&pumpMetal.GetColor("_Color").maxColorComponent<.8f,"previous neutral steel restored without olive paint or gain");
            Need(sourceMetal.GetFloat("_Metallic")>.6f,"original imported pump material remains unchanged");
            Need(pumpArt.GetComponent<ReadyPropMaterialOwner>()==null,"pump borrows the basement-owned steel material without orphan clones");
            foreach(string channel in new[]{"_MainTex","_BumpMap","_RoughnessMap","_OcclusionMap"})
            {
                var texture=pumpMetal.GetTexture(channel);
                Need(texture!=null&&texture.width==4096&&texture.height==4096,"original4K pump metal channel: "+channel);
                var textureImporter=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                Need(textureImporter!=null&&textureImporter.mipmapEnabled&&textureImporter.wrapMode==TextureWrapMode.Repeat,"metal mipmaps/repeating triplanar maps");
                Need(textureImporter.sRGBTexture==(channel=="_MainTex"),"metal channel color space: "+channel);
                if(channel=="_BumpMap")Need(textureImporter.textureType==TextureImporterType.NormalMap,"metal source OpenGL normal imported correctly");
            }
            foreach(string part in new[]{"Pump pressure vessel","Pump feed"})
                Need(cellar.Find(part).GetComponent<Renderer>().sharedMaterial==pumpMetal,"same4K photographed metal on retained part: "+part);
            var pumpBounds=BoundsOf(pumpArt);
            Need(Mathf.Abs(pumpBounds.size.x-.55f)<.005f&&Mathf.Abs(pumpBounds.min.y-(BasementWorld.Floor+.01f))<.005f,"original scan scaled and grounded without moving pump controls");
            Need(pumpBounds.max.x<cellar.Find("Pump pressure vessel").GetComponent<Renderer>().bounds.min.x,"pump housing stays clear of accumulator");
            Need(ReadyEnvironmentProps.InstallBasement(world.Basement)==0,"replacement installation is idempotent");
        }

        static Bounds BoundsOf(Transform model)
        {
            var renderers=model.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
            Need(renderers.Length>0,"replacement visible geometry");
            var result=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))result.Encapsulate(renderer.bounds);return result;
        }
        static void Need(bool ok,string detail){if(!ok)throw new InvalidOperationException("READY_ENVIRONMENT_FAIL: "+detail);}
        public static void Run()
        {
            try{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);Check();EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif

