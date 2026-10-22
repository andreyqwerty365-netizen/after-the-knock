using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterTheKnock.EditorTools
{
    public static class CandleholderImport
    {
        const string Destination="Assets/Resources/Environment/Candleholders";
        public static void Prepare()
        {
            Directory.CreateDirectory(Destination+"/Materials");Directory.CreateDirectory(Destination+"/Meshes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest=D.Map(Json.Parse(File.ReadAllText("docs/POLYHAVEN_CANDLEHOLDERS.json")));
            foreach(var raw in D.List(D.Get(manifest,"assets")))
            {
                var asset=D.Map(raw);string id=D.S(asset,"id"),path=D.S(asset,"fbx");
                var materials=new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
                foreach(var item in D.List(D.Get(asset,"materials")))
                {
                    var spec=D.Map(item);string name=D.S(spec,"name"),materialPath=Destination+"/Materials/"+name+".mat";
                    bool flame=name.Contains("flame");var shader=flame?Resources.Load<Shader>("Shaders/CandleFlame"):Shader.Find("Standard");
                    var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}else material.shader=shader;
                    material.name=name;material.color=Color.white;material.mainTexture=Texture(D.S(spec,"diffuse"),false,false,flame);
                    if(flame)
                    {material.SetColor("_EmissionColor",new Color(1.75f,1.68f,1.42f));material.SetFloat("_Sway",.0018f);material.renderQueue=3000;}
                    else
                    {
                        material.SetTexture("_BumpMap",Texture(D.S(spec,"normal"),true,true,false));material.EnableKeyword("_NORMALMAP");material.SetFloat("_BumpScale",.7f);
                        material.SetTexture("_MetallicGlossMap",Texture(D.S(spec,"metallic_smoothness"),false,true,true));material.EnableKeyword("_METALLICGLOSSMAP");material.SetFloat("_GlossMapScale",1);
                        material.SetTexture("_OcclusionMap",Texture(D.S(spec,"unity_occlusion"),false,true,false));material.SetFloat("_OcclusionStrength",.65f);
                        if(!string.IsNullOrEmpty(D.S(spec,"emission_mask")))
                        {material.SetTexture("_EmissionMap",Texture(D.S(spec,"emission_mask"),false,false,false));material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);}
                        if(D.S(spec,"alpha_mode")=="BLEND")
                        {
                            material.color=new Color(.82f,.88f,.83f,.18f);material.SetFloat("_Mode",3);material.SetOverrideTag("RenderType","Transparent");
                            material.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);material.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);material.SetInt("_ZWrite",0);
                            material.EnableKeyword("_ALPHABLEND_ON");material.renderQueue=3000;
                        }
                    }
                    materials[name]=material;EditorUtility.SetDirty(material);
                }
                var importer=AssetImporter.GetAtPath(path) as ModelImporter;if(importer==null)throw new Exception("Missing real model: "+path);
                importer.globalScale=1;importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;importer.isReadable=true;importer.addCollider=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;importer.SaveAndReimport();
                var source=new GameObject(id);
                var imported=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),source.transform);
                try
                {
                    foreach(var renderer in source.GetComponentsInChildren<Renderer>())
                    {
                        var slots=renderer.sharedMaterials;
                        for(int i=0;i<slots.Length;i++){string name=slots[i].name.Replace(" (Instance)","");if(!materials.TryGetValue(name,out var replacement))throw new Exception("Unmapped source material: "+id+"/"+name);slots[i]=replacement;}
                        renderer.sharedMaterials=slots;renderer.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    var bounds=BoundsOf(source);float longest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                    imported.transform.localScale*=(float)D.List(D.Get(asset,"dimensions_mm")).Max(v=>Convert.ToDouble(v))*.001f/longest;
                    if(id=="brass_candleholders")
                    {
                        for(int n=1;n<=3;n++)
                        {
                            string nodeName="brass_candleholder_0"+n;var node=source.GetComponentsInChildren<Transform>().Single(t=>t.name==nodeName);
                            var holder=new GameObject(nodeName);var geometry=UnityEngine.Object.Instantiate(node.gameObject,holder.transform);
                            geometry.transform.localPosition=Vector3.zero;geometry.transform.localRotation=node.rotation;geometry.transform.localScale=node.lossyScale;
                            Normalize(holder,false,false);PrefabUtility.SaveAsPrefabAsset(holder,Destination+"/Holder0"+n+".prefab");UnityEngine.Object.DestroyImmediate(holder);
                            if(n==2)CreateCandleInsert(node);
                        }
                    }
                    else if(id=="industrial_wall_sconce")
                    {
                        // Remove only the original bulb submesh; insert unchanged candle source geometry.
                        foreach(var renderer in source.GetComponentsInChildren<MeshRenderer>())
                        {
                            var filter=renderer.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;var slots=renderer.sharedMaterials;
                            for(int i=0;i<slots.Length;i++)if(slots[i].name.Contains("bulb"))
                            {var copy=UnityEngine.Object.Instantiate(mesh);copy.SetTriangles(new int[0],i);filter.sharedMesh=SaveMesh(copy,"Sconce_without_bulb");}
                        }
                        Normalize(source,false,true);
                        // The selected electric lamp has an opaque downward-facing bell. Turn
                        // its original geometry into an upward-facing candle cup so the real
                        // wax and fire sit above the rim rather than disappear inside the shade.
                        imported.transform.localRotation=Quaternion.Euler(0,0,180)*imported.transform.localRotation;
                        Normalize(source,false,true);source.name="Industrial wall candle sconce / original Poly Haven geometry";
                        var candle=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Destination+"/CandleInsert.prefab"),source.transform);
                        candle.transform.localPosition=new Vector3(0,.195f,.19f);candle.transform.localScale=Vector3.one*1.1f;
                        var flame=candle.GetComponentsInChildren<Renderer>().Single(r=>r.sharedMaterials.All(m=>m.name.Contains("flame")));
                        var wick=new GameObject("Wick light anchor");wick.transform.SetParent(source.transform,false);
                        wick.transform.position=flame.bounds.center+Vector3.forward*.025f;
                        var rim=new GameObject("Original cup rim");rim.transform.SetParent(source.transform,false);rim.transform.localPosition=new Vector3(0,.2733f,.19f);
                        if(flame.bounds.min.y<=rim.transform.position.y+.005f)throw new Exception("Original flame is obscured by the converted sconce cup");
                        Debug.Log("SCONCE_FLAME_CLEARANCE: flame="+flame.bounds+" cup_rim_y="+rim.transform.localPosition.y+" source="+wick.transform.localPosition);
                        PrefabUtility.SaveAsPrefabAsset(source,Destination+"/WallSconce.prefab");
                    }
                    else
                    {Normalize(source,true,false);source.name="Generator crystal chandelier / Chandelier_03";PrefabUtility.SaveAsPrefabAsset(source,Destination+"/Chandelier.prefab");}
                }
                finally{UnityEngine.Object.DestroyImmediate(source);}
            }
            File.Copy("Assets/PolyHavenCandleholders/LICENSE.txt",Destination+"/LICENSE.txt",true);
            File.WriteAllText(Destination+"/provenance.json",Json.Stringify(manifest));AssetDatabase.SaveAssets();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("CANDLEHOLDER_IMPORT_OK: original 4K brass holders, industrial candle sconces and generator chandelier");
        }
        static void CreateCandleInsert(Transform node)
        {
            var holder=new GameObject("Original center wax candle and flame");
            try
            {
                foreach(var renderer in node.GetComponentsInChildren<MeshRenderer>())
                {
                    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var slots=renderer.sharedMaterials;
                    for(int s=0;s<slots.Length;s++)
                    {
                        if(!slots[s].name.EndsWith("_candles",StringComparison.Ordinal)&&!slots[s].name.Contains("flame"))continue;
                        var vertices=mesh.vertices;var original=mesh.GetTriangles(s);var selected=new List<int>();
                        for(int i=0;i<original.Length;i+=3)
                            if(Enumerable.Range(0,3).All(k=>Mathf.Abs(node.InverseTransformPoint(renderer.transform.TransformPoint(vertices[original[i+k]])).x*node.lossyScale.x)<.035f))
                                selected.AddRange(new[]{original[i],original[i+1],original[i+2]});
                        if(selected.Count==0)continue;
                        var unique=selected.Distinct().ToArray();var map=unique.Select((v,i)=>new{v,i}).ToDictionary(a=>a.v,a=>a.i);
                        var copy=new Mesh{name="Original source central candle / "+s};copy.vertices=unique.Select(v=>vertices[v]).ToArray();
                        if(mesh.normals.Length==vertices.Length)copy.normals=unique.Select(v=>mesh.normals[v]).ToArray();
                        if(mesh.uv.Length==vertices.Length)copy.uv=unique.Select(v=>mesh.uv[v]).ToArray();
                        if(mesh.tangents.Length==vertices.Length)copy.tangents=unique.Select(v=>mesh.tangents[v]).ToArray();
                        copy.triangles=selected.Select(i=>map[i]).ToArray();copy.RecalculateBounds();copy=SaveMesh(copy,"Candle_insert_"+s);
                        var piece=new GameObject(slots[s].name);piece.transform.SetParent(holder.transform,false);piece.transform.localScale=renderer.transform.lossyScale;piece.transform.localRotation=renderer.transform.rotation;
                        piece.AddComponent<MeshFilter>().sharedMesh=copy;var target=piece.AddComponent<MeshRenderer>();target.sharedMaterial=slots[s];target.shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
                Normalize(holder,false,false);PrefabUtility.SaveAsPrefabAsset(holder,Destination+"/CandleInsert.prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(holder);}
        }
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Destination+"/Meshes/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Bounds BoundsOf(GameObject root)
        {var renderers=root.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("Empty imported geometry");var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;}
        static void Normalize(GameObject root,bool ceiling,bool wall)
        {var b=BoundsOf(root);var move=new Vector3(-b.center.x,ceiling?-b.max.y:-b.min.y,wall?-b.min.z:-b.center.z);foreach(Transform child in root.transform)child.position+=move;}
        static Texture2D Texture(string path,bool normal,bool linear,bool alpha)
        {
            if(string.IsNullOrEmpty(path))return null;var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new Exception("Missing original 4K map: "+path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!linear;importer.maxTextureSize=4096;
            importer.alphaSource=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;importer.alphaIsTransparency=alpha&&!linear;
            importer.mipmapEnabled=true;importer.anisoLevel=4;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Run(){try{Prepare();Check();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        public static void Check()
        {
            foreach(string key in new[]{"Holder01","Holder02","Holder03","CandleInsert","WallSconce","Chandelier"})
            {
                var prefab=Resources.Load<GameObject>("Environment/Candleholders/"+key);if(prefab==null||prefab.GetComponentsInChildren<MeshFilter>().Length==0)throw new Exception("Missing real fixture: "+key);
                foreach(var renderer in prefab.GetComponentsInChildren<Renderer>())foreach(var material in renderer.sharedMaterials)
                {
                    if(material==null||material.mainTexture==null)throw new Exception("Missing source surface: "+key);
                    var texture=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(material.mainTexture)) as TextureImporter;
                    if(texture==null||texture.maxTextureSize!=4096)throw new Exception("Missing 4K texture import cap: "+key);
                }
            }
            if(ShaderUtil.ShaderHasError(Resources.Load<Shader>("Shaders/CandleFlame")))throw new Exception("Flame shader compilation failed");
            var sconceProbe=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Environment/Candleholders/WallSconce"));
            try
            {
                var flame=sconceProbe.GetComponentsInChildren<Renderer>().Single(r=>r.sharedMaterials.All(m=>m.name.Contains("flame")));
                var rim=sconceProbe.transform.Find("Original cup rim");var wick=sconceProbe.transform.Find("Wick light anchor");
                if(rim==null||wick==null||flame.bounds.min.y<=rim.position.y+.005f)throw new Exception("Reserve flame must be visibly above the original opaque metal cup");
                if(Vector3.Distance(wick.position,flame.bounds.center)>.04f)throw new Exception("Real reserve light must be adjacent to its visible fire");
            }
            finally{UnityEngine.Object.DestroyImmediate(sconceProbe);}
            var root=new GameObject("Selected fixture acceptance");
            try
            {
                var world=CorridorWorld.Build(root.transform,null,_=>{},_=>{});
                var powered=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).ToArray();
                var reserves=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle pool")||l.name.StartsWith("Candle / stair approach")).ToArray();
                if(powered.Length!=3||reserves.Length!=6)throw new Exception("Physical ceiling/wall fixtures missing");
                world.Lighting.SetThreatPulse(0);world.Lighting.SetAtmosphere(0,0);
                var steady=reserves.ToDictionary(l=>l,l=>l.intensity);
                world.Lighting.SetThreatPulse(1);
                if(reserves.Any(l=>l.intensity>=steady[l]*.9f))throw new Exception("Every reserve flame's real light must animate with the atmosphere, including the stair approach");
                if(reserves.Where(l=>l.name.StartsWith("Candle / stair approach")).Any(l=>l.range>4.5f))throw new Exception("Stair flame light must retain its local authored range");
                foreach(int minute in new[]{720,1380})
                {
                    world.Lighting.SetTime(minute,"acid_rain");world.Lighting.SetAtmosphere(0,1);world.Lighting.SetThreatPulse(1);
                    if(powered.Any(l=>l.enabled||l.intensity>.001f)||reserves.Any(l=>!l.enabled||l.intensity<.25f))throw new Exception("Reserve flame must survive generator loss; chandeliers must switch off");
                    world.Lighting.SetAtmosphere(1,0);
                    if(powered.Any(l=>!l.enabled||l.intensity<2f)||reserves.Any(l=>!l.enabled))throw new Exception("Generator restoration must light ceiling fixtures without extinguishing wax candles");
                }
                foreach(var glow in world.GetComponentsInChildren<GeneratorFixtureGlow>())
                {
                    if(!glow.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Any(m=>m.GetTexture("_EmissionMap")!=null))throw new Exception("No real bulb emission mask assigned");
                    glow.SetPower(0);
                    if(glow.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Any(m=>m.GetColor("_EmissionColor").maxColorComponent>.001f))throw new Exception("Fixture glow remains on without generator");
                }
                if(world.GetComponentsInChildren<CandleFlameMotion>().Length<6)throw new Exception("Natural flame animation not installed on every wall fixture");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("CANDLEHOLDER_SMOKE_OK: six real 4K prefabs, animated alpha flames, three powered ceiling fixtures and six power-independent wall candles");
        }
    }
}
