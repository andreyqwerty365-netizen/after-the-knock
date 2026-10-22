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
    public static class MeshyInteractiveAssetImport
    {
        const string ManifestPath="Assets/MeshyInteractiveSource/manifest.json";
        const string Root="Assets/Resources/Environment/MeshyInteractive";
        [Serializable] sealed class Manifest { public AssetEntry[] assets; }
        [Serializable] sealed class AssetEntry
        {
            public string id,baseColor,normal,metallicSmoothness;
            public NodeEntry[] nodes;
        }
        [Serializable] sealed class NodeEntry
        {
            public string name,parent,mesh;
            public float[] position;
            public int triangles;
        }
        [Serializable] sealed class CisternReport { public CisternParts parts; }
        [Serializable] sealed class CisternParts { public CisternPart Tank; }
        [Serializable] sealed class CisternPart { public ReportBounds local_bounds; }
        [Serializable] sealed class ReportBounds { public float[] min,max; }
        static void Need(bool value,string message){if(!value)throw new InvalidDataException("MESHY_INTERACTIVE_IMPORT_FAIL: "+message);}
        public static void Build()
        {
            Need(File.Exists(ManifestPath),"manifest missing: "+ManifestPath);
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            Need(manifest?.assets!=null,"manifest assets missing");
            var expected=new HashSet<string>(new[]{"Bolt","Cistern","Bottle"},StringComparer.Ordinal);
            Need(manifest.assets.Length==expected.Count&&manifest.assets.All(a=>a!=null&&expected.Remove(a.id))&&expected.Count==0,"manifest must contain Bolt, Cistern and Bottle exactly once");
            Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(var asset in manifest.assets)Import(asset);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("MESHY_INTERACTIVE_ASSET_IMPORT_OK");
        }
        static void Import(AssetEntry asset)
        {
            Need(asset.nodes!=null&&asset.nodes.Length>0,asset.id+" has no nodes");
            Directory.CreateDirectory(Root+"/Meshes/"+asset.id);AssetDatabase.Refresh();
            var material=PbrMaterial(asset);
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
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
                    var collider=node.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=false;
                }
                var bounds=LocalBounds(root.transform,root.transform);
                Need(bounds.size.x>0&&bounds.size.y>0&&bounds.size.z>0,asset.id+" has empty visual bounds");
                if(asset.id=="Bottle")Need(Mathf.Abs(bounds.size.y-.18f)<.001f&&Mathf.Abs(bounds.min.y)<.001f,"Bottle must be .18m tall with its base at zero: "+bounds.ToString("F6"));
                if(asset.id=="Cistern")
                {
                    Need(nodes.ContainsKey("Tank")&&nodes.ContainsKey("Lid"),"Cistern needs Tank and Lid nodes");
                    ValidateCisternTank(root.transform,nodes["Tank"]);
                    var lid=nodes["Lid"];Need(lid.parent==root.transform&&Vector3.Distance(lid.localPosition,new Vector3(0,.672f,-.27f))<.001f,"Cistern Lid pivot must be (0, .672, -.27) relative to prefab root");
                }
                int expectedTriangles=asset.nodes.Sum(n=>n.triangles),actualTriangles=root.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                Need(expectedTriangles==actualTriangles&&actualTriangles>0,asset.id+" manifest triangle count differs from imported geometry");
                var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"/"+asset.id+".prefab");Need(saved!=null,asset.id+" prefab could not be saved");
                Need(saved.transform.localPosition==Vector3.zero&&saved.transform.localRotation==Quaternion.identity&&saved.transform.localScale==Vector3.one,asset.id+" prefab root must remain identity/unit");
                Need(saved.GetComponent<Collider>()==null,asset.id+" root must not add a replacement collider");
                Debug.Log("MESHY_INTERACTIVE_ASSET_OK id="+asset.id+" nodes="+asset.nodes.Length+" triangles="+actualTriangles+" bounds="+bounds.ToString("F6"));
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
            return "Assets/"+full.Substring(assets.Length).Replace('\\','/');
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static bool Finite(Vector3 value)=>Finite(value.x)&&Finite(value.y)&&Finite(value.z);
        static void ValidateCisternTank(Transform root,Transform tank)
        {
            bool first=true;var frontBody=new Bounds();
            foreach(var filter in tank.GetComponentsInChildren<MeshFilter>())foreach(var vertex in filter.sharedMesh.vertices)
            {
                var point=root.InverseTransformPoint(filter.transform.TransformPoint(vertex));if(point.z<0)continue;
                if(first){frontBody=new Bounds(point,Vector3.zero);first=false;}else frontBody.Encapsulate(point);
            }
            Need(!first,"Cistern Tank has no vertices in its front half");
            // The scan's uneven rim reaches 1.45mm above its nominal .65m height.
            // The rear fixed hinge belongs to Tank too; its full extent is checked separately below.
            Need(Mathf.Abs(frontBody.size.y-.65f)<.002f&&Mathf.Abs(frontBody.min.y)<.001f&&Mathf.Abs(frontBody.size.x-.52f)<.001f,
                "Cistern front body must be .65m high (2mm rim tolerance), .52m wide (1mm), base zero (1mm): "+frontBody.ToString("F6"));
            const string reportPath="docs/meshy-interactive-props-v1/prepared/cistern/report.json";
            Need(File.Exists(reportPath),"prepared Cistern source bounds report missing: "+reportPath);
            var report=JsonUtility.FromJson<CisternReport>(File.ReadAllText(reportPath));var original=report?.parts?.Tank?.local_bounds;
            Need(original?.min!=null&&original.max!=null&&original.min.Length==3&&original.max.Length==3&&original.min.All(Finite)&&original.max.All(Finite),"prepared Cistern Tank bounds are missing or invalid");
            // Prepared report is Blender Z-up; export maps (x,y,z) to Unity (x,z,-y).
            var expectedMin=new Vector3(original.min[0],original.min[2],-original.max[1]);
            var expectedMax=new Vector3(original.max[0],original.max[2],-original.min[1]);
            var full=LocalBounds(root,tank);const float tolerance=.00025f;
            Need(Vector3.Distance(full.min,expectedMin)<tolerance&&Vector3.Distance(full.max,expectedMax)<tolerance,
                "Full Cistern Tank including fixed hinge must preserve prepared bounds within .25mm; actual="+full.ToString("F6")+" prepared min="+expectedMin.ToString("F6")+" max="+expectedMax.ToString("F6"));
            Debug.Log("MESHY_CISTERN_TANK_DIMENSIONS_OK frontBody="+frontBody.ToString("F6")+" fullTank="+full.ToString("F6")+" preparedMin="+expectedMin.ToString("F6")+" preparedMax="+expectedMax.ToString("F6"));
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
