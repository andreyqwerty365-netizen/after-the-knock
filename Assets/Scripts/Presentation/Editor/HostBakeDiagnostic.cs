#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
namespace AfterTheKnock
{
    public static class HostBakeDiagnostic
    {
        public static void Run()
        {
            var root=Object.Instantiate(Resources.Load<GameObject>("Environment/CharacterLibrary/GrinningRingmaster"));root.transform.localScale=Vector3.Scale(root.transform.localScale,new Vector3(1.15f,.85f,1.1f));
            var skin=root.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var poses=mesh.bindposes;var bones=skin.bones;
            var yes=new Mesh();var no=new Mesh();skin.BakeMesh(yes,true);skin.BakeMesh(no,false);var y=yes.vertices;var n=no.vertices;var bounds=new Bounds();bool found=false;var errors=new float[4];
            for(int i=0;i<vertices.Length;i++)
            {
                var w=weights[i];var v=vertices[i];var world=Vector3.zero;
                if(w.weight0>0)world+=(bones[w.boneIndex0].localToWorldMatrix*poses[w.boneIndex0]).MultiplyPoint3x4(v)*w.weight0;
                if(w.weight1>0)world+=(bones[w.boneIndex1].localToWorldMatrix*poses[w.boneIndex1]).MultiplyPoint3x4(v)*w.weight1;
                if(w.weight2>0)world+=(bones[w.boneIndex2].localToWorldMatrix*poses[w.boneIndex2]).MultiplyPoint3x4(v)*w.weight2;
                if(w.weight3>0)world+=(bones[w.boneIndex3].localToWorldMatrix*poses[w.boneIndex3]).MultiplyPoint3x4(v)*w.weight3;
                if(!found){bounds=new Bounds(world,Vector3.zero);found=true;}else bounds.Encapsulate(world);
                errors[0]+=Vector3.Distance(world,skin.transform.TransformPoint(n[i]));errors[1]+=Vector3.Distance(world,skin.transform.TransformPoint(y[i]));
                errors[2]+=Vector3.Distance(world,skin.transform.position+skin.transform.rotation*n[i]);errors[3]+=Vector3.Distance(world,skin.transform.position+skin.transform.rotation*y[i]);
            }
            for(int i=0;i<4;i++)errors[i]/=vertices.Length;
            Debug.Log("HOST_BAKE_DIAGNOSTIC_OK: worldBounds="+bounds+" rendererBounds="+skin.bounds+" localScale="+skin.transform.localScale+" lossyScale="+skin.transform.lossyScale+" errors(false full, true full, false rigid, true rigid)="+string.Join(",",errors));
            Object.DestroyImmediate(yes);Object.DestroyImmediate(no);Object.DestroyImmediate(root);EditorApplication.Exit(0);
        }
    }
}
#endif
