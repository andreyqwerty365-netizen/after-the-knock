#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterTheKnock
{
    /// <summary>Imports the prepared Meshy geometry and its original PBR maps without changing authored pivots.</summary>
    public static class MeshyInteractiveV2AssetImport
    {
        const string ManifestPath="Assets/MeshyInteractiveSourceV2/manifest.json";
        const string Root="Assets/Resources/Environment/MeshyInteractiveV2";
        [Serializable] sealed class Manifest { public string format=null; public AssetEntry[] assets=null; }
        [Serializable] sealed class AssetEntry
        {
            public string id=null,baseColor=null,normal=null,metallicSmoothness=null;
            public string insetBaseColor=null,insetNormal=null,insetMetallicSmoothness=null;
            public int targetTriangles=0; public NodeEntry[] nodes=null;
        }
        [Serializable] sealed class NodeEntry
        {
            public string name=null,parent=null,mesh=null;
            public float[] position=null;
            public int triangles=0;
        }
        static void Need(bool value,string message){if(!value)throw new InvalidDataException("MESHY_INTERACTIVE_V2_IMPORT_FAIL: "+message);}
        public static void Build()
        {
            Need(File.Exists(ManifestPath),"manifest missing: "+ManifestPath);
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            Need(manifest?.assets!=null,"manifest assets missing");
            Need(manifest.format=="MY01","manifest must declare the MY01 binary format");
            var expected=new HashSet<string>(new[]{"PrayerBook","Thermometer","MedicineCabinet"},StringComparer.Ordinal);
            Need(manifest.assets.Length==expected.Count&&manifest.assets.All(a=>a!=null&&expected.Remove(a.id))&&expected.Count==0,"manifest must contain PrayerBook, Thermometer and MedicineCabinet exactly once");
            Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(var asset in manifest.assets)Import(asset);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("MESHY_INTERACTIVE_V2_ASSET_IMPORT_OK");
        }
        static void Import(AssetEntry asset)
        {
            Need(asset.nodes!=null&&asset.nodes.Length>0,asset.id+" has no nodes");
            Directory.CreateDirectory(Root+"/Meshes/"+asset.id);AssetDatabase.Refresh();
            var material=PbrMaterial(asset);
            var insetMaterial=asset.id=="PrayerBook"?PbrMaterial(new AssetEntry{id="PrayerBookInset",baseColor=asset.insetBaseColor,normal=asset.insetNormal,metallicSmoothness=asset.insetMetallicSmoothness}):null;
            var root=new GameObject(asset.id);
            try
            {
                var nodes=new Dictionary<string,Transform>(StringComparer.Ordinal);
                var entries=new Dictionary<string,NodeEntry>(StringComparer.Ordinal);
                foreach(var entry in asset.nodes)
                {
                    Need(entry!=null&&!string.IsNullOrWhiteSpace(entry.name)&&entry.name.IndexOfAny(Path.GetInvalidFileNameChars())<0,asset.id+" has an invalid node name");
                    Need(!nodes.ContainsKey(entry.name),asset.id+" has duplicate node "+entry.name);
                    Need(entry.position!=null&&entry.position.Length==3&&entry.position.All(Finite),entry.name+" position must have three finite coordinates");
                    var node=new GameObject(entry.name).transform;node.SetParent(root.transform,false);
                    nodes.Add(entry.name,node);entries.Add(entry.name,entry);
                }
                foreach(var entry in asset.nodes)
                {
                    var ancestry=new HashSet<string>(StringComparer.Ordinal){entry.name};string parent=entry.parent;
                    while(!string.IsNullOrEmpty(parent))
                    {
                        Need(entries.ContainsKey(parent),entry.name+" has unknown parent "+parent);
                        Need(ancestry.Add(parent),entry.name+" has cyclic ancestry");parent=entries[parent].parent;
                    }
                    var node=nodes[entry.name];node.SetParent(string.IsNullOrEmpty(entry.parent)?root.transform:nodes[entry.parent],false);
                    node.localPosition=new Vector3(entry.position[0],entry.position[1],entry.position[2]);node.localRotation=Quaternion.identity;node.localScale=Vector3.one;
                    if(string.IsNullOrEmpty(entry.mesh)){Need(entry.triangles==0,entry.name+" declares triangles without a mesh");continue;}
                    var mesh=ReadMesh(asset.id,entry);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=entry.name=="CoverLeather_Inset"?insetMaterial:material;
                    var collider=node.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=false;
                }
                var bounds=LocalBounds(root.transform,root.transform);
                Need(bounds.size.x>0&&bounds.size.y>0&&bounds.size.z>0,asset.id+" has empty visual bounds");
                ValidateParts(asset.id,root.transform,nodes);
                int expectedTriangles=asset.nodes.Sum(n=>n.triangles),actualTriangles=root.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                Need(expectedTriangles==actualTriangles&&actualTriangles>0,asset.id+" manifest triangle count differs from imported geometry");
                int budget=asset.id=="PrayerBook"?16000:asset.id=="Thermometer"?6000:24000;
                Need(asset.targetTriangles==budget&&actualTriangles<=budget,asset.id+" exceeds its approved triangle budget");
                var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"/"+asset.id+".prefab");Need(saved!=null,asset.id+" prefab could not be saved");
                Need(saved.transform.localPosition==Vector3.zero&&saved.transform.localRotation==Quaternion.identity&&saved.transform.localScale==Vector3.one,asset.id+" prefab root must remain identity/unit");
                Need(saved.GetComponent<Collider>()==null,asset.id+" root must not add a replacement collider");
                Debug.Log("MESHY_INTERACTIVE_V2_ASSET_OK id="+asset.id+" nodes="+asset.nodes.Length+" triangles="+actualTriangles+" bounds="+bounds.ToString("F6"));
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static Mesh ReadMesh(string id,NodeEntry entry)
        {
            string source=AssetPath(entry.mesh);Need(File.Exists(source),"mesh binary missing: "+source);
            Vector3[] positions,normals;Vector2[] uv;int[] indices;
            using(var stream=File.OpenRead(source))using(var reader=new BinaryReader(stream))
            {
                Need(stream.Length>=12,"truncated mesh header: "+source);
                Need(reader.ReadByte()=='M'&&reader.ReadByte()=='Y'&&reader.ReadByte()=='0'&&reader.ReadByte()=='1',"unknown mesh binary version: "+source);
                int vertexCount=reader.ReadInt32(),indexCount=reader.ReadInt32();
                Need(vertexCount>0&&indexCount>0&&indexCount%3==0,"invalid mesh counts: "+source);
                Need((long)indexCount/3==entry.triangles,"manifest triangle count differs from MY01 header: "+source);
                Need(stream.Length==12L+32L*vertexCount+4L*indexCount,"mesh binary length differs from MY01 counts: "+source);
                positions=new Vector3[vertexCount];normals=new Vector3[vertexCount];uv=new Vector2[vertexCount];
                for(int vertex=0;vertex<vertexCount;vertex++)
                {
                    positions[vertex]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[vertex]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[vertex]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                    Need(Finite(positions[vertex])&&Finite(normals[vertex])&&Finite(uv[vertex].x)&&Finite(uv[vertex].y),"nonfinite vertex in "+source);
                    Need(normals[vertex].sqrMagnitude>.0001f,"empty source normal in "+source);
                }
                indices=new int[indexCount];
                for(int index=0;index<indexCount;index++){indices[index]=reader.ReadInt32();Need(indices[index]>=0&&indices[index]<vertexCount,"out-of-range vertex index in "+source);}
            }
            string target=Root+"/Meshes/"+id+"/"+entry.name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(target);bool create=mesh==null;
            if(create)mesh=new Mesh();else mesh.Clear();
            mesh.name=id+" / "+entry.name;mesh.indexFormat=positions.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.vertices=positions;mesh.normals=normals;mesh.uv=uv;mesh.SetIndices(indices,MeshTopology.Triangles,0,false);mesh.RecalculateBounds();mesh.RecalculateTangents();
            Need(mesh.isReadable&&mesh.vertexCount==positions.Length&&mesh.triangles.Length==indices.Length,"mesh upload changed geometry/readability: "+source);
            Need(Finite(mesh.bounds.min)&&Finite(mesh.bounds.max),"invalid mesh bounds: "+source);
            if(create)AssetDatabase.CreateAsset(mesh,target);else EditorUtility.SetDirty(mesh);
            return mesh;
        }
        static Material PbrMaterial(AssetEntry asset)
        {
            var albedo=Texture(asset.baseColor,false,true);var normal=Texture(asset.normal,true,false);var metallic=Texture(asset.metallicSmoothness,false,false);
            var shader=Shader.Find("Standard");Need(shader!=null,"Standard shader unavailable");
            string path=Root+"/Materials/"+asset.id+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
            material.name="Meshy "+asset.id+" PBR";material.color=Color.white;
            material.SetTexture("_MainTex",albedo);material.SetTexture("_BumpMap",normal);material.SetTexture("_MetallicGlossMap",metallic);
            material.SetFloat("_BumpScale",1);material.SetFloat("_Metallic",1);material.SetFloat("_Glossiness",1);material.SetFloat("_GlossMapScale",1);material.SetFloat("_SmoothnessTextureChannel",0);
            material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICGLOSSMAP");material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");EditorUtility.SetDirty(material);return material;
        }
        static Texture2D Texture(string source,bool normal,bool srgb)
        {
            source=AssetPath(source);Need(File.Exists(source),"PBR map missing: "+source);AssetDatabase.ImportAsset(source,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(source) as TextureImporter;Need(importer!=null,"PBR map is not an importable texture: "+source);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.convertToNormalmap=false;
            importer.sRGBTexture=srgb;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;
            importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(source);Need(texture!=null&&texture.width==2048&&texture.height==2048,"PBR map must import at 2048x2048: "+source);return texture;
        }
        static string AssetPath(string path)
        {
            Need(!string.IsNullOrWhiteSpace(path),"source asset path missing");path=path.Replace('\\','/');
            string full=Path.GetFullPath(path),assets=Path.GetFullPath("Assets")+Path.DirectorySeparatorChar;
            Need(full.StartsWith(assets,StringComparison.OrdinalIgnoreCase),"source must be inside project Assets: "+path);
            string sourceRoot=Path.GetFullPath("Assets/MeshyInteractiveSourceV2")+Path.DirectorySeparatorChar;
            Need(full.StartsWith(sourceRoot,StringComparison.OrdinalIgnoreCase),"source must belong to the dedicated Meshy v2 package: "+path);
            return "Assets/"+full.Substring(assets.Length).Replace('\\','/');
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static bool Finite(Vector3 value)=>Finite(value.x)&&Finite(value.y)&&Finite(value.z);
        static void ValidateParts(string id,Transform root,Dictionary<string,Transform> nodes)
        {
            Transform Part(string name){Need(nodes.ContainsKey(name),id+" needs named part "+name);return nodes[name];}
            void Pivot(string name,Transform parent,Vector3 position)
            {
                var node=Part(name);Need(node.parent==parent&&Vector3.Distance(node.localPosition,position)<.001f,id+" has incorrect parent/pivot for "+name+": "+node.localPosition.ToString("F6"));
                Need(node.localRotation==Quaternion.identity&&node.localScale==Vector3.one,name+" must have baked identity rotation and unit scale");
            }
            if(id=="PrayerBook")
            {
                foreach(var name in new[]{"BackCover_Spine","FrontCover_Hinge","PaperBlock","LeftPage","RightPage","TurningLeaf","CoverCross_Upright","CoverCross_Bar","CoverLeather_Inset"})Part(name);
                Pivot("FrontCover_Hinge",root,new Vector3(0,.017f,0));Pivot("LeftPage",root,new Vector3(-.092f,.018f,0));
                Pivot("RightPage",root,new Vector3(0,.021f,0));Pivot("TurningLeaf",root,new Vector3(0,.028f,0));
                Need(Part("CoverCross_Upright").parent==Part("FrontCover_Hinge")&&Part("CoverCross_Bar").parent==Part("FrontCover_Hinge"),"both brass cross pieces must follow the native front cover");
                Need(Part("CoverLeather_Inset").parent==Part("FrontCover_Hinge"),"the closed textured leather inset must follow the native front cover");
                Need(LocalBounds(root,Part("CoverCross_Bar")).center.z<LocalBounds(root,Part("CoverCross_Upright")).center.z,"cross must have its longer arm towards the lower book edge");
                var native=LocalBounds(root,Part("BackCover_Spine"));native.Encapsulate(LocalBounds(root,Part("FrontCover_Hinge")));native.Encapsulate(LocalBounds(root,Part("PaperBlock")));
                Need(Mathf.Abs(native.size.x-.20f)<.002f&&Mathf.Abs(native.size.y-.045f)<.002f&&Mathf.Abs(native.size.z-.27f)<.002f,"PrayerBook native closed binding must measure .20 x .045 x .27m: "+native.ToString("F6"));
            }
            else if(id=="Thermometer")
            {
                foreach(var name in new[]{"ThermometerBody","GlassCapillary","TemperatureColumn","ThermometerBulb","GlassBulb"})Part(name);
                var body=LocalBounds(root,Part("ThermometerBody"));
                Need(Mathf.Abs(body.size.y-.43f)<.002f&&Mathf.Abs(body.min.y)<.001f&&Mathf.Abs(body.size.x-.12f)<.002f,"Thermometer body must be .43m tall, .12m wide, with base at zero: "+body.ToString("F6"));
                Pivot("TemperatureColumn",root,new Vector3(0,.067f,.0327f));Pivot("GlassCapillary",root,new Vector3(0,.226f,.0327f));
                var column=Part("TemperatureColumn").GetComponent<MeshFilter>().sharedMesh.bounds;
                Need(Mathf.Abs(column.min.y)<.001f&&Mathf.Abs(column.size.y-.30f)<.002f,"temperature column geometry must rise .30m from its own zero pivot");
            }
            else
            {
                var body=Part("CabinetBody_Shelves");var door=Part("DoorFrame_LeftHinge");
                Pivot("CabinetBody_Shelves",root,Vector3.zero);Pivot("DoorFrame_LeftHinge",root,new Vector3(-.458f,.15f,-.165f));
                Pivot("GlassPane",door,new Vector3(.455f,.42f,0));Pivot("Latch_Slide",door,new Vector3(.876f,.39f,-.029f));
                var cabinet=LocalBounds(root,body);
                Need(Mathf.Abs(cabinet.size.y-1)<.005f&&Mathf.Abs(cabinet.min.y)<.002f&&Mathf.Abs(cabinet.size.x-.885f)<.005f,"Cabinet body must keep its metre-high, .885m-wide support footprint: "+cabinet.ToString("F6"));
            }
        }
        static Bounds LocalBounds(Transform root,Transform branch)
        {
            bool first=true;var bounds=new Bounds();
            foreach(var filter in branch.GetComponentsInChildren<MeshFilter>())
            {
                var local=filter.sharedMesh.bounds;
                for(int corner=0;corner<8;corner++)
                {
                    var point=root.InverseTransformPoint(filter.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1))));
                    if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
                }
            }
            Need(!first,"node has no visual geometry: "+branch.name);return bounds;
        }
    }
}
#endif

