using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class StoryHatchStage:MonoBehaviour
    {
        const int StageLayer=26;GameObject root;Camera eye;RawImage surface;RenderTexture texture;
        Transform plate,handle;Func<Dictionary<string,object>> read;
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly Dictionary<string,Collider> shapes=new Dictionary<string,Collider>();
        readonly List<Collider> surfaces=new List<Collider>();readonly List<Material> owned=new List<Material>();
        public Camera Eye=>eye;public Transform Plate=>plate;public Transform Handle=>handle;
        public float HandleValue=>read==null?0:(float)D.F(read(),"handle");
        public Material SourceMaterial{get;private set;}
        public void Configure(RawImage image,GameObject source,Func<Dictionary<string,object>> snapshot)
        {
            if(source==null||source.name!="Sealed technical hatch")throw new InvalidOperationException("Real rectangular basement technical hatch missing");
            surface=image;read=snapshot;root=new GameObject("Rectangular technical hatch inspection / isolated stage");root.transform.position=new Vector3(2920,20,2920);
            var clone=Instantiate(source,root.transform,false);clone.name="Actual rectangular basement hatch / never opens";plate=clone.transform;plate.localPosition=new Vector3(0,.75f,0);plate.localRotation=Quaternion.identity;plate.localScale=source.transform.lossyScale;
            SourceMaterial=source.GetComponent<Renderer>().sharedMaterial;foreach(var c in clone.GetComponentsInChildren<Collider>())surfaces.Add(c);
            var iron=Metal("Hatch added inspection hardware",new Color(.31f,.33f,.32f),.74f,.23f);var dark=Metal("Hatch mounting steel",new Color(.12f,.14f,.14f),.68f,.18f);
            var wall=Metal("Hatch inspection cellar wall",new Color(.15f,.17f,.17f),0,.12f);
            Box("Technical hatch surrounding wall",root.transform,new Vector3(0,.75f,.15f),new Vector3(1.65f,2,.10f),wall);
            var upper=Box("Upper hatch fastening / inspect actual bolt",root.transform,new Vector3(0,1.32f,-.083f),new Vector3(.29f,.11f,.04f),dark,"upper").transform;
            foreach(float x in new[]{-.09f,.09f}){var screw=Box("Upper fastening bolt",upper,new Vector3(x/.29f,0,-.8f),new Vector3(.12f,.37f,.6f),iron);}
            Box("Lower hatch rim / inspect actual sealed edge",root.transform,new Vector3(0,.13f,-.083f),new Vector3(.67f,.065f,.035f),iron,"lower");
            foreach(float x in new[]{-.12f,.12f})Box("Hatch fixed handle bracket",root.transform,new Vector3(x,.74f,-.10f),new Vector3(.055f,.12f,.07f),dark);
            handle=Box("Hatch hand grip / short tension travel",root.transform,new Vector3(0,.74f,-.15f),new Vector3(.32f,.065f,.075f),iron,"handle").transform;
            foreach(var child in root.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
            var cameraObject=new GameObject("Rectangular hatch inspection camera");cameraObject.transform.SetParent(root.transform,false);eye=cameraObject.AddComponent<Camera>();eye.cullingMask=1<<StageLayer;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.025f,.031f,.03f);eye.nearClipPlane=.04f;eye.farClipPlane=6;
            eye.transform.localPosition=new Vector3(.10f,.83f,-2.05f);eye.transform.LookAt(root.transform.TransformPoint(new Vector3(0,.75f,0)));
            Lamp(new Vector3(-.65f,1.7f,-1.1f),new Color(1,.87f,.69f),1.55f);Lamp(new Vector3(.7f,.9f,-.8f),new Color(.65f,.78f,.87f),.65f);
            Canvas.ForceUpdateCanvases();float aspect=surface.rectTransform.rect.width/Mathf.Max(1,surface.rectTransform.rect.height);eye.fieldOfView=Mathf.Max(44,2*Mathf.Atan(.58f/(2.05f*Mathf.Max(.4f,aspect)))*Mathf.Rad2Deg);
            texture=new RenderTexture(Mathf.Clamp(Mathf.RoundToInt(1200*aspect),640,1800),1200,24){name="Real sealed rectangular hatch / inspection only",antiAliasing=2};texture.Create();eye.targetTexture=texture;surface.texture=texture;Refresh();
        }
        Material Metal(string name,Color color,float metallic,float gloss){var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",gloss);owned.Add(m);return m;}
        GameObject Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material,string input="")
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.layer=StageLayer;box.transform.SetParent(parent,false);box.transform.localPosition=position;box.transform.localScale=scale;box.GetComponent<Renderer>().sharedMaterial=material;var shape=box.GetComponent<Collider>();surfaces.Add(shape);if(input!=""){parts[input]=box.transform;shapes[input]=shape;}return box;
        }
        void Lamp(Vector3 position,Color color,float intensity){var node=new GameObject("Technical hatch inspection light");node.transform.SetParent(root.transform,false);node.transform.localPosition=position;var light=node.AddComponent<Light>();light.type=LightType.Point;light.range=4;light.intensity=intensity;light.color=color;light.cullingMask=1<<StageLayer;light.renderMode=LightRenderMode.ForcePixel;}
        public Transform Part(string part)=>parts.TryGetValue(part,out var target)?target:null;
        public void Refresh(){if(handle==null||read==null)return;float value=Mathf.Clamp01((float)D.F(read(),"handle"));handle.localPosition=new Vector3(0,.74f-.035f*value,-.15f-.045f*value);handle.localRotation=Quaternion.Euler(-9*value,0,0);Physics.SyncTransforms();}
        public Vector2 ScreenPoint(string part)=>ScreenPoint(Part(part).position);
        Camera SurfaceCamera{get{var canvas=surface.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}}
        public Vector2 ScreenPoint(Vector3 world){var v=eye.WorldToViewportPoint(world);var uv=surface.uvRect;var r=surface.rectTransform.rect;return RectTransformUtility.WorldToScreenPoint(SurfaceCamera,surface.rectTransform.TransformPoint(new Vector3(r.xMin+(v.x-uv.x)/uv.width*r.width,r.yMin+(v.y-uv.y)/uv.height*r.height,0)));}
        Vector3 ViewportPoint(Vector2 point){RectTransformUtility.ScreenPointToLocalPointInRectangle(surface.rectTransform,point,SurfaceCamera,out var local);var r=surface.rectTransform.rect;var uv=surface.uvRect;return new Vector3(uv.x+(local.x-r.xMin)/r.width*uv.width,uv.y+(local.y-r.yMin)/r.height*uv.height,0);}
        Vector2 MappedPoint(Vector2 point){var viewport=ViewportPoint(point);var pixels=eye.pixelRect;return new Vector2(pixels.x+viewport.x*pixels.width,pixels.y+viewport.y*pixels.height);}
        public Ray PointerRay(Vector2 point)=>eye.ViewportPointToRay(ViewportPoint(point));
        public bool Hit(string part,Vector2 point)
        {
            if(eye==null||!shapes.TryGetValue(part,out var shape)||!RectTransformUtility.RectangleContainsScreenPoint(surface.rectTransform,point,SurfaceCamera))return false;
            // Map UI pixels directly to render pixels: a world-space round trip loses
            // one-pixel movements at the isolated stage's distant world coordinates.
            Vector2 mapped=MappedPoint(point);
            float scale=Mathf.Min(Vector2.Distance(mapped,MappedPoint(point+Vector2.right)),Vector2.Distance(mapped,MappedPoint(point+Vector2.up)));
            return PhysicalPointerHit.Accept(eye,Part(part),shape,surfaces,mapped,44*scale,null,parts.Values);
        }
        public bool OnScreen(string part){if(!shapes.TryGetValue(part,out var shape))return false;var b=shape.bounds;for(int i=0;i<8;i++){var p=eye.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0||p.x<0||p.x>1||p.y<0||p.y>1)return false;}return true;}
        public float PullDelta(Vector2 movement)=>-movement.y/Mathf.Max(70,Screen.height*.12f);
        public Vector2 PullMovement(float value)=>Vector2.down*Mathf.Max(70,Screen.height*.12f)*value;
        public void Render(){Refresh();eye?.Render();}void Update(){if(!TesterPresentationPause.IsPaused(this))Refresh();}
        void OnDestroy(){if(eye!=null)eye.targetTexture=null;if(texture!=null){texture.Release();RoomStage.Dispose(texture);}RoomStage.Dispose(root);foreach(var m in owned)RoomStage.Dispose(m);}
    }
}
