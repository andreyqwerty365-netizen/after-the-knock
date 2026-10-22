using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock.EditorTools
{
    /// <summary>Import downloaded ready-made FBX geometry. No meshes are procedurally generated.</summary>
    public static class ReadyEnvironmentPropsImport
    {
        const string Destination="Assets/Resources/Environment/ReadyEnvironment";
        public static void Prepare()
        {
            if(!File.Exists("docs/READY_ENVIRONMENT_MODELS.json"))throw new FileNotFoundException("Download the selected CC0 models first.");
            Directory.CreateDirectory(Destination+"/Materials");AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest=D.Map(Json.Parse(File.ReadAllText("docs/READY_ENVIRONMENT_MODELS.json")));int count=0;
            foreach(var raw in D.List(D.Get(manifest,"assets")))
            {
                var asset=D.Map(raw);string id=D.S(asset,"id"),source=D.S(asset,"fbx");
                var materials=new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
                foreach(var entry in D.List(D.Get(asset,"materials")))
                {
                    var spec=D.Map(entry);string name=D.S(spec,"name"),path=Destination+"/Materials/"+Safe(name)+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}else material.shader=Shader.Find("Standard");
                    material.name=name;var color=D.List(D.Get(spec,"base_color"));material.color=new Color((float)Convert.ToDouble(color[0]),(float)Convert.ToDouble(color[1]),(float)Convert.ToDouble(color[2]),(float)Convert.ToDouble(color[3]));
                    material.mainTexture=Texture(D.S(spec,"diffuse"),false,false);
                    var normal=Texture(D.S(spec,"normal"),true,true);material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.7f);Keyword(material,"_NORMALMAP",normal!=null);
                    var packed=Texture(D.S(spec,"metallic_smoothness"),false,true);material.SetTexture("_MetallicGlossMap",packed);material.SetFloat("_Metallic",(float)D.F(spec,"metallic"));material.SetFloat("_Glossiness",1-(float)D.F(spec,"roughness"));material.SetFloat("_GlossMapScale",1);Keyword(material,"_METALLICGLOSSMAP",packed!=null);
                    material.SetTexture("_OcclusionMap",Texture(D.S(spec,"unity_occlusion"),false,true));material.SetFloat("_OcclusionStrength",.7f);
                    material.SetFloat("_Mode",0);material.SetOverrideTag("RenderType","");material.SetInt("_SrcBlend",(int)BlendMode.One);material.SetInt("_DstBlend",(int)BlendMode.Zero);material.SetInt("_ZWrite",1);material.renderQueue=-1;
                    material.DisableKeyword("_ALPHABLEND_ON");material.DisableKeyword("_ALPHAPREMULTIPLY_ON");material.DisableKeyword("_ALPHATEST_ON");
                    string alpha=D.S(spec,"alpha_mode");if(alpha=="BLEND")
                    {
                        // Thin photographed glass remains visible without obscuring the clock dial.
                        var tint=material.color;tint.a=Mathf.Min(tint.a,.22f);material.color=tint;
                        material.SetFloat("_Mode",3);material.SetOverrideTag("RenderType","Transparent");material.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);material.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);material.SetInt("_ZWrite",0);material.EnableKeyword("_ALPHABLEND_ON");material.renderQueue=(int)RenderQueue.Transparent;
                    }
                    else if(alpha=="MASK"){material.SetFloat("_Mode",1);material.SetFloat("_Cutoff",(float)D.F(spec,"alpha_cutoff",.5));material.SetOverrideTag("RenderType","TransparentCutout");material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=(int)RenderQueue.AlphaTest;}
                    EditorUtility.SetDirty(material);materials[name]=material;
                }
                var importer=AssetImporter.GetAtPath(source) as ModelImporter;if(importer==null)throw new Exception("Downloaded FBX was not imported: "+source);
                importer.globalScale=1;importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
                importer.isReadable=false;importer.addCollider=false;importer.SaveAndReimport();
                var imported=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(imported==null)throw new Exception("Missing FBX source geometry: "+id);
                var holder=new GameObject("Poly Haven / "+id);var geometry=UnityEngine.Object.Instantiate(imported,holder.transform);geometry.name="Original downloaded geometry";
                try
                {
                    // The matching, untouched glTF is authoritative about visible mesh nodes. The
                    // radio FBX contains an extra cable authoring curve with no normals/material;
                    // its glTF node has no mesh. Keep the actual photographed cable and drop only
                    // the editor guide's renderer/filter from the prefab instance.
                    var reference=D.Map(Json.Parse(File.ReadAllText(D.S(asset,"gltf"))));
                    var guideNodes=new HashSet<string>(StringComparer.Ordinal);
                    foreach(var rawNode in D.List(D.Get(reference,"nodes")))
                    {
                        var node=D.Map(rawNode);if(!node.ContainsKey("mesh"))guideNodes.Add(D.S(node,"name"));
                    }
                    foreach(var renderer in geometry.GetComponentsInChildren<Renderer>())
                        if(guideNodes.Contains(renderer.name))
                        {
                            string guideName=renderer.name;var filter=renderer.GetComponent<MeshFilter>();
                            UnityEngine.Object.DestroyImmediate(renderer);if(filter!=null)UnityEngine.Object.DestroyImmediate(filter);
                            Debug.Log("READY_ENVIRONMENT_SOURCE_GUIDE_EXCLUDED: "+id+"/"+guideName+" has no visible mesh in the original glTF");
                        }
                    foreach(var renderer in geometry.GetComponentsInChildren<Renderer>())
                    {
                        var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)
                        {
                            string name=slots[i]==null?"":slots[i].name.Replace(" (Instance)","");Material replacement;
                            if(!materials.TryGetValue(name,out replacement))throw new Exception("Unmapped original material "+id+"/"+renderer.name+"/"+name);
                            slots[i]=replacement;
                        }
                        renderer.sharedMaterials=slots;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
                    }
                    Bounds bounds=BoundsOf(geometry);float current=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));var dims=D.List(D.Get(asset,"dimensions_mm"));
                    float meters=(float)dims.Max(v=>Convert.ToDouble(v))*.001f;if(current<=0||meters<=0)throw new Exception("Invalid real model bounds: "+id);
                    geometry.transform.localScale*=meters/current;bounds=BoundsOf(geometry);geometry.transform.localPosition+=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z);
                    PrefabUtility.SaveAsPrefabAsset(holder,Destination+"/"+id+".prefab");count++;
                }
                finally{UnityEngine.Object.DestroyImmediate(holder);}
                Debug.Log("READY_ENVIRONMENT_IMPORTED: "+id+" existing FBX geometry / real 4K PBR");
            }
            File.WriteAllText(Destination+"/LICENSE.txt","Original ready-made models from Poly Haven, CC0 1.0 Universal. License: https://polyhaven.com/license. Authors, source downloads and checksums: docs/READY_ENVIRONMENT_MODELS.json. No geometry was modelled or generated for these replacements.");
            File.WriteAllText(Destination+"/provenance.json",Json.Stringify(manifest));AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);AssetDatabase.SaveAssets();
            Debug.Log("READY_ENVIRONMENT_MODEL_IMPORT_OK: "+count+" original CC0 models imported with 4096px PBR textures");
        }
        static Bounds BoundsOf(GameObject root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("No rendered geometry: "+root.name);
            var result=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))result.Encapsulate(renderer.bounds);return result;
        }
        static string Safe(string value)=>new string(value.Select(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'?c:'_').ToArray());
        static void Keyword(Material material,string key,bool enabled){if(enabled)material.EnableKeyword(key);else material.DisableKeyword(key);}
        static Texture2D Texture(string path,bool normal,bool linear)
        {
            if(path=="")return null;var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new Exception("Missing prepared 4K image: "+path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!linear;
            importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.mipmapEnabled=true;importer.anisoLevel=4;importer.isReadable=false;importer.wrapMode=TextureWrapMode.Repeat;
            if(!normal)importer.alphaSource=path.EndsWith("_metallic_smoothness.png",StringComparison.OrdinalIgnoreCase)?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Run(){try{Prepare();ArtecWaterPumpImport.Prepare();ReadyEnvironmentPropsSmoke.Check();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}

