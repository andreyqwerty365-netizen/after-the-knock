using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class FuelInspectionMechanism : MonoBehaviour
    {
        public static Vector3 LocalAnchor=new Vector3(-.02f,.327f,-.08f);
        public const float ProbeStroke=.35f,ThreadLift=.015f;
        public Transform Cap,Grip,Probe;
        public readonly List<Collider> Surfaces=new List<Collider>();
        public bool Previewing;
        public Light InspectionLight {get;private set;}
        Transform twist,marks,wetZone;
        float cap,rod,capTarget,rodTarget,lastClock;
        bool hasFuel;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Material> materials=new List<Material>();
        Mesh cube,cylinder;
        const float ClosedProbeHeight=.067f;

        public static FuelInspectionMechanism Install(BasementWorld cellar)
        {
            if(cellar==null)return null;var engine=cellar.transform.Find("Cellar generator");if(engine==null)return null;
            var existing=engine.GetComponentInChildren<FuelInspectionMechanism>(true);if(existing!=null)return existing;
            var fuelTank=engine.Find("Fuel tank");var renderer=fuelTank==null?null:fuelTank.GetComponent<MeshRenderer>();if(renderer==null||renderer.sharedMaterial==null)renderer=engine.GetComponentInChildren<MeshRenderer>(true);if(renderer==null||renderer.sharedMaterial==null)return null;
            var root=Group(engine,"Fuel inspection assembly",LocalAnchor);var m=root.gameObject.AddComponent<FuelInspectionMechanism>();
            // Use solid visible generator meshes for occlusion, excluding its broad selection trigger.
            foreach(var shape in engine.GetComponentsInChildren<Collider>())
            {var surface=shape.GetComponent<MeshRenderer>();if(!shape.isTrigger&&surface!=null&&surface.enabled)m.Surfaces.Add(shape);}
            m.cube=m.Own(CubeMesh());m.cylinder=m.Own(TubeMesh(1,0,1));
            var steel=m.Clone(renderer.sharedMaterial,"Fuel inspection / existing metal PBR",new Color(.65f,.68f,.64f),.25f,1.5f);
            var black=new Material(Shader.Find("Standard")){name="Fuel inspection / matte rubber grip",color=new Color(.025f,.031f,.027f)};black.SetFloat("_Metallic",0);black.SetFloat("_Glossiness",.08f);m.materials.Add(black);
            var ink=m.Clone(renderer.sharedMaterial,"Fuel inspection / dipstick marks",new Color(.012f,.016f,.013f),0,1.15f);
            var wet=m.Clone(renderer.sharedMaterial,"Fuel inspection / wet fuel mark",new Color(.10f,.14f,.105f),.28f,.33f);
            var paint=m.Clone(renderer.sharedMaterial,"Fuel inspection / cap index",new Color(.76f,.61f,.24f),0,.85f);

            // The collar enters the measured model roof; only the neck rises above it.
            m.MeshPart(root,"Fuel neck mounting collar",new Vector3(0,.008f,0),m.Own(TubeMesh(.045f,.016f,.016f)),steel);
            m.MeshPart(root,"Fuel hollow filler neck",new Vector3(0,.037f,0),m.Own(TubeMesh(.034f,.016f,.049f)),steel);
            m.MeshPart(root,"Fuel neck rolled rim",new Vector3(0,.060f,0),m.Own(TubeMesh(.037f,.016f,.005f)),steel);
            m.Probe=Group(root,"Fuel complete dipstick assembly",new Vector3(0,ClosedProbeHeight,0));
            m.twist=Group(m.Probe,"Fuel dipstick twist pivot",Vector3.zero);
            m.Cap=Group(m.twist,"Fuel threaded cap",Vector3.zero);
            m.Cylinder(m.Cap,"Fuel cap metal disk",Vector3.zero,.057f,.012f,steel);
            for(int i=0;i<24;i++)
            {
                float angle=i*Mathf.PI*2/24;var notch=m.Box(m.Cap,"Fuel cap knurl",new Vector3(Mathf.Sin(angle)*.058f,0,Mathf.Cos(angle)*.058f),new Vector3(.010f,.013f,.007f),steel);
                notch.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
            }
            m.Box(m.Cap,"Fuel cap painted rotation index",new Vector3(.035f,.007f,0),new Vector3(.027f,.0015f,.006f),paint);
            // Separate sibling targets: the cap stays below the raised black grip.
            m.Grip=Group(m.twist,"Fuel raised black dipstick grip",Vector3.zero);
            foreach(float x in new[]{-.027f,.027f})
            {
                m.Box(m.twist,"Fuel grip steel attachment",new Vector3(x,.012f,0),new Vector3(.011f,.011f,.014f),steel);
                m.Box(m.Grip,"Fuel black grip leg",new Vector3(x,.042f,0),new Vector3(.014f,.050f,.020f),black);
            }
            m.Box(m.Grip,"Fuel black grip upper bar",new Vector3(0,.070f,0),new Vector3(.082f,.018f,.026f),black);
            m.Cylinder(m.twist,"Fuel metal measuring dipstick",new Vector3(0,-.134f,0),.006f,.26f,steel);
            m.marks=Group(m.twist,"Fuel readable dipstick divisions",Vector3.zero);
            for(int i=0;i<9;i++)m.Cylinder(m.marks,"Fuel dipstick scale division",new Vector3(0,-.244f+i*.025f,0),.00645f,i%2==0?.0018f:.0011f,ink);
            m.wetZone=Group(m.twist,"Fuel wet dipstick zone",Vector3.zero);
            m.Cylinder(m.wetZone,"Fuel dark wet measurement",new Vector3(0,-.219f,0),.00625f,.088f,wet);
            MainBreakerMechanism.ControlShape(m.Cap,.002f);MainBreakerMechanism.ControlShape(m.Grip,.002f);

            var lamp=Group(root,"Fuel inspection spot light",new Vector3(-.20f,.54f,-.63f));lamp.LookAt(root.TransformPoint(new Vector3(0,.18f,0)));
            m.InspectionLight=lamp.gameObject.AddComponent<Light>();m.InspectionLight.type=LightType.Spot;m.InspectionLight.renderMode=LightRenderMode.ForcePixel;m.InspectionLight.range=2.8f;m.InspectionLight.spotAngle=66;m.InspectionLight.intensity=1.6f;m.InspectionLight.color=new Color(.91f,.94f,.92f);m.InspectionLight.shadows=LightShadows.Soft;m.InspectionLight.shadowStrength=.65f;m.InspectionLight.shadowBias=.008f;m.InspectionLight.shadowNormalBias=.015f;m.InspectionLight.enabled=false;
            m.lastClock=TesterPresentationPause.Time(m);m.Render();return m;
        }
        public void SetState(Dictionary<string,object> snapshot,bool immediate=false)
        {
            if(Previewing)return;capTarget=Mathf.Clamp01((float)D.F(snapshot,"cap"));rodTarget=Mathf.Clamp01((float)D.F(snapshot,"rod"));hasFuel=D.B(snapshot,"has_fuel");
            if(immediate){cap=capTarget;rod=rodTarget;}Render();
        }
        public void Preview(string part,float value)
        {if(part=="cap")cap=capTarget=Mathf.Clamp01(value);else if(part=="rod")rod=rodTarget=Mathf.Clamp01(value);Render();}
        public float PhysicalValue(string part)=>part=="cap"?cap:part=="rod"?rod:0;
        void Update()
        {
            float clock=TesterPresentationPause.Time(this),delta=Mathf.Clamp(clock-lastClock,0,.1f);lastClock=clock;if(TesterPresentationPause.IsPaused(this))return;
            if(!Previewing){cap=Mathf.MoveTowards(cap,capTarget,delta*4);rod=Mathf.MoveTowards(rod,rodTarget,delta*4);}Render();
        }
        void Render()
        {
            if(Probe==null)return;Probe.localPosition=new Vector3(0,ClosedProbeHeight+rod*ProbeStroke,0);twist.localPosition=Vector3.up*(cap*ThreadLift);twist.localRotation=Quaternion.Euler(0,-360*cap,0);
            marks.gameObject.SetActive(rod>.02f);wetZone.gameObject.SetActive(hasFuel&&rod>.02f);
        }
        Material Clone(Material source,string name,Color color,float metallic,float roughness)
        {
            var material=new Material(source){name=name};material.SetColor("_Color",color);if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);
            if(material.HasProperty("_RoughnessScale"))material.SetFloat("_RoughnessScale",roughness);if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",1-roughness*.5f);
            if(material.HasProperty("_NormalStrength"))material.SetFloat("_NormalStrength",.18f);if(material.HasProperty("_AlbedoDetailStrength"))material.SetFloat("_AlbedoDetailStrength",.55f);if(material.HasProperty("_WorldScale"))material.SetFloat("_WorldScale",6f);materials.Add(material);return material;
        }
        Mesh Own(Mesh mesh){meshes.Add(mesh);return mesh;}
        Transform MeshPart(Transform parent,string name,Vector3 position,Mesh mesh,Material material)
        {
            var part=Group(parent,name,position);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            var shape=part.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh;Surfaces.Add(shape);return part;
        }
        Transform Cylinder(Transform parent,string name,Vector3 position,float radius,float height,Material material)
        {var part=MeshPart(parent,name,position,cylinder,material);part.localScale=new Vector3(radius,height,radius);return part;}
        Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {var part=MeshPart(parent,name,position,cube,material);part.localScale=size;return part;}
        static Transform Group(Transform parent,string name,Vector3 position)
        {var part=new GameObject(name).transform;part.SetParent(parent,false);part.localPosition=position;part.gameObject.layer=parent.gameObject.layer;return part;}
        static Mesh CubeMesh()
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();const float h=.5f;
            Quad(vertices,uv,triangles,new Vector3(h,-h,-h),new Vector3(h,h,-h),new Vector3(h,h,h),new Vector3(h,-h,h));
            Quad(vertices,uv,triangles,new Vector3(-h,-h,h),new Vector3(-h,h,h),new Vector3(-h,h,-h),new Vector3(-h,-h,-h));
            Quad(vertices,uv,triangles,new Vector3(-h,h,-h),new Vector3(-h,h,h),new Vector3(h,h,h),new Vector3(h,h,-h));
            Quad(vertices,uv,triangles,new Vector3(-h,-h,h),new Vector3(-h,-h,-h),new Vector3(h,-h,-h),new Vector3(h,-h,h));
            Quad(vertices,uv,triangles,new Vector3(h,-h,h),new Vector3(h,h,h),new Vector3(-h,h,h),new Vector3(-h,-h,h));
            Quad(vertices,uv,triangles,new Vector3(-h,-h,-h),new Vector3(-h,h,-h),new Vector3(h,h,-h),new Vector3(h,-h,-h));
            return Mesh("Fuel CPU-readable cube",vertices,uv,triangles);
        }
        static void Quad(List<Vector3> vertices,List<Vector2> uv,List<int> triangles,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int start=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        static Mesh TubeMesh(float outer,float inner,float height,int segments=48)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();float half=height*.5f;
            for(int side=0;side<(inner>0?2:1);side++)
            {
                int start=vertices.Count;float radius=side==0?outer:inner;
                for(int i=0;i<=segments;i++){float angle=i*Mathf.PI*2/segments;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;vertices.Add(direction-Vector3.up*half);vertices.Add(direction+Vector3.up*half);uv.Add(new Vector2((float)i/segments,0));uv.Add(new Vector2((float)i/segments,1));}
                for(int i=0;i<segments;i++){int a=start+i*2,b=a+1,c=a+2,d=a+3;if(side==0)triangles.AddRange(new[]{a,b,c,b,d,c});else triangles.AddRange(new[]{a,c,b,b,c,d});}
            }
            foreach(float y in new[]{half,-half})
            {
                int start=vertices.Count;
                if(inner>0)
                {
                    for(int i=0;i<=segments;i++){float angle=i*Mathf.PI*2/segments;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));vertices.Add(direction*outer+Vector3.up*y);vertices.Add(direction*inner+Vector3.up*y);uv.Add(new Vector2(direction.x,direction.z)*.5f+Vector2.one*.5f);uv.Add(new Vector2(direction.x,direction.z)*(inner/outer)*.5f+Vector2.one*.5f);}
                    for(int i=0;i<segments;i++){int a=start+i*2,b=a+1,c=a+2,d=a+3;if(y>0)triangles.AddRange(new[]{a,b,c,b,d,c});else triangles.AddRange(new[]{a,c,b,b,c,d});}
                }
                else
                {
                    vertices.Add(Vector3.up*y);uv.Add(Vector2.one*.5f);
                    for(int i=0;i<=segments;i++){float angle=i*Mathf.PI*2/segments;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));vertices.Add(direction*outer+Vector3.up*y);uv.Add(new Vector2(direction.x,direction.z)*.5f+Vector2.one*.5f);}
                    for(int i=0;i<segments;i++)if(y>0)triangles.AddRange(new[]{start,start+i+2,start+i+1});else triangles.AddRange(new[]{start,start+i+1,start+i+2});
                }
            }
            return Mesh("Fuel CPU-readable cylinder and hollow neck",vertices,uv,triangles);
        }
        static Mesh Mesh(string name,List<Vector3> vertices,List<Vector2> uv,List<int> triangles)
        {var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;}
        static void Release(Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        void OnDestroy(){foreach(var mesh in meshes)Release(mesh);foreach(var material in materials)Release(material);}
    }
    public sealed partial class CorridorWorld
    {
        public FuelInspectionMechanism FuelInspection {get;private set;}
        public void SyncFuelInspection(Dictionary<string,object> snapshot)
        {
            bool enabled=D.B(snapshot,"enabled");if(enabled&&FuelInspection==null&&Basement!=null)
            {
                FuelInspection=FuelInspectionMechanism.Install(Basement);if(FuelInspection==null)return;
                var point=FuelInspection.gameObject.AddComponent<ShelterPoint>();point.Id="fuel_inspection";Points[point.Id]=point;names[point.Id]="Бак и мерный щуп генератора";
            }
            if(FuelInspection!=null){FuelInspection.gameObject.SetActive(enabled);FuelInspection.SetState(snapshot,!Application.isPlaying);}
        }
    }
}
