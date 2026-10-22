using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // The imported casting is rigid. Only the added manual service controls move.
    public sealed class StoryPumpStage:MonoBehaviour
    {
        const int StageLayer=26;
        GameObject root;Camera eye;RawImage surface;RenderTexture texture;
        Transform casting,leverRig,leverGrip,valve,rod;Func<Dictionary<string,object>> read;
        readonly List<Collider> surfaces=new List<Collider>();
        readonly Dictionary<string,List<Collider>> controls=new Dictionary<string,List<Collider>>();
        readonly List<Material> owned=new List<Material>();
        Vector3 leverPivot=new Vector3(-.105f,.39f,-.17f);
        public Camera Eye=>eye;public Transform Casting=>casting;public Transform Lever=>leverGrip;public Transform Valve=>valve;
        public float LeverValue=>read==null?0:(float)D.F(read(),"lever");
        public float ValveValue=>read==null?0:(float)D.F(read(),"valve");
        public Transform Part(string part)=>part=="valve"?valve:leverGrip;
        public void Configure(RawImage image,Func<Dictionary<string,object>> snapshot)
        {
            surface=image;read=snapshot;root=new GameObject("First-night manual pump / isolated service stage");root.transform.position=new Vector3(2860,20,2860);
            var prefab=Resources.Load<GameObject>("Environment/ArtecWaterPump/WaterPump");if(prefab==null)throw new InvalidOperationException("Existing Artec water pump prefab missing");
            casting=Instantiate(prefab,root.transform,false).transform;casting.name="Existing Artec casting / rigid body";
            foreach(var mf in casting.GetComponentsInChildren<MeshFilter>()){var c=mf.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;surfaces.Add(c);}
            var metal=Metal("Manual pump worn service iron",new Color(.32f,.35f,.35f),.72f,.24f);
            var dark=Metal("Manual pump support steel",new Color(.12f,.15f,.16f),.65f,.2f);
            var brass=Metal("Manual pump valve brass",new Color(.48f,.35f,.18f),.78f,.25f);
            var grip=Metal("Manual pump hand grips",new Color(.22f,.12f,.065f),.12f,.15f);
            var wall=Metal("Isolated pump wall",new Color(.16f,.18f,.18f),0,.1f);
            Primitive("Pump service bench",root.transform,PrimitiveType.Cube,new Vector3(0,-.035f,0),new Vector3(.9f,.07f,.62f),dark,false);
            Primitive("Pump service wall",root.transform,PrimitiveType.Cube,new Vector3(0,.44f,.31f),new Vector3(1.7f,1.5f,.04f),wall,false);
            Primitive("Manual shaft attachment collar",root.transform,PrimitiveType.Cylinder,new Vector3(-.105f,.25f,-.17f),new Vector3(.078f,.045f,.078f),brass,false);
            rod=Primitive("Moving manual pump piston rod",root.transform,PrimitiveType.Cylinder,new Vector3(-.105f,.335f,-.17f),new Vector3(.025f,.09f,.025f),metal,false).transform;
            Primitive("Lever pivot mounting bracket",root.transform,PrimitiveType.Cube,new Vector3(-.105f,.38f,-.12f),new Vector3(.10f,.07f,.15f),dark,false);
            leverRig=new GameObject("Manual lever pivot / casting stays fixed").transform;leverRig.SetParent(root.transform,false);leverRig.localPosition=leverPivot;
            Primitive("Lever iron arm",leverRig,PrimitiveType.Cube,new Vector3(.19f,0,0),new Vector3(.40f,.026f,.035f),metal,false);
            leverGrip=Primitive("Manual lever actual hand grip",leverRig,PrimitiveType.Cube,new Vector3(.39f,0,0),new Vector3(.12f,.065f,.075f),grip,true,"lever").transform;
            Primitive("Fixed lever axle",root.transform,PrimitiveType.Cylinder,leverPivot,new Vector3(.07f,.045f,.07f),brass,false).transform.localRotation=Quaternion.Euler(90,0,0);
            Primitive("Valve feed connection",root.transform,PrimitiveType.Cylinder,new Vector3(-.25f,.16f,-.13f),new Vector3(.07f,.075f,.07f),metal,false).transform.localRotation=Quaternion.Euler(90,0,0);
            valve=new GameObject("Manual pump inlet valve").transform;valve.SetParent(root.transform,false);valve.localPosition=new Vector3(-.25f,.16f,-.23f);
            Primitive("Valve wheel disc / actual rotating grip",valve,PrimitiveType.Cylinder,Vector3.zero,new Vector3(.17f,.012f,.17f),brass,true,"valve").transform.localRotation=Quaternion.Euler(90,0,0);
            Primitive("Valve wheel raised cross grip",valve,PrimitiveType.Cube,new Vector3(0,0,-.018f),new Vector3(.16f,.023f,.026f),dark,true,"valve");
            Primitive("Valve wheel second cross grip",valve,PrimitiveType.Cube,new Vector3(0,0,-.018f),new Vector3(.023f,.16f,.026f),dark,true,"valve");
            foreach(var child in root.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
            var cameraObject=new GameObject("Manual water pump close-up camera");cameraObject.transform.SetParent(root.transform,false);eye=cameraObject.AddComponent<Camera>();eye.cullingMask=1<<StageLayer;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.025f,.035f,.04f);eye.nearClipPlane=.03f;eye.farClipPlane=5;
            eye.transform.localPosition=new Vector3(.18f,.51f,-1.34f);eye.transform.LookAt(root.transform.TransformPoint(new Vector3(.015f,.28f,-.035f)));
            Lamp("Manual pump warm inspection light",new Vector3(-.5f,.9f,-.7f),new Color(1,.86f,.7f),1.6f);Lamp("Manual pump cool fill",new Vector3(.6f,.55f,-.3f),new Color(.65f,.81f,.93f),.75f);
            Canvas.ForceUpdateCanvases();float aspect=surface.rectTransform.rect.width/Mathf.Max(1,surface.rectTransform.rect.height);
            eye.fieldOfView=Mathf.Clamp(2*Mathf.Atan(.59f/(1.35f*Mathf.Max(.4f,aspect)))*Mathf.Rad2Deg,30,85);
            texture=new RenderTexture(Mathf.Clamp(Mathf.RoundToInt(1100*aspect),640,1700),1100,24){name="Artec pump / stationary casting and manual service controls",antiAliasing=2};texture.Create();eye.targetTexture=texture;surface.texture=texture;Refresh();
        }
        Material Metal(string name,Color color,float metallic,float gloss){var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",gloss);owned.Add(m);return m;}
        GameObject Primitive(string name,Transform parent,PrimitiveType type,Vector3 position,Vector3 scale,Material material,bool input,string part="")
        {
            var node=GameObject.CreatePrimitive(type);node.name=name;node.layer=StageLayer;node.transform.SetParent(parent,false);node.transform.localPosition=position;node.transform.localScale=scale;node.GetComponent<Renderer>().sharedMaterial=material;
            var collider=node.GetComponent<Collider>();surfaces.Add(collider);if(input){if(!controls.TryGetValue(part,out var list)){list=new List<Collider>();controls[part]=list;}list.Add(collider);}return node;
        }
        void Lamp(string name,Vector3 position,Color color,float intensity){var node=new GameObject(name);node.transform.SetParent(root.transform,false);node.transform.localPosition=position;var light=node.AddComponent<Light>();light.type=LightType.Point;light.range=3;light.color=color;light.intensity=intensity;light.cullingMask=1<<StageLayer;light.renderMode=LightRenderMode.ForcePixel;}
        Vector3 LeverPoint(float value)=>root.transform.TransformPoint(leverPivot+Quaternion.Euler(0,0,Mathf.Lerp(18,-50,value))*new Vector3(.39f,0,0));
        public void Refresh()
        {
            if(read==null||leverRig==null)return;var s=read();float lever=Mathf.Clamp01((float)D.F(s,"lever")),v=Mathf.Clamp01((float)D.F(s,"valve"));
            leverRig.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(18,-50,lever));rod.localPosition=new Vector3(-.105f,Mathf.Lerp(.335f,.29f,lever),-.17f);rod.localScale=new Vector3(.025f,Mathf.Lerp(.09f,.045f,lever),.025f);
            valve.localRotation=Quaternion.Euler(0,0,-270*v);valve.localPosition=new Vector3(-.25f,.16f,-.23f-.018f*v);Physics.SyncTransforms();
        }
        public Vector2 ScreenPoint(string part)=>ScreenPoint(part=="valve"?valve.TransformPoint(new Vector3(.052f,0,-.034f)):leverGrip.position);
        public Vector2 Center(string part)=>ScreenPoint(Part(part).position);
        Camera SurfaceCamera{get{var canvas=surface.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}}
        public Vector2 ScreenPoint(Vector3 world){var v=eye.WorldToViewportPoint(world);var uv=surface.uvRect;var rect=surface.rectTransform.rect;return RectTransformUtility.WorldToScreenPoint(SurfaceCamera,surface.rectTransform.TransformPoint(new Vector3(rect.xMin+(v.x-uv.x)/uv.width*rect.width,rect.yMin+(v.y-uv.y)/uv.height*rect.height,0)));}
        Vector3 ViewportPoint(Vector2 point){RectTransformUtility.ScreenPointToLocalPointInRectangle(surface.rectTransform,point,SurfaceCamera,out var local);var rect=surface.rectTransform.rect;var uv=surface.uvRect;return new Vector3(uv.x+(local.x-rect.xMin)/rect.width*uv.width,uv.y+(local.y-rect.yMin)/rect.height*uv.height,0);}
        Vector2 MappedPoint(Vector2 point){var viewport=ViewportPoint(point);var pixels=eye.pixelRect;return new Vector2(pixels.x+viewport.x*pixels.width,pixels.y+viewport.y*pixels.height);}
        public Ray PointerRay(Vector2 point)=>eye.ViewportPointToRay(ViewportPoint(point));
        public bool Hit(string part,Vector2 point)
        {
            if(eye==null||!controls.TryGetValue(part,out var shapes)||shapes.Count==0||!RectTransformUtility.RectangleContainsScreenPoint(surface.rectTransform,point,SurfaceCamera))return false;
            // Keep pixel sizing in UI/render coordinates, independent of world precision.
            Vector2 mapped=MappedPoint(point);
            float scale=Mathf.Min(Vector2.Distance(mapped,MappedPoint(point+Vector2.right)),Vector2.Distance(mapped,MappedPoint(point+Vector2.up)));
            return PhysicalPointerHit.Accept(eye,Part(part),shapes[0],surfaces,mapped,44*scale,shapes.ToArray(),controls.Keys.Select(Part));
        }
        public float LeverDelta(Vector2 movement){var axis=ScreenPoint(LeverPoint(1))-ScreenPoint(LeverPoint(0));return Vector2.Dot(movement,axis)/Mathf.Max(1,axis.sqrMagnitude);}
        public Vector2 LeverMovement(float delta)=>(ScreenPoint(LeverPoint(1))-ScreenPoint(LeverPoint(0)))*delta;
        public bool OnScreen(string part)
        {
            if(!controls.TryGetValue(part,out var shapes))return false;
            foreach(var shape in shapes){var b=shape.bounds;for(int i=0;i<8;i++){var p=eye.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0||p.x<0||p.x>1||p.y<0||p.y>1)return false;}}return true;
        }
        public void Render(){Refresh();eye?.Render();}void Update(){if(!TesterPresentationPause.IsPaused(this))Refresh();}
        void OnDestroy(){if(eye!=null)eye.targetTexture=null;if(texture!=null){texture.Release();RoomStage.Dispose(texture);}RoomStage.Dispose(root);foreach(var m in owned)RoomStage.Dispose(m);}
    }
}
