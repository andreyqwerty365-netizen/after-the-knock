using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    /// <summary>One reflected room view, clipped to the physical silver surface.</summary>
    public sealed class PlanarRoomMirror : MonoBehaviour
    {
        public const int MirrorLayer=29;
        Camera source,reflection;
        Renderer silver;
        Vector3 normal;
        Material material;
        Material cloth;int[] silverSlots;
        RenderTexture texture;
        public RenderTexture Texture => texture;
        public bool Frozen {get;set;}
        public bool Covered {get;private set;}
        public int RenderCount {get;private set;}
        readonly Plane[] frustum=new Plane[6];float nextRefresh;
        int mask;
        public void Configure(Camera eye,Renderer renderer,Vector3 planeNormal,int reflectionMask=(1<<RoomStage.StageLayer)|(1<<28))
        {
            source=eye;silver=renderer;normal=planeNormal.normalized;mask=reflectionMask;
            silver.gameObject.layer=MirrorLayer;silver.shadowCastingMode=ShadowCastingMode.Off;
            material=new Material(Resources.Load<Shader>("Shaders/RoomMirror"));
            var slots=silver.sharedMaterials;
            var indices=new System.Collections.Generic.List<int>();
            for(int i=0;i<slots.Length;i++)if(slots[i]!=null&&slots[i].shader.name=="AfterTheKnock/RoomMirror"){slots[i]=material;indices.Add(i);}silverSlots=indices.ToArray();
            silver.sharedMaterials=slots;
            var o=new GameObject("Mirror reflection camera");o.transform.SetParent(transform,false);
            reflection=o.AddComponent<Camera>();reflection.enabled=false;
            Resize();
        }
        void Resize()
        {
            float scale=Mathf.Min(.5f,960f/Mathf.Max(1,Screen.width));int w=Mathf.Max(320,Mathf.RoundToInt(Screen.width*scale)),h=Mathf.Max(200,Mathf.RoundToInt(Screen.height*scale));
            if(texture!=null&&texture.width==w&&texture.height==h)return;
            if(texture!=null){reflection.targetTexture=null;texture.Release();RoomStage.Dispose(texture);}
            texture=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){name="Bedroom mirror reflection",antiAliasing=1};
            texture.Create();material.SetTexture("_ReflectionTex",texture);
        }
        public void Refresh()
        {
            if(source==null||!source.enabled||silver==null||!silver.enabled||!silver.gameObject.activeInHierarchy||Frozen||Covered)return;
            GeometryUtility.CalculateFrustumPlanes(source,frustum);if(!GeometryUtility.TestPlanesAABB(frustum,silver.bounds))return;
            Resize();reflection.CopyFrom(source);reflection.enabled=false;
            reflection.cullingMask=mask&~(1<<MirrorLayer);reflection.targetTexture=texture;
            Vector3 p=silver.bounds.center;
            Vector3 n=Vector3.Dot(normal,source.transform.position-p)>=0?normal:-normal;
            float distance=-Vector3.Dot(n,p);
            var r=Matrix4x4.identity;
            for(int row=0;row<3;row++)for(int col=0;col<3;col++)r[row,col]-=2*n[row]*n[col];
            for(int row=0;row<3;row++)r[row,3]=-2*distance*n[row];
            reflection.transform.SetPositionAndRotation(r.MultiplyPoint(source.transform.position),Quaternion.LookRotation(r.MultiplyVector(source.transform.forward),r.MultiplyVector(source.transform.up)));
            reflection.worldToCameraMatrix=source.worldToCameraMatrix*r;
            Vector3 cp=reflection.worldToCameraMatrix.MultiplyPoint(p+n*.012f);
            Vector3 cn=reflection.worldToCameraMatrix.MultiplyVector(n).normalized;
            reflection.projectionMatrix=source.CalculateObliqueMatrix(new Vector4(cn.x,cn.y,cn.z,-Vector3.Dot(cp,cn)));
            bool previous=GL.invertCulling;
            try{GL.invertCulling=!previous;reflection.Render();RenderCount++;nextRefresh=TesterPresentationPause.Time(this)+1f/30;}finally{GL.invertCulling=previous;}
        }
        void LateUpdate(){if(TesterPresentationPause.Time(this)>=nextRefresh)Refresh();}
        public void SetCovered(bool covered)
        {
            if(silver==null||Covered==covered)return;Covered=covered;
            if(cloth==null){cloth=new Material(Shader.Find("Standard")){name="Saved towel over mirror",color=new Color(.29f,.27f,.22f)};cloth.mainTexture=Resources.Load<Texture2D>("Art/Surfaces/paint/Diffuse");cloth.SetFloat("_Glossiness",.02f);}
            var slots=silver.sharedMaterials;foreach(int index in silverSlots)slots[index]=covered?cloth:material;silver.sharedMaterials=slots;
        }
        void OnDestroy()
        {
            if(reflection!=null)reflection.targetTexture=null;
            if(texture!=null){texture.Release();RoomStage.Dispose(texture);}
            if(material!=null)RoomStage.Dispose(material);
            if(cloth!=null)RoomStage.Dispose(cloth);
        }
    }
}
