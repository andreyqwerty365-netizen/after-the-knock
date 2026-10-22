using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Full resolution bunker close-up. Saved hand movements drive real geometry.</summary>
    public sealed class BunkerPrologueStage:MonoBehaviour
    {
        const int Layer=26;GameObject root;RenderTexture texture;Camera eye;Transform knob;BunkerDoorAssembly door;
        readonly List<Material> materials=new List<Material>();
        Func<Dictionary<string,object>> flags;int scene;
        public Transform Wheel=>door.Wheel;public Transform Bar=>door.Bar;public Transform Pin=>door.Pin;public Camera Eye=>eye;
        public Transform TuningDial=>knob;public BunkerDoorAssembly Door=>door;
        public void Configure(RawImage surface,Func<Dictionary<string,object>> progress,int index)
        {
            flags=progress;scene=index;root=new GameObject("Bunker physical stage");root.transform.position=new Vector3(2400,10,2400);
            var concrete=Mat("Bunker concrete",new Color(.42f,.44f,.42f),"concrete",0,.12f);
            var steel=Mat("Hatch worn steel",new Color(.56f,.59f,.57f),"metal",.32f,.37f);
            var dark=Mat("Door gasket",new Color(.035f,.04f,.037f),"",.1f,.14f);
            var brass=Mat("Latch pin brass",new Color(.66f,.46f,.22f),"",.35f,.35f);
            if(index==0)Box("Back concrete",new Vector3(0,1.65f,.35f),new Vector3(7,3.4f,.4f),concrete);
            Box("Floor",new Vector3(0,-.09f,-1),new Vector3(7,.2f,7),concrete);
            Box("Left side",new Vector3(-3,1.5f,-1),new Vector3(.3f,3,4),concrete);
            Box("Right side",new Vector3(3,1.5f,-1),new Vector3(.3f,3,4),concrete);
            if(index==1)
            {
                var darkerSteel=Mat("Vault mechanism steel",new Color(.44f,.47f,.45f),"metal",.28f,.30f);
                var hingeSteel=Mat("Vault hinge steel",new Color(.32f,.35f,.33f),"metal",.25f,.25f);
                door=BunkerDoorAssembly.Build(root.transform,steel,brass,Layer,darkerSteel,hingeSteel);CloseFrameWall(concrete);
            }
            var pipe=Box("Overhead service pipe",new Vector3(0,3.08f,-.6f),new Vector3(6,.09f,.09f),steel);
            var timber=Mat("Aged radio shelf",new Color(.76f,.72f,.61f),"wood",0,.18f);
            Box("Radio timber shelf",new Vector3(1.69f,1.03f,-1.34f),new Vector3(1.47f,.075f,.69f),timber);
            foreach(float x in new[]{1.12f,2.25f})Box("Steel shelf bracket",new Vector3(x,.89f,-1.13f),new Vector3(.035f,.26f,.40f),steel);
            var tools=Resources.Load<GameObject>("Environment/PolyHaven/metal_toolbox");
            if(tools!=null){var toolbox=Instantiate(tools,root.transform);toolbox.name="Stored battered toolbox";toolbox.transform.localPosition=new Vector3(1.55f,.012f,-.06f);toolbox.transform.localScale=Vector3.one*.70f;}
            var radioPrefab=Resources.Load<GameObject>("Environment/PolyHaven/vintage_radio_transceiver");
            if(radioPrefab!=null)
            {
                var radio=Instantiate(radioPrefab,root.transform);radio.name="Bunker emergency radio";radio.transform.localPosition=Vector3.zero;radio.transform.localRotation=Quaternion.Euler(0,180,0);
                var renderers=radio.GetComponentsInChildren<Renderer>();Bounds b=renderers[0].bounds;foreach(var renderer in renderers)b.Encapsulate(renderer.bounds);
                float size=.87f/Mathf.Max(.001f,b.size.x);radio.transform.localScale*=size;
                b=renderers[0].bounds;foreach(var renderer in renderers)b.Encapsulate(renderer.bounds);
                radio.transform.position+=root.transform.position+new Vector3(1.69f,1.085f,-1.34f)-new Vector3(b.center.x,b.min.y,b.center.z);
            }
            foreach(var child in root.GetComponentsInChildren<Transform>())
                if(child.name=="vintage_radio_transceiver_dial")
                {
                    var renderer=child.GetComponent<Renderer>();knob=new GameObject("Physical radio tuning spindle").transform;
                    knob.SetParent(root.transform,false);knob.position=renderer.bounds.center;child.SetParent(knob,true);
                    Box("Tuning grip index",new Vector3(0,.037f,-.017f),new Vector3(.007f,.015f,.004f),brass,knob);
                    break;
                }
            foreach(var child in root.GetComponentsInChildren<Transform>())child.gameObject.layer=Layer;
            var cameraObject=new GameObject("Bunker close-up camera");cameraObject.transform.SetParent(root.transform,false);eye=cameraObject.AddComponent<Camera>();
            eye.cullingMask=1<<Layer;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.015f,.019f,.018f);eye.nearClipPlane=.05f;eye.farClipPlane=25;eye.fieldOfView=40;
            eye.transform.localPosition=index==0?new Vector3(1.2f,1.55f,-3.45f):new Vector3(-.3f,1.6f,-4.6f);
            eye.transform.LookAt(root.transform.TransformPoint(index==0?new Vector3(2.06f,1.29f,-1.35f):new Vector3(.05f,1.42f,-.14f)));
            Light("Caged lamp",new Vector3(.1f,2.9f,-1.1f),new Color(1,.81f,.62f),1.9f,6);
            Light("Cold service light",new Vector3(-1.4f,1.6f,-2.25f),new Color(.49f,.66f,.81f),2.8f,5);
            if(index==1)Light("Reflected bunker light",new Vector3(1.4f,1.8f,-2.3f),new Color(.76f,.80f,.82f),1.25f,4,false);
            texture=new RenderTexture(Mathf.Clamp(Screen.width,1280,2560),Mathf.Clamp(Screen.height,720,1440),24){name="Full resolution bunker",antiAliasing=2};texture.Create();eye.targetTexture=texture;surface.texture=texture;
            Update();
        }
        Material Mat(string name,Color color,string surface,float metal,float smooth)
        {
            var m=surface=="concrete"?BasementConcreteMaterials.Create(color,.38f):surface=="metal"?ArtecMetalMaterials.Create(color,.65f):surface.Length>0?ShelterSurfaceMaterials.Create(surface,color,.65f):new Material(Shader.Find("Standard")){name=name,color=color};
            m.name=name;
            if(surface=="metal")
            {
                var shader=Resources.Load<Shader>("Shaders/VaultMetal");if(shader==null)throw new InvalidOperationException("Missing vault metal shader");
                var diffuse=m.GetTexture("_MainTex");var roughness=m.GetTexture("_RoughnessMap");var occlusion=m.GetTexture("_OcclusionMap");
                m.shader=shader;m.SetColor("_Color",color);m.SetTexture("_MainTex",diffuse);m.SetTexture("_RoughnessMap",roughness);m.SetTexture("_OcclusionMap",occlusion);
                m.SetFloat("_WorldScale",.9f);m.SetFloat("_AlbedoDetailStrength",.8f);m.SetFloat("_OcclusionStrength",.35f);
            }
            if(surface.Length==0||surface=="metal"){m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",smooth);}
            materials.Add(m);return m;
        }
        GameObject Box(string name,Vector3 position,Vector3 size,Material material,Transform parent=null)
        {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent??root.transform,false);o.transform.localPosition=position;o.transform.localScale=size;o.layer=Layer;o.GetComponent<Renderer>().sharedMaterial=material;RoomStage.Dispose(o.GetComponent<Collider>());return o;}
        void CloseFrameWall(Material concrete)
        {
            var frame=root.transform.Find("CC0 vault door by tbbk/Downloaded circular frame");var renderers=frame.GetComponentsInChildren<Renderer>();
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            var min=root.transform.InverseTransformPoint(bounds.min);var max=root.transform.InverseTransformPoint(bounds.max);float z=(min.z+max.z)*.5f,depth=Mathf.Max(.25f,max.z-min.z);
            Box("Wall beside vault / left",new Vector3((-3.5f+min.x)*.5f,1.7f,z),new Vector3(min.x+3.52f,3.4f,depth),concrete);
            Box("Wall beside vault / right",new Vector3((3.5f+max.x)*.5f,1.7f,z),new Vector3(3.52f-max.x,3.4f,depth),concrete);
            if(max.y<3.4f)Box("Wall above vault",new Vector3((min.x+max.x)*.5f,(max.y+3.4f)*.5f,z),new Vector3(max.x-min.x+.02f,3.42f-max.y,depth),concrete);
            if(min.y>0)Box("Vault threshold",new Vector3((min.x+max.x)*.5f,min.y*.5f,z),new Vector3(max.x-min.x+.02f,min.y+.02f,depth),concrete);
        }
        void Light(string name,Vector3 position,Color color,float intensity,float range,bool shadows=true)
        {var o=new GameObject(name);o.transform.SetParent(root.transform,false);o.transform.localPosition=position;var light=o.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.renderMode=LightRenderMode.ForcePixel;light.shadows=shadows?LightShadows.Soft:LightShadows.None;light.shadowBias=.008f;light.shadowNormalBias=.015f;light.shadowResolution=UnityEngine.Rendering.LightShadowResolution.VeryHigh;light.cullingMask=1<<Layer;}
        void Update()
        {
            if(flags==null)return;var f=flags();door?.Update(f,Time.unscaledDeltaTime);
            if(knob!=null)knob.localRotation=Quaternion.Euler(0,0,-(float)D.F(f,"opening_prologue_tuning",.22)*720);
            if(scene==1&&eye!=null)
            {
                float pull=Mathf.Clamp01((float)D.F(f,"opening_door_angle")/65f);
                // Step back as the heavy leaf swings towards the player.
                eye.transform.localPosition=Vector3.Lerp(eye.transform.localPosition,new Vector3(-.3f,1.6f,-4.6f-.6f*pull),Mathf.Min(1,Time.unscaledDeltaTime*8));
                eye.fieldOfView=40+10*pull;eye.transform.LookAt(root.transform.TransformPoint(new Vector3(.05f,1.42f,-.14f)));
            }

        }
        public void Render(){if(eye!=null)eye.Render();}
        void OnDestroy()
        {if(eye!=null)eye.targetTexture=null;if(texture!=null){texture.Release();RoomStage.Dispose(texture);}RoomStage.Dispose(root);foreach(var m in materials)RoomStage.Dispose(m);}
    }
    public sealed class PrologueArrivalCamera:MonoBehaviour
    {
        Camera arrivalEye;RenderTexture texture;
        public Camera Eye=>arrivalEye;
        public void Configure(Camera source,RawImage surface)
        {var o=new GameObject("Arrival corridor camera");o.transform.SetParent(source.transform.parent,false);arrivalEye=o.AddComponent<Camera>();arrivalEye.CopyFrom(source);arrivalEye.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);arrivalEye.enabled=true;texture=new RenderTexture(Mathf.Clamp(Screen.width,1280,2560),Mathf.Clamp(Screen.height,720,1440),24){name="Arrival in actual manor",antiAliasing=2};texture.Create();arrivalEye.targetTexture=texture;surface.texture=texture;}
        public void Render(){arrivalEye?.Render();}
        void OnDestroy(){if(arrivalEye!=null){arrivalEye.targetTexture=null;RoomStage.Dispose(arrivalEye.gameObject);}if(texture!=null){texture.Release();RoomStage.Dispose(texture);}}
    }
}
