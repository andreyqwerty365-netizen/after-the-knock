using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public static class PhysicalPointerHit
    {
        static Collider[] Shapes(Transform target,Collider primary,Collider[] own)
        {
            if(own!=null)return own;var all=target!=null?target.GetComponentsInChildren<Collider>():primary!=null?new[]{primary}:new Collider[0];var visible=all.Where(shape=>shape!=null&&!shape.isTrigger).ToArray();return visible.Length>0?visible:all;
        }
        static bool Active(Collider shape)=>shape!=null&&shape.enabled&&shape.gameObject.activeInHierarchy;
        public static Rect ScreenBounds(Camera eye,Transform target,Collider primary,Collider[] ownShapes=null)
        {
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;bool found=false;
            foreach(var shape in Shapes(target,primary,ownShapes))
            {
                if(!Active(shape))continue;var b=shape.bounds;
                for(int i=0;i<8;i++){var p=eye.WorldToScreenPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)continue;found=true;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            }
            return found?Rect.MinMaxRect(min.x,min.y,max.x,max.y):new Rect();
        }
        public static bool Accept(Camera eye,Transform target,Collider primary,IEnumerable<Collider> surfaces,Vector2 point,float minimumPixels=44,Collider[] ownShapes=null,IEnumerable<Transform> otherTargets=null)
        {
            if(eye==null||target==null||primary==null||!Active(primary))return false;
            var own=Shapes(target,primary,ownShapes);var ray=eye.ScreenPointToRay(point);
            if(OwnHit(ray,own,out float distance))return Visible(ray,target,own,surfaces,distance);
            if(otherTargets!=null)foreach(var otherTarget in otherTargets)
            {
                if(otherTarget==null||otherTarget==target)continue;var otherShapes=Shapes(otherTarget,otherTarget.GetComponent<Collider>(),null);
                if(OwnHit(ray,otherShapes,out float otherDistance)&&Visible(ray,otherTarget,otherShapes,surfaces,otherDistance))return false;
            }
            float margin=minimumPixels*.5f;var bounds=ScreenBounds(eye,target,primary,own);var expanded=bounds;expanded.xMin-=margin;expanded.xMax+=margin;expanded.yMin-=margin;expanded.yMax+=margin;
            if(!expanded.Contains(point))return false;
            // Test real nearby surface pixels, so a helpful margin never reaches through a cover.
            Vector2 closest=new Vector2(Mathf.Clamp(point.x,bounds.xMin,bounds.xMax),Mathf.Clamp(point.y,bounds.yMin,bounds.yMax));
            Vector2 inward=(bounds.center-closest).normalized;
            for(float inset=.5f;inset<=4;inset+=.5f){var sample=closest+inward*inset;if(Vector2.Distance(sample,point)<=margin&&Sample(eye,target,own,surfaces,sample))return true;}
            Vector2 toward=(bounds.center-point).normalized;
            for(float radius=2;radius<=margin;radius+=2)
            {
                if(Sample(eye,target,own,surfaces,point+toward*radius))return true;
                for(int i=0;i<16;i++){float angle=i*Mathf.PI/8;if(Sample(eye,target,own,surfaces,point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius))return true;}
            }
            return false;
        }
        static bool OwnHit(Ray ray,Collider[] own,out float distance)
        {distance=float.MaxValue;foreach(var shape in own)if(Active(shape)&&shape.Raycast(ray,out var hit,20))distance=Mathf.Min(distance,hit.distance);return distance<float.MaxValue;}
        static bool Sample(Camera eye,Transform target,Collider[] own,IEnumerable<Collider> surfaces,Vector2 point)
        {var ray=eye.ScreenPointToRay(point);return OwnHit(ray,own,out float distance)&&Visible(ray,target,own,surfaces,distance);}
        static bool Visible(Ray ray,Transform target,Collider[] own,IEnumerable<Collider> surfaces,float distance)
        {if(surfaces!=null)foreach(var shape in surfaces)if(Active(shape)&&!shape.transform.IsChildOf(target)&&System.Array.IndexOf(own,shape)<0&&shape.Raycast(ray,out var other,20)&&other.distance+.003f<distance)return false;return true;}
        public static void UpdateProjection(RectTransform rect,Camera eye,Transform target,Collider primary,float minimumPixels=44,Collider[] ownShapes=null)
        {
            if(rect==null||eye==null||primary==null)return;var bounds=ScreenBounds(eye,target,primary,ownShapes);var parent=rect.parent as RectTransform;if(parent==null)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,bounds.min-Vector2.one*minimumPixels*.5f,null,out var min);RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,bounds.max+Vector2.one*minimumPixels*.5f,null,out var max);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,null,out var zero);RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.one*minimumPixels,null,out var pixels);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=(min+max)*.5f;rect.sizeDelta=Vector2.Max(max-min,pixels-zero);
        }
    }
}
