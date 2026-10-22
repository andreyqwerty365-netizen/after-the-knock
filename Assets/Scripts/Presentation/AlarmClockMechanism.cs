using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class AlarmClockMechanism : MonoBehaviour
    {
        public Light InspectionLight;
        public Collider[] Surfaces { get; private set; }
        public float ActualLever { get; private set; }
        public float ActualSetting => Mathf.Repeat(actualSetting,1);
        public float Turn { get; private set; }
        public bool BellMoving { get; private set; }
        public Transform Hammer => parts["Hammer"];
        public bool IsSettled => !Application.isPlaying||Mathf.Abs(Turn-turn)<.002f&&Mathf.Abs(actualWind-Goal("wind"))<.002f&&Mathf.Abs(actualSetting-Goal("setting"))<.00084f&&Mathf.Abs(ActualLever-Goal("lever"))<.002f;
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly List<Material> materials=new List<Material>();
        Transform clock,windGrip;
        AlarmClockFace face;
        float wind,setting=.25f,lever,actualWind,actualSetting=.25f,turn,clockMinute,previousClock,bellClock;
        float previewValue;
        string previewPart;
        bool known;
        // The imported resting hammer touches the left bell; centre its travel inside the measured clear gap.
        float hammerCenter=-3f,swing=2.5f,actualHammer=-3f;
        public static AlarmClockMechanism Install(Transform parent,Font font)
        {
            var root=new GameObject("Alarm clock / physical bedside inspection");root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,-38,0);
            var actor=root.AddComponent<AlarmClockMechanism>();actor.Build();return actor;
        }
        void Build()
        {
            var prefab=Resources.Load<GameObject>("Environment/AlarmClock/clock");if(prefab==null)throw new InvalidOperationException("Run AlarmClockAssetImport.Build before opening the clock");
            clock=Instantiate(prefab,transform).transform;clock.name="Original rigid alarm clock parts";
            foreach(var part in clock.GetComponentsInChildren<Transform>(true))if(part.GetComponent<MeshFilter>()!=null)parts[part.name]=part;
            face=AlarmClockFace.Install(clock);
            // The rectangular rear loop is the clock's folding stand; winding uses its separate round head.
            var nickel=new Material(Shader.Find("Standard")){name="Winding head nickel grip",color=new Color(.55f,.52f,.45f)};nickel.SetFloat("_Metallic",.86f);nickel.SetFloat("_Glossiness",.5f);materials.Add(nickel);
            foreach(string name in new[]{"SettingWheelRight","SettingWheelLeft"})
            {
                var head=parts[name];head.localPosition+=Vector3.forward*.0047f;
                var stem=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stem.name=name+" fixed mounting stem";stem.transform.SetParent(clock,false);stem.transform.localPosition=new Vector3(head.localPosition.x,head.localPosition.y,.0535f);stem.transform.localRotation=Quaternion.Euler(90,0,0);stem.transform.localScale=new Vector3(.006f,.006f,.006f);stem.GetComponent<Renderer>().sharedMaterial=nickel;RoomStage.Dispose(stem.GetComponent<Collider>());stem.AddComponent<MeshCollider>().sharedMesh=stem.GetComponent<MeshFilter>().sharedMesh;
            }
            var grip=GameObject.CreatePrimitive(PrimitiveType.Cube);grip.name="Actual winding head wing grip";windGrip=grip.transform;windGrip.SetParent(parts["SettingWheelRight"],false);windGrip.localPosition=new Vector3(0,0,.0085f);windGrip.localScale=new Vector3(.026f,.006f,.003f);grip.GetComponent<Renderer>().sharedMaterial=nickel;
            var wood=ShelterSurfaceMaterials.Create("wood",new Color(.43f,.36f,.27f),2);materials.Add(wood);
            var wall=ShelterSurfaceMaterials.Create("wallpaper",new Color(.62f,.57f,.43f),1.2f);materials.Add(wall);
            Box("Bedside inspection tabletop",new Vector3(0,-.019f,0),new Vector3(1.12f,.038f,.70f),wood,true);
            Box("Bedroom inspection background",new Vector3(0,.40f,.46f),new Vector3(2.1f,1.7f,.04f),wall,false);
            Box("Bedroom inspection floor",new Vector3(0,-.72f,0),new Vector3(2.2f,.025f,2),wood,false);
            foreach(float x in new[]{-.45f,.45f})foreach(float z in new[]{-.24f,.24f})Box("Bedside inspection leg",new Vector3(x,-.36f,z),new Vector3(.035f,.68f,.035f),wood,false);
            Surfaces=GetComponentsInChildren<Collider>();
            var lamp=new GameObject("Clock detail light");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(-.28f,.64f,-.36f);InspectionLight=lamp.AddComponent<Light>();InspectionLight.type=LightType.Point;InspectionLight.intensity=1.6f;InspectionLight.range=1.8f;InspectionLight.color=new Color(1,.90f,.75f);InspectionLight.enabled=false;
            var fill=new GameObject("Clock rear controls fill");fill.transform.SetParent(lamp.transform,false);fill.transform.localPosition=new Vector3(.46f,-.36f,-.14f);var fillLight=fill.AddComponent<Light>();fillLight.type=LightType.Point;fillLight.intensity=1.4f;fillLight.range=1.8f;fillLight.color=new Color(.90f,.94f,1);
            previousClock=TesterPresentationPause.Time(this);RenderPose();
        }
        GameObject Box(string name,Vector3 position,Vector3 size,Material material,bool collision)
        {
            var node=GameObject.CreatePrimitive(PrimitiveType.Cube);node.name=name;node.transform.SetParent(transform,false);node.transform.localPosition=position;node.transform.localScale=size;node.GetComponent<Renderer>().sharedMaterial=material;if(!collision)RoomStage.Dispose(node.GetComponent<Collider>());return node;
        }
        public Transform Part(string part)=>part=="turn"?clock:parts[part=="wind"?"SettingWheelRight":part=="setting"?"SettingWheelLeft":part=="lever"?"Hook":part];
        public Collider ControlShape(string part)=>part=="wind"?windGrip.GetComponent<Collider>():parts[part=="turn"?"Body":part=="setting"?"SettingWheelLeft":part=="lever"?"Hook":part].GetComponent<MeshCollider>();
        public Collider[] ControlShapes(string part)=>Part(part).GetComponentsInChildren<Collider>();
        float Goal(string part)=>previewPart==part?previewValue:part=="wind"?wind:part=="setting"?setting:lever;
        static float Detent(float value)=>value>=.95f?1:value<=.05f?0:value;
        public void Apply(Dictionary<string,object> state,int minute,bool immediate=false)
        {
            wind=Detent((float)D.F(state,"wind"));float nextSetting=(float)D.F(state,"setting",.25);setting=setting+Mathf.DeltaAngle(setting*360,nextSetting*360)/360;lever=Detent((float)D.F(state,"lever"));clockMinute=minute;
            if(!known||immediate||!Application.isPlaying){actualWind=wind;actualSetting=setting;ActualLever=lever;Turn=turn;previewPart=null;RenderPose();}
            known=true;
        }
        public void PreviewPart(string part,float value)
        {
            if(previewPart==null)previousClock=TesterPresentationPause.Time(this);
            if(part=="turn")turn=Mathf.Clamp01(value);else{previewPart=part;previewValue=part=="setting"?value:Mathf.Clamp01(value);}
            if(!Application.isPlaying){if(part=="turn")Turn=turn;else if(part=="wind")actualWind=previewValue;else if(part=="setting")actualSetting=previewValue;else ActualLever=previewValue;RenderPose();}
        }
        public void CancelPreview(){if(previewPart=="setting")setting=previewValue;previewPart=null;}
        public void SetBell(bool enabled){BellMoving=enabled;}
        void Update()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-previousClock,0,.05f);previousClock=now;
            Turn=Mathf.MoveTowards(Turn,turn,dt*1.5f);actualWind=Mathf.MoveTowards(actualWind,Goal("wind"),dt*1.5f);
            actualSetting=Mathf.MoveTowards(actualSetting,Goal("setting"),dt*200/360);
            ActualLever=Mathf.MoveTowards(ActualLever,Goal("lever"),dt*2.7f);
            if(BellMoving)bellClock+=dt;
            actualHammer=Mathf.MoveTowards(actualHammer,hammerCenter+(BellMoving?Mathf.Sin(bellClock*Mathf.PI*24)*swing:0),dt*240);
            RenderPose();
        }
        void RenderPose()
        {
            clock.localRotation=Quaternion.Euler(0,-180*Turn,0);
            parts["SettingWheelRight"].localRotation=Quaternion.Euler(0,0,720*actualWind);
            parts["SettingWheelLeft"].localRotation=Quaternion.Euler(0,0,360*actualSetting);
            parts["Hook"].localRotation=Quaternion.Euler(0,-55*ActualLever,0);
            parts["Hammer"].localRotation=Quaternion.Euler(0,0,actualHammer);
            face.Set(clockMinute,actualSetting);
        }
        public bool CheckClearances()
        {
            var manifest=AlarmClockFace.ReadManifest();
            float indicatorZ=manifest.alarmHandPivot.z;
            float nearHand=parts["HourHand"].GetComponent<MeshFilter>().sharedMesh.vertices.Min(v=>v.z)+parts["HourHand"].localPosition.z;
            if(indicatorZ+.0003f>=nearHand-.004f||indicatorZ-.0003f<=-.0538f+.004f)return false;
            // Both rear heads are circular; their wing grip turns outside the original back shell.
            if(parts["SettingWheelRight"].localPosition.y-.014f<.010f)return false;
            float bodyBack=parts["Body"].GetComponent<MeshFilter>().sharedMesh.vertices.Max(v=>v.z)+parts["Body"].localPosition.z;
            if(parts["SettingWheelRight"].localPosition.z+windGrip.localPosition.z-.0015f<bodyBack+.001f)return false;
            foreach(var part in parts.Values)
            {
                var matrix=clock.worldToLocalMatrix*part.localToWorldMatrix;
                foreach(var vertex in part.GetComponent<MeshFilter>().sharedMesh.vertices)if(matrix.MultiplyPoint3x4(vertex).y<-.0001f)return false;
            }
            return true;
        }
        void OnDestroy(){foreach(var material in materials)RoomStage.Dispose(material);}
    }
}
