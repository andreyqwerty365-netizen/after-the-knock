using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // An isolated view of the manor's existing wooden entrance, never the bunker door.
    public sealed class DoorBoltStage : MonoBehaviour
    {
        const int StageLayer=26;
        GameObject root; RenderTexture texture; Camera eye; RawImage surface;
        Transform bar,catchHandle; Collider barShape,catchShape;
        Collider[] barSurfaces,catchSurfaces,mechanismSurfaces;
        Vector3 barClosed,catchDown,catchGrip;Func<Dictionary<string,object>> read;
        public Transform Bar=>bar;
        public Transform Catch=>catchHandle;
        public Camera Eye=>eye;
        public float Position=>read==null?0:(float)D.F(read(),"position");
        public bool CatchUp=>read!=null&&D.B(read(),"catch_up");

        public void Configure(RawImage image,Func<Dictionary<string,object>> snapshot)
        {
            read=snapshot;surface=image;
            root=new GameObject("Manor entrance bolt stage");root.transform.position=new Vector3(2800,20,2800);
            var architecture=Resources.Load<GameObject>("Environment/ReferenceCorridor/Architecture");
            if(architecture==null)throw new InvalidOperationException("Missing manor corridor architecture");
            var manor=Instantiate(architecture,root.transform);manor.name="Existing manor wooden entrance";manor.transform.localPosition=Vector3.zero;manor.transform.localRotation=Quaternion.identity;
            foreach(var child in manor.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
            var prefab=Resources.Load<GameObject>("Environment/MeshyInteractive/Bolt");
            if(prefab==null)throw new InvalidOperationException("Missing prepared Meshy bolt prefab: Environment/MeshyInteractive/Bolt");
            var mechanism=Instantiate(prefab,root.transform).transform;mechanism.name="Wooden door Meshy iron bolt";mechanism.localPosition=new Vector3(0,1.2f,-10.70f);mechanism.localRotation=Quaternion.identity;mechanism.localScale=Vector3.one;
            foreach(var child in mechanism.GetComponentsInChildren<Transform>(true))
            {child.gameObject.layer=StageLayer;if(child.name=="Bar_Slide")bar=child;else if(child.name=="Catch_Lift")catchHandle=child;}
            if(bar==null||catchHandle==null)throw new InvalidOperationException("Prepared Meshy bolt needs independent Bar_Slide and Catch_Lift");
            barClosed=bar.localPosition;catchDown=catchHandle.localPosition;
            barSurfaces=bar.GetComponentsInChildren<Collider>();catchSurfaces=catchHandle.GetComponentsInChildren<Collider>();mechanismSurfaces=mechanism.GetComponentsInChildren<Collider>();
            if(barSurfaces.Length==0||catchSurfaces.Length==0)throw new InvalidOperationException("Prepared Meshy bolt needs readable mesh colliders");
            barShape=bar.GetComponent<Collider>()??barSurfaces[0];catchShape=catchHandle.GetComponent<Collider>()??catchSurfaces[0];
            Physics.SyncTransforms();
            // The source catch pivot sits inside its fixed keeper. Grab the exposed upper
            // pin instead, so a physical ray reaches moving metal rather than the keeper.
            catchGrip=catchHandle.InverseTransformPoint(catchShape.bounds.center+catchHandle.up*(catchShape.bounds.extents.y*.65f));
            // The source bar pivot passes behind a guide during its travel. Rebase the
            // movement pivot onto the protruding hand knob without moving any source mesh.
            var gripPivot=new GameObject("Meshy bolt hand grip pivot").transform;gripPivot.SetParent(bar.parent,false);gripPivot.position=BarGrip(bar);gripPivot.rotation=bar.rotation;
            bar.SetParent(gripPivot,true);bar=gripPivot;barClosed=bar.localPosition;
            var cameraObject=new GameObject("Manor bolt close-up camera");cameraObject.transform.SetParent(root.transform,false);eye=cameraObject.AddComponent<Camera>();
            eye.cullingMask=1<<StageLayer;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.03f,.025f,.02f);eye.nearClipPlane=.05f;eye.farClipPlane=18;eye.fieldOfView=57;
            eye.transform.localPosition=new Vector3(0,1.25f,-9.50f);eye.transform.LookAt(root.transform.TransformPoint(new Vector3(0,1.2f,-10.8f)));
            Lamp("Manor warm bolt light",new Vector3(-.6f,2.1f,-9.5f),new Color(1,.83f,.63f),1.8f);
            Lamp("Manor reflected door light",new Vector3(.7f,1.1f,-9.8f),new Color(.68f,.75f,.79f),.65f);
            float aspect=surface.rectTransform.rect.width/Mathf.Max(1,surface.rectTransform.rect.height);
            texture=new RenderTexture(Mathf.Clamp(Mathf.RoundToInt(1200*aspect),640,1800),1200,24){name="Manor wooden door and physical bolt",antiAliasing=2};texture.Create();eye.targetTexture=texture;surface.texture=texture;
            FrameTravel(mechanism);
            Refresh();
        }
        void FrameTravel(Transform mechanism)
        {
            // Frame both end stops and both catch states, including all fixed Meshy metal.
            // Keep this camera stable while the user drags, at the actual texture aspect.
            bool found=false;var bounds=new Bounds();
            foreach(float slide in new[]{0f,.55f})foreach(float lift in new[]{0f,.18f})
            {
                bar.localPosition=barClosed+Vector3.left*slide;catchHandle.localPosition=catchDown+Vector3.up*lift;
                foreach(var renderer in mechanism.GetComponentsInChildren<Renderer>())
                {if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);}
            }
            bar.localPosition=barClosed;catchHandle.localPosition=catchDown;
            if(!found)throw new InvalidOperationException("Prepared Meshy bolt has no visible geometry");
            eye.transform.LookAt(bounds.center);eye.aspect=(float)texture.width/texture.height;float tangent=0;
            for(int i=0;i<8;i++)
            {
                var point=eye.transform.InverseTransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(point.z<=eye.nearClipPlane)throw new InvalidOperationException("Prepared Meshy bolt intersects its close-up camera");
                tangent=Mathf.Max(tangent,Mathf.Abs(point.y)/point.z,Mathf.Abs(point.x)/(point.z*eye.aspect));
            }
            eye.fieldOfView=2*Mathf.Atan(tangent*1.08f)*Mathf.Rad2Deg;
        }
        static Vector3 BarGrip(Transform source)
        {
            var points=new List<Vector3>();float front=float.NegativeInfinity;
            foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.sharedMesh==null||!filter.sharedMesh.isReadable)throw new InvalidOperationException("Meshy bolt hand grip requires readable source geometry");
                var matrix=source.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                foreach(var vertex in filter.sharedMesh.vertices){var point=matrix.MultiplyPoint3x4(vertex);points.Add(point);front=Mathf.Max(front,point.z);}
            }
            Vector3 grip=Vector3.zero;int count=0;
            foreach(var point in points)if(point.z>=front-.006f){grip+=point;count++;}
            if(count==0)throw new InvalidOperationException("Meshy bolt has no hand grip geometry");
            return source.TransformPoint(grip/count);
        }
        void Lamp(string name,Vector3 position,Color color,float intensity)
        {var lamp=new GameObject(name);lamp.transform.SetParent(root.transform,false);lamp.transform.localPosition=position;var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=4;light.cullingMask=1<<StageLayer;light.renderMode=LightRenderMode.ForcePixel;}
        public void Refresh()
        {
            if(read==null||bar==null)return;
            var snapshot=read();bar.localPosition=barClosed+Vector3.left*(.55f*(1-Mathf.Clamp01((float)D.F(snapshot,"position"))));
            catchHandle.localPosition=catchDown+Vector3.up*(D.B(snapshot,"catch_up")?.18f:0);Physics.SyncTransforms();
        }
        void Update(){if(!TesterPresentationPause.IsPaused(this))Refresh();}
        public Collider Shape(string part)=>part=="catch"?catchShape:barShape;
        public Transform Part(string part)=>part=="catch"?catchHandle:bar;
        public Ray PointerRay(Vector2 point)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(surface.rectTransform,point,null,out var local);var rect=surface.rectTransform.rect;
            return eye.ViewportPointToRay(new Vector3((local.x-rect.xMin)/rect.width,(local.y-rect.yMin)/rect.height,0));
        }
        public Vector2 ScreenPoint(string part)=>ScreenPoint(part=="catch"?catchHandle.TransformPoint(catchGrip):bar.position);
        public Vector2 ScreenPoint(Vector3 world)
        {
            var viewport=eye.WorldToViewportPoint(world);var rect=surface.rectTransform.rect;
            return RectTransformUtility.WorldToScreenPoint(null,surface.rectTransform.TransformPoint(new Vector3(rect.xMin+viewport.x*rect.width,rect.yMin+viewport.y*rect.height,0)));
        }
        public bool Hit(string part,Vector2 point)
        {
            if(eye==null||Shape(part)==null)return false;
            if(!RectTransformUtility.RectangleContainsScreenPoint(surface.rectTransform,point,null))return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(surface.rectTransform,point,null,out var local);var rect=surface.rectTransform.rect;
            var pixel=new Vector2((local.x-rect.xMin)/rect.width*eye.pixelWidth,(local.y-rect.yMin)/rect.height*eye.pixelHeight);
            var left=RectTransformUtility.WorldToScreenPoint(null,surface.rectTransform.TransformPoint(new Vector3(rect.xMin,0,0)));
            var right=RectTransformUtility.WorldToScreenPoint(null,surface.rectTransform.TransformPoint(new Vector3(rect.xMax,0,0)));
            // Convert the 48 screen-pixel grab margin into render-texture pixels.
            // Nearby real metal still has to be visible, and the other moving
            // part wins over padding, so enlarged targets cannot grab through it.
            float pixels=48*eye.pixelWidth/Mathf.Max(1,Vector2.Distance(left,right));
            return PhysicalPointerHit.Accept(eye,Part(part),Shape(part),mechanismSurfaces,pixel,pixels,part=="catch"?catchSurfaces:barSurfaces,new[]{Part(part=="catch"?"bar":"catch")});
        }
        public float SlideDelta(Vector2 movement)
        {
            Vector2 axis=ScreenPoint(bar.position+root.transform.right*.55f)-ScreenPoint(bar.position);
            return Vector2.Dot(movement,axis)/Mathf.Max(1,axis.sqrMagnitude);
        }
        public void Render(){Refresh();eye?.Render();}
        void OnDestroy()
        {
            if(eye!=null)eye.targetTexture=null;
            if(texture!=null){texture.Release();RoomStage.Dispose(texture);}
            RoomStage.Dispose(root);
        }
    }
}
