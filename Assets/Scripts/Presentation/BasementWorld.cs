using System;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Continuous cellar reached around a corner and down sixteen real steps.</summary>
    public sealed class BasementWorld : MonoBehaviour
    {
        public const float Floor=-2.72f;
        public Light Bulb {get;private set;}
        public bool SwitchOn {get;private set;}=true;
        public bool HasPower {get;private set;}=true;
        public bool IsDark=>!HasPower||!SwitchOn||!lightingEnabled;
        public Transform Reserve {get;private set;}
        public ToolboxMechanism Toolbox {get;private set;}
        CorridorWorld world;Material concrete,iron,wood,grime,lampGlass;float exposure,nextFailure=28,flutterUntil;
        bool wrenchOwned;float normalDarkVisibility=1.05f;bool visibilityCaptured;
        bool poweredBefore=true;bool outagePending;bool lightingEnabled=true;
        AtmosphericLightDust lightDust;
        public static BasementWorld Build(CorridorWorld owner)
        {
            var go=new GameObject("Walkable basement");go.transform.SetParent(owner.transform,false);var cellar=go.AddComponent<BasementWorld>();cellar.world=owner;cellar.Create();PolyHavenProps.Install(cellar.transform,"basement",0);ReadyEnvironmentProps.InstallBasement(cellar);cellar.BindVisibleEquipment();return cellar;
        }
        void Create()
        {
            concrete=BasementConcreteMaterials.Create();
            iron=ShelterSurfaceMaterials.Create("metal",new Color(.43f,.45f,.44f),.80f);
            iron.SetFloat("_Metallic",.22f);iron.SetFloat("_RoughnessScale",1.35f);
            wood=ShelterSurfaceMaterials.Create("wood",new Color(.54f,.50f,.43f),.65f);
            grime=Plain("Damp staining",new Color(.12f,.14f,.13f));grime.SetFloat("_Glossiness",.28f);
            // The imported hall owns z=2.97..3.19; concrete begins behind its rear
            // face, so it cannot project through the plaster or cover the doorway.
            // The floor joins the existing hall slab at z=3.10 without coplanar faces.
            Box("Turn landing",new Vector3(1.65f,-.10f,4.05f),new Vector3(5.2f,.20f,1.90f),concrete);
            Box("Turn outer wall",new Vector3(-1.04f,1.36f,4.14f),new Vector3(.20f,2.72f,1.90f),concrete);
            Box("Turn back wall",new Vector3(.6f,1.36f,5.07f),new Vector3(3.25f,2.72f,.18f),concrete);
            Box("Turn front wall",new Vector3(2.675f,1.36f,3.28f),new Vector3(3.55f,2.72f,.18f),concrete);
            Box("Turn east wall",new Vector3(4.25f,1.36f,4.14f),new Vector3(.20f,2.72f,1.90f),concrete);
            Box("Turn ceiling",new Vector3(1.65f,2.80f,4.14f),new Vector3(5.3f,.18f,1.90f),concrete);
            var trace=Plain("Faded escape paint",new Color(.22f,.30f,.30f));trace.EnableKeyword("_EMISSION");trace.SetColor("_EmissionColor",new Color(.018f,.032f,.029f));
            for(int i=0;i<16;i++)
            {
                float top=-(i+1)*.17f,z=4.90f+i*.28f;
                Box("Concrete stair "+(i+1),new Vector3(3.25f,top-.11f,z+.14f),new Vector3(1.8f,.22f,.28f),concrete);
                Box("Worn stair edge "+(i+1),new Vector3(3.25f,top+.004f,z+.045f),new Vector3(1.45f,.008f,.042f),trace,false);
                foreach(float x in new[]{2.27f,4.23f})Box("Stair enclosure",new Vector3(x,top+1.25f,z+.14f),new Vector3(.17f,2.7f,.28f),concrete);
                Box("Stair ceiling",new Vector3(3.25f,top+2.62f,z+.14f),new Vector3(2.04f,.13f,.28f),concrete);
            }
            Pipe("Stair handrail",new Vector3(4.1f,1.00f,4.70f),new Vector3(4.1f,Floor+1.0f,9.5f),.038f,iron);
            Box("Cellar slab",new Vector3(4.10f,Floor-.12f,12.20f),new Vector3(7.1f,.24f,5.9f),concrete);
            Box("Cellar ceiling",new Vector3(4.10f,.13f,12.25f),new Vector3(7.1f,.24f,5.8f),concrete);
            Box("Cellar left wall",new Vector3(.55f,Floor+1.4f,12.2f),new Vector3(.20f,2.8f,5.9f),concrete);
            Box("Cellar right wall",new Vector3(7.65f,Floor+1.4f,12.2f),new Vector3(.20f,2.8f,5.9f),concrete);
            Box("Cellar back wall",new Vector3(4.1f,Floor+1.4f,15.18f),new Vector3(7.3f,2.8f,.20f),concrete);
            Box("Cellar entry left",new Vector3(1.43f,Floor+1.4f,9.25f),new Vector3(1.74f,2.8f,.20f),concrete);
            Box("Cellar entry right",new Vector3(5.88f,Floor+1.4f,9.25f),new Vector3(3.40f,2.8f,.20f),concrete);
            foreach(float x in new[]{2.28f,4.22f})Box("Steel entry jamb",new Vector3(x,Floor+1.25f,9.29f),new Vector3(.08f,2.5f,.28f),iron);
            Box("Steel entry lintel",new Vector3(3.25f,Floor+2.53f,9.29f),new Vector3(2.02f,.12f,.28f),iron);
            // Water lines and stains provide detail without additional light sources.
            Pipe("Water riser",new Vector3(.78f,Floor+.12f,14.6f),new Vector3(.78f,-.2f,14.6f),.045f,iron);
            Pipe("Ceiling water line",new Vector3(.78f,-.23f,14.6f),new Vector3(7.45f,-.23f,14.6f),.045f,iron);
            Pipe("Cable to bulb",new Vector3(4.1f,-.05f,12f),new Vector3(4.1f,-.44f,12f),.011f,iron);
            // The photographed concrete already supplies damp variation. Opaque
            // primitive stain panels looked like black platforms under the bulb.
            BuildGenerator();BuildCabinet();BuildWorkbench();BuildPump();
            var control=Box("Porcelain light switch",new Vector3(4.31f,Floor+1.36f,9.43f),new Vector3(.20f,.29f,.12f),Plain("Porcelain",new Color(.48f,.51f,.50f)));Bind(control,"basement_switch");
            Box("Switch toggle",new Vector3(4.31f,Floor+1.36f,9.51f),new Vector3(.048f,.10f,.04f),iron);
            lampGlass=Plain("Bare bulb glass",new Color(.86f,.80f,.69f));lampGlass.EnableKeyword("_EMISSION");lampGlass.SetColor("_EmissionColor",new Color(.91f,.69f,.44f)*.55f);
            Sphere("Single bare bulb",new Vector3(4.1f,-.53f,12f),new Vector3(.12f,.18f,.12f),lampGlass);
            Cylinder("Bulb socket",new Vector3(4.1f,-.40f,12f),new Vector3(.05f,.05f,.05f),iron,false);
            var lightObject=new GameObject("Cellar / single bare bulb");lightObject.transform.SetParent(transform,false);lightObject.transform.localPosition=new Vector3(4.1f,-.64f,12f);
            Bulb=lightObject.AddComponent<Light>();Bulb.type=LightType.Point;Bulb.color=new Color(1f,.80f,.60f);Bulb.range=6.6f;Bulb.intensity=2.1f;Bulb.shadows=LightShadows.Soft;Bulb.renderMode=LightRenderMode.ForcePixel;Bulb.shadowBias=.02f;Bulb.shadowNormalBias=.04f;
            lightDust=AtmosphericLightDust.Install(Bulb,new Vector3(2.2f,1.8f,2.3f));
        }
        void BuildGenerator()
        {
            var engine=new GameObject("Cellar generator");engine.transform.SetParent(transform,false);engine.transform.localPosition=new Vector3(1.70f,Floor+.53f,11.3f);Bind(engine,"generator");
            foreach(float x in new[]{-.65f,.65f}){Part(engine,"Engine skid",new Vector3(x,-.43f,0),new Vector3(.10f,.12f,1.0f),iron);Part(engine,"Protective frame",new Vector3(x,.10f,0),new Vector3(.065f,1.1f,.065f),iron);}
            Part(engine,"Diesel housing",Vector3.zero,new Vector3(1.23f,.55f,.65f),Surface("Worn generator paint","V2_Rust",new Color(.27f,.33f,.33f)));
            Part(engine,"Fuel tank",new Vector3(0,.44f,0),new Vector3(1.16f,.23f,.68f),iron);
            for(int i=0;i<11;i++)Part(engine,"Radiator cooling fin",new Vector3(-.48f+i*.087f,.0f,-.343f),new Vector3(.035f,.42f,.018f),grime);
            var gauge=Part(engine,"Generator gauge",new Vector3(.67f,.14f,0),new Vector3(.06f,.20f,.24f),Plain("Faded gauge",new Color(.48f,.53f,.54f)));Bind(gauge,"generator");
            Pipe("Engine exhaust",new Vector3(1.15f,Floor+.6f,11.3f),new Vector3(1.15f,-.3f,11.3f),.05f,iron);
            Box("Loose oil can",new Vector3(1.2f,Floor+.15f,10.35f),new Vector3(.30f,.30f,.18f),iron);
        }
        void BuildCabinet()
        {
            var cabinet=new GameObject("Corner cabinet");cabinet.transform.SetParent(transform,false);cabinet.transform.localPosition=new Vector3(6.10f,Floor+1.09f,13.28f);
            Bind(cabinet,"basement_cabinet");
            Part(cabinet,"Cabinet body",Vector3.zero,new Vector3(1.60f,2.12f,.82f),wood);
            foreach(float x in new[]{-.40f,.40f})
            {Part(cabinet,"Closed cabinet door",new Vector3(x,0,-.44f),new Vector3(.76f,2.0f,.06f),wood);Part(cabinet,"Inset panel",new Vector3(x,0,-.48f),new Vector3(.57f,1.67f,.027f),iron);Part(cabinet,"Dull handle",new Vector3(x*.15f,-.07f,-.52f),new Vector3(.045f,.23f,.04f),iron);}
            foreach(float x in new[]{-.64f,.64f})Part(cabinet,"Cabinet foot",new Vector3(x,-1.08f,0),new Vector3(.10f,.18f,.54f),iron);
            var reserve=new GameObject("Screamer reserve");reserve.transform.SetParent(transform,false);reserve.transform.localPosition=new Vector3(7.08f,Floor+1.37f,14.08f);Reserve=reserve.transform;
        }
        void BuildWorkbench()
        {
            var bench=new GameObject("Damp workbench");bench.transform.SetParent(transform,false);bench.transform.localPosition=new Vector3(3.20f,Floor+.80f,14.45f);
            for(int i=0;i<4;i++)Part(bench,"Rough bench plank",new Vector3(0,0,-.29f+i*.19f),new Vector3(1.75f,.07f,.17f),wood);
            foreach(float x in new[]{-.73f,.73f})foreach(float z in new[]{-.26f,.26f})Part(bench,"Iron bench leg",new Vector3(x,-.41f,z),new Vector3(.055f,.77f,.055f),iron);
            Part(bench,"Tool drawer",new Vector3(0,-.14f,-.05f),new Vector3(1.35f,.19f,.48f),iron);
            var tools=Part(bench,"Old toolbox",new Vector3(-.37f,.17f,0),new Vector3(.57f,.25f,.35f),iron);Bind(tools,"basement_tools");
            Bind(Part(bench,"Wrench handle",new Vector3(.37f,.055f,-.1f),new Vector3(.31f,.018f,.045f),iron),"basement_wrench");
            Box("Weathered wooden stool",new Vector3(4.2f,Floor+.23f,13.7f),new Vector3(.38f,.46f,.36f),wood);
        }
        void BuildPump()
        {
            var pump=Box("Old water pump",new Vector3(.95f,Floor+.46f,14.52f),new Vector3(.55f,.9f,.50f),iron);Bind(pump,"pump");
            Sphere("Pump pressure vessel",new Vector3(1.52f,Floor+.56f,14.52f),new Vector3(.44f,.94f,.44f),iron);
            Pipe("Pump feed",new Vector3(.95f,Floor+.42f,14.52f),new Vector3(1.58f,Floor+.42f,14.52f),.045f,iron);
            var hatch=Box("Sealed technical hatch",new Vector3(5.05f,Floor+.76f,15.05f),new Vector3(.76f,1.35f,.12f),iron);Bind(hatch,"basement_hatch");
        }
        public void SetToolOwned(bool owned)
        {
            wrenchOwned=owned;bool imported=false;
            foreach(var child in GetComponentsInChildren<Transform>(true))if(child.name=="Poly Haven / combination_wrench")imported=true;
            foreach(var child in GetComponentsInChildren<Transform>(true))
                if(child.name=="Wrench handle"||child.name=="Poly Haven / combination_wrench")
                {
                    bool available=!owned&&(child.name!="Wrench handle"||!imported);
                    foreach(var renderer in child.GetComponentsInChildren<Renderer>(true))renderer.enabled=available;
                    foreach(var collider in child.GetComponentsInChildren<Collider>(true))collider.enabled=available;
                }
        }
        void BindVisibleEquipment()
        {
            Transform toolbox=null,wrench=null;
            foreach(var child in GetComponentsInChildren<Transform>(true)){if(child.name=="Poly Haven / metal_toolbox")toolbox=child;if(child.name=="Poly Haven / combination_wrench")wrench=child;}
            if(toolbox!=null&&wrench!=null)
            {
                foreach(var child in GetComponentsInChildren<Transform>(true))if(child.name=="Old toolbox"||child.name=="Wrench handle")foreach(var shape in child.GetComponentsInChildren<Collider>())shape.enabled=false;
                Toolbox=ToolboxMechanism.Install(toolbox,wrench);Bind(toolbox.gameObject,"basement_tools");
                Bind(wrench.gameObject,"basement_wrench");ToolboxMechanism.ControlShape(wrench);
            }
            var engine=transform.Find("Cellar generator");Bind(engine.gameObject,"generator");
            var imported=engine.Find("Ready model: portable_generator");
            if(imported!=null)foreach(var mesh in imported.GetComponentsInChildren<MeshFilter>())
            {
                if(mesh.sharedMesh==null)continue;var shape=mesh.GetComponent<MeshCollider>();if(shape==null)shape=mesh.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh.sharedMesh;shape.enabled=true;
            }
            PhysicalEquipmentInput.ControlShape(engine);
            var pump=transform.Find("Old water pump");
            var pumpPoint=pump.GetComponent<ShelterPoint>();pumpPoint.AttachVisual(pumpPoint.VisualRoot!=null?pumpPoint.VisualRoot:pump);
            var vessel=transform.Find("Pump pressure vessel");var waterPoint=vessel.gameObject.AddComponent<ShelterPoint>();waterPoint.Id="pump";waterPoint.AttachVisual(vessel);
            if(Toolbox==null)foreach(var child in GetComponentsInChildren<Transform>(true))if(child.name=="Poly Haven / combination_wrench")
            {
                Bind(child.gameObject,"basement_wrench");var shape=(BoxCollider)PhysicalEquipmentInput.ControlShape(child);
                shape.size=Vector3.Max(shape.size,new Vector3(.06f,.06f,.06f));
            }
            SetToolOwned(wrenchOwned);
        }
        public void SetPower(bool powered){HasPower=powered;if(powered&&!poweredBefore)SwitchOn=true;poweredBefore=powered;UpdateBulb();}
        public void SetElectricalLightEnabled(bool enabled){lightingEnabled=enabled;UpdateBulb();}
        public void SetSwitch(bool on){SwitchOn=on;outagePending=false;flutterUntil=TesterPresentationPause.Time(this)+.35f;nextFailure=exposure+UnityEngine.Random.Range(70f,110f);UpdateBulb();}
        public void ToggleSwitch(){SetSwitch(!SwitchOn);world.PlaySwitchSound();}
        public void ForceOutage(){SwitchOn=false;outagePending=false;flutterUntil=0;UpdateBulb();}
        void Update()
        {
            var optics=world.Eye.GetComponent<HorrorCameraEffect>();if(optics!=null){if(!visibilityCaptured){normalDarkVisibility=optics.DarkVisibility;visibilityCaptured=true;}optics.DarkVisibility=world.transform.InverseTransformPoint(world.Eye.transform.position).y<-.15f?Mathf.Max(normalDarkVisibility,2.6f):normalDarkVisibility;}
            if(world.InputEnabled&&world.Controller.transform.position.y<-1.7f&&HasPower&&SwitchOn&&lightingEnabled)
            {exposure+=Time.unscaledDeltaTime;if(!outagePending&&exposure>=nextFailure){flutterUntil=TesterPresentationPause.Time(this)+.9f;outagePending=true;}if(outagePending&&TesterPresentationPause.Time(this)>flutterUntil+.2f){SwitchOn=false;outagePending=false;flutterUntil=0;world.PlayBasementCreak(Reserve.position);}}
            UpdateBulb();
        }
        void UpdateBulb()
        {
            if(Bulb==null)return;float flicker=TesterPresentationPause.Time(this)<flutterUntil?(Mathf.Sin(TesterPresentationPause.Time(this)*22)>0?.13f:1):1;
            float power=HasPower&&SwitchOn&&lightingEnabled?1:0;float brightness=Mathf.Lerp(.70f,1.30f,GamePreferences.Get("image_brightness",.5f));Bulb.enabled=power>0;Bulb.intensity=2.4f*power*flicker*brightness;lampGlass.SetColor("_EmissionColor",new Color(.91f,.69f,.44f)*.55f*power*flicker*brightness);
            if(lightDust!=null)lightDust.SetPower(power>0&&flicker>.2f);
        }
        void Bind(GameObject go,string id){var p=go.GetComponent<ShelterPoint>()??go.AddComponent<ShelterPoint>();p.Id=id;world.Points[id]=p;}
        Material Surface(string name,string resource,Color tint){var source=Resources.Load<Material>("Environment/Rooms/Materials/"+resource);var m=source!=null?new Material(source):Plain(name,tint);m.name=name;m.color=tint;m.SetFloat("_Glossiness",.12f);return m;}
        Material Plain(string name,Color color){var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",.12f);return m;}
        GameObject Part(GameObject parent,string name,Vector3 p,Vector3 size,Material m){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent.transform,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=m;return go;}
        GameObject Box(string name,Vector3 p,Vector3 size,Material m,bool collision=true){var go=Part(gameObject,name,p,size,m);if(!collision)Remove(go.GetComponent<Collider>());return go;}
        void Sphere(string name,Vector3 p,Vector3 size,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=name;o.transform.SetParent(transform,false);o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;Remove(o.GetComponent<Collider>());o.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        void Cylinder(string name,Vector3 p,Vector3 size,Material m,bool collision=true){var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=name;o.transform.SetParent(transform,false);o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;if(!collision)Remove(o.GetComponent<Collider>());}
        void Pipe(string name,Vector3 start,Vector3 end,float radius,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=name;o.transform.SetParent(transform,false);o.transform.localPosition=(start+end)*.5f;o.transform.localRotation=Quaternion.FromToRotation(Vector3.up,end-start);o.transform.localScale=new Vector3(radius*2,(end-start).magnitude*.5f,radius*2);o.GetComponent<Renderer>().sharedMaterial=m;Remove(o.GetComponent<Collider>());}
        static void Remove(UnityEngine.Object o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
        void OnDestroy(){foreach(var m in new[]{concrete,iron,wood,grime,lampGlass})if(m!=null)Remove(m);}
    }
}
