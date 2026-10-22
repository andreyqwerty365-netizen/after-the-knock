using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        readonly RaycastHit[] pointerHits=new RaycastHit[64];
        int pointerFrame=-1;Ray previousPointer;RaycastHit previousHit;bool previousFound;
        void InvalidatePicking(){pointerFrame=-1;}
        public bool PointerRay(Vector2 screen,Camera eventCamera,out Ray ray)
        {
            ray=default;var rect=surface.rectTransform;
            if(rect.rect.width<=0||rect.rect.height<=0)return false;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,screen,eventCamera,out var p))return false;
            var uv=new Vector2((p.x-rect.rect.xMin)/rect.rect.width,(p.y-rect.rect.yMin)/rect.rect.height);
            if(uv.x<0||uv.x>1||uv.y<0||uv.y>1)return false;
            var crop=surface.uvRect;ray=Eye.ViewportPointToRay(new Vector3(crop.x+uv.x*crop.width,crop.y+uv.y*crop.height,0));return true;
        }
        public bool RaycastVisible(Ray ray,out RaycastHit nearest)
        {
            if(Application.isPlaying&&pointerFrame==Time.frameCount&&previousPointer.origin==ray.origin&&previousPointer.direction==ray.direction)
            {nearest=previousHit;return previousFound;}
            foreach(var resident in residents)if(resident!=null)resident.PreparePicking();
            Physics.SyncTransforms();nearest=default;float distance=Eye.farClipPlane;bool found=false;
            int count=Physics.RaycastNonAlloc(ray,pointerHits,distance,1<<StageLayer,QueryTriggerInteraction.Ignore);
            var hits=count==pointerHits.Length?Physics.RaycastAll(ray,distance,1<<StageLayer,QueryTriggerInteraction.Ignore):pointerHits;
            if(hits!=pointerHits)count=hits.Length;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                var candidate=hit;var resident=hit.collider.GetComponentInParent<RoomResident>();
                if(resident!=null)
                {
                    if(!resident.VisibleHit(ray,out float depth))continue;
                    candidate.distance=depth;candidate.point=ray.GetPoint(depth);
                }
                if(candidate.distance>=distance)continue;distance=candidate.distance;nearest=candidate;found=true;
            }
            pointerFrame=Time.frameCount;previousPointer=ray;previousHit=nearest;previousFound=found;
            return found;
        }
        public bool ProjectResidentBounds(Bounds bounds,RectTransform target,RectTransform parent)
        {
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);var picture=surface.rectTransform;
            if(parent==null||parent.rect.width<=0||parent.rect.height<=0||picture.rect.width<=0||picture.rect.height<=0)return false;
            for(int i=0;i<8;i++)
            {
                var p=Eye.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)return false;
                var uv=surface.uvRect;var world=picture.TransformPoint(new Vector3(picture.rect.xMin+(p.x-uv.x)/uv.width*picture.rect.width,picture.rect.yMin+(p.y-uv.y)/uv.height*picture.rect.height,0));
                Vector2 local=parent.InverseTransformPoint(world);min=Vector2.Min(min,local);max=Vector2.Max(max,local);
            }
            var center=(min+max)*.5f;
            target.anchorMin=target.anchorMax=new Vector2((center.x-parent.rect.xMin)/parent.rect.width,(center.y-parent.rect.yMin)/parent.rect.height);
            target.anchoredPosition=Vector2.zero;target.sizeDelta=max-min;return true;
        }
    }
    public sealed partial class RoomResident
    {
        sealed class Surface
        {
            public Renderer Renderer;public SkinnedMeshRenderer Skin;public Mesh Baked;
            public readonly List<Vector3> Vertices=new List<Vector3>();public int[] Triangles;
            public Bounds LocalBounds;
            public Matrix4x4 PoseTransform;
            public int Frame=-1;
        }
        readonly List<Surface> pickingSurfaces=new List<Surface>();
        Texture2D alphaSource;byte[] alpha;int alphaWidth,alphaHeight;
        void InitializePicking()
        {
            foreach(var renderer in GetComponentsInChildren<Renderer>())
            {
                if(renderer.name.StartsWith("Object contour"))continue;
                var skin=renderer as SkinnedMeshRenderer;var filter=renderer.GetComponent<MeshFilter>();
                var mesh=skin!=null?skin.sharedMesh:filter!=null?filter.sharedMesh:null;if(mesh==null)continue;
                var part=new Surface{Renderer=renderer,Skin=skin,Triangles=mesh.triangles,LocalBounds=mesh.bounds};
                if(skin!=null)part.Baked=new Mesh{name="Resident current pose picking"};else mesh.GetVertices(part.Vertices);
                pickingSurfaces.Add(part);
            }
        }
        static Bounds SurfaceBounds(Surface part)
        {
            var matrix=part.Renderer.transform.localToWorldMatrix;
            if(part.Skin!=null&&(part.Frame!=Time.frameCount||part.PoseTransform!=matrix))
            {part.Skin.BakeMesh(part.Baked,true);part.Baked.GetVertices(part.Vertices);part.Baked.RecalculateBounds();part.LocalBounds=part.Baked.bounds;part.Frame=Time.frameCount;part.PoseTransform=matrix;}
            var e=part.LocalBounds.extents;
            var x=matrix.MultiplyVector(Vector3.right*e.x);var y=matrix.MultiplyVector(Vector3.up*e.y);var z=matrix.MultiplyVector(Vector3.forward*e.z);
            var size=new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z))*2;
            return new Bounds(matrix.MultiplyPoint3x4(part.LocalBounds.center),size);
        }
        public void PreparePicking()
        {
            var box=GetComponent<BoxCollider>();if(box==null)return;
            if(visual!=null){box.center=visual.sprite.bounds.center;box.size=new Vector3(visual.sprite.bounds.size.x,visual.sprite.bounds.size.y,.002f);return;}
            bool found=false;var bounds=new Bounds();
            foreach(var part in pickingSurfaces)
            {
                var renderer=part.Renderer;if(renderer==null||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                var b=SurfaceBounds(part);
                for(int i=0;i<8;i++)
                {
                    var p=transform.InverseTransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(!found){bounds=new Bounds(p,Vector3.zero);found=true;}else bounds.Encapsulate(p);
                }
            }
            if(found){box.center=bounds.center;box.size=bounds.size+Vector3.one*.002f;}
        }
        bool ProjectModelPicking()
        {
            var bounds=new Bounds();bool found=false;
            foreach(var part in pickingSurfaces)if(part.Renderer!=null&&part.Renderer.enabled&&part.Renderer.gameObject.activeInHierarchy)
            {if(!found){bounds=SurfaceBounds(part);found=true;}else bounds.Encapsulate(SurfaceBounds(part));}
            return found&&stage.ProjectResidentBounds(bounds,source.rectTransform,source.rectTransform.parent as RectTransform);
        }
        public bool VisibleHit(Ray ray,out float nearest)
        {
            nearest=float.PositiveInfinity;
            if(visual!=null)
            {
                if(!visual.enabled||!visual.gameObject.activeInHierarchy||!new Plane(visual.transform.forward,visual.transform.position).Raycast(ray,out var depth))return false;
                var p=visual.transform.InverseTransformPoint(ray.GetPoint(depth));var bounds=visual.sprite.bounds;
                float u=(p.x-bounds.min.x)/bounds.size.x,v=(p.y-bounds.min.y)/bounds.size.y;
                if(u<0||u>1||v<0||v>1)return false;if(visual.flipX)u=1-u;if(visual.flipY)v=1-v;
                EnsureAlpha(visual.sprite.texture);var rect=visual.sprite.rect;
                float x=Mathf.Clamp(rect.x+u*rect.width-.5f,0,alphaWidth-1),y=Mathf.Clamp(rect.y+v*rect.height-.5f,0,alphaHeight-1);
                int ix=(int)x,iy=(int)y,jx=Mathf.Min(ix+1,alphaWidth-1),jy=Mathf.Min(iy+1,alphaHeight-1);
                float a=Mathf.Lerp(Mathf.Lerp(alpha[iy*alphaWidth+ix],alpha[iy*alphaWidth+jx],x-ix),Mathf.Lerp(alpha[jy*alphaWidth+ix],alpha[jy*alphaWidth+jx],x-ix),y-iy)/255f;
                if(a*visual.sharedMaterial.color.a<.12f)return false;nearest=depth;return true;
            }
            foreach(var part in pickingSurfaces)
            {
                var renderer=part.Renderer;if(renderer==null||!renderer.enabled||!renderer.gameObject.activeInHierarchy||!SurfaceBounds(part).IntersectRay(ray))continue;
                var matrix=renderer.transform.worldToLocalMatrix;var origin=matrix.MultiplyVector(ray.origin-renderer.transform.position);var direction=matrix.MultiplyVector(ray.direction);
                for(int i=0;i<part.Triangles.Length;i+=3)
                {
                    if(TriangleHit(origin,direction,part.Vertices[part.Triangles[i]],part.Vertices[part.Triangles[i+1]],part.Vertices[part.Triangles[i+2]],out double depth)&&depth<nearest)nearest=(float)depth;
                }
            }
            return !float.IsPositiveInfinity(nearest);
        }
        static bool TriangleHit(Vector3 origin,Vector3 direction,Vector3 a,Vector3 b,Vector3 c,out double depth)
        {
            depth=0;
            double ex=(double)b.x-a.x,ey=(double)b.y-a.y,ez=(double)b.z-a.z,fx=(double)c.x-a.x,fy=(double)c.y-a.y,fz=(double)c.z-a.z;
            double px=direction.y*fz-direction.z*fy,py=direction.z*fx-direction.x*fz,pz=direction.x*fy-direction.y*fx;
            double determinant=ex*px+ey*py+ez*pz;if(determinant<=1e-30)return false;
            double dx=(double)origin.x-a.x,dy=(double)origin.y-a.y,dz=(double)origin.z-a.z;
            double u=dx*px+dy*py+dz*pz;if(u<0||u>determinant)return false;
            double qx=dy*ez-dz*ey,qy=dz*ex-dx*ez,qz=dx*ey-dy*ex;
            double v=direction.x*qx+direction.y*qy+direction.z*qz;if(v<0||u+v>determinant)return false;
            depth=(fx*qx+fy*qy+fz*qz)/determinant;return depth>=0;
        }
        void EnsureAlpha(Texture2D texture)
        {
            if(alphaSource==texture&&alpha!=null)return;
            Texture2D readable=texture;RenderTexture temporary=null;var previous=RenderTexture.active;
            try
            {
                if(!texture.isReadable)
                {
                    if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new InvalidOperationException("Resident sprite picking test requires -Graphics for non-readable portraits.");
                    temporary=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32);
                    Graphics.Blit(texture,temporary);RenderTexture.active=temporary;readable=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false,true);
                    readable.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);readable.Apply();
                }
                var pixels=readable.GetPixels32();alpha=new byte[pixels.Length];for(int i=0;i<pixels.Length;i++)alpha[i]=pixels[i].a;
                alphaSource=texture;alphaWidth=texture.width;alphaHeight=texture.height;
            }
            finally{RenderTexture.active=previous;if(readable!=texture)RoomStage.Dispose(readable);if(temporary!=null)RenderTexture.ReleaseTemporary(temporary);}
        }
        void ReleasePicking(){foreach(var part in pickingSurfaces)if(part.Baked!=null)RoomStage.Dispose(part.Baked);alpha=null;alphaSource=null;}
    }
}
