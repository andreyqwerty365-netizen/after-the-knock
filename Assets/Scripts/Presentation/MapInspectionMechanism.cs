using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed class MapInspectionMechanism : MonoBehaviour
    {
        public Transform Clip,First,Second,Marker;public Collider SheetPlane;
        public Light InspectionLight;public bool Previewing;
        public readonly List<Collider> Surfaces=new List<Collider>();
        public readonly Dictionary<string,Vector3> Destinations=new Dictionary<string,Vector3>{{"boardwalk",new Vector3(.24f,.022f,.21f)},{"service_hatch",new Vector3(-.24f,.022f,-.22f)}};
        readonly List<Material> materials=new List<Material>();readonly List<Mesh> meshes=new List<Mesh>();
        Transform routeMarks;float clip,first,second,clipTarget,firstTarget,secondTarget;string route="";bool known,markerPreview,storyContext;Vector3 markerHome=new Vector3(0,.035f,-.48f);
        public bool RoutesVisible=>routeMarks!=null&&routeMarks.gameObject.activeInHierarchy;
        public static MapInspectionMechanism Install(Transform parent)
        {
            var root=new GameObject("Folding route map inspection");root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,-30,0);var m=root.AddComponent<MapInspectionMechanism>();
            var desk=ShelterSurfaceMaterials.Create("wood",new Color(.48f,.39f,.27f),3);m.materials.Add(desk);m.Box(root.transform,"Existing wood planning board",new Vector3(0,-.026f,0),new Vector3(1.23f,.05f,1.40f),desk);
            var paper=m.Material("Map / existing cropped artwork",new Color(.94f,.90f,.80f),.05f);paper.mainTexture=Resources.Load<Texture2D>("Art/Textures/noticeboard");
            var back=m.Material("Map / aged paper reverse",new Color(.64f,.56f,.41f),0);var metal=ShelterSurfaceMaterials.Create("metal",new Color(.50f,.46f,.35f),4);m.materials.Add(metal);metal.SetFloat("_Metallic",.30f);
            var red=m.Material("Map / brass route marker",new Color(.65f,.22f,.10f),.22f);var ink=m.Material("Map / ink route lines",new Color(.12f,.075f,.025f),0);
            var center=m.Group(root.transform,"Stationary map center",new Vector3(0,.003f,0));m.Leaf(center,-.15f,.15f,1f/3,2f/3,paper,back);
            m.First=m.Group(root.transform,"Map first left fold",new Vector3(-.15f,.018f,0));m.Leaf(m.First,-.30f,0,0,1f/3,paper,back);
            m.Second=m.Group(root.transform,"Map second right fold",new Vector3(.15f,.009f,0));m.Leaf(m.Second,0,.30f,2f/3,1,paper,back);
            m.Clip=m.Group(root.transform,"Map sliding metal clip",new Vector3(.07f,.032f,-.46f));m.Box(m.Clip,"Map clip upper plate",Vector3.zero,new Vector3(.095f,.009f,.045f),metal);m.Box(m.Clip,"Map clip curved end",new Vector3(.04f,-.008f,0),new Vector3(.010f,.019f,.045f),metal);m.Box(m.Clip,"Map clip finger rib",new Vector3(-.02f,.008f,0),new Vector3(.014f,.01f,.043f),metal);
            m.Marker=m.Group(root.transform,"Map movable route marker",m.markerHome);var disk=m.Sphere(m.Marker,"Map marker base",Vector3.zero,new Vector3(.055f,.010f,.055f),metal);m.Sphere(m.Marker,"Map marker red grip",new Vector3(0,.019f,0),new Vector3(.030f,.035f,.030f),red);
            m.routeMarks=m.Group(root.transform,"Known route annotations",Vector3.zero);
            foreach(var entry in m.Destinations)
            {
                var goal=m.Group(m.routeMarks,entry.Key+" map destination",entry.Value);m.Ring(goal,ink);m.Words(goal,entry.Key=="boardwalk"?"НАСТИЛ":"ЛАЗ",new Vector3(-.060f,.003f,.085f));
                var line=m.Group(m.routeMarks,"Ink route "+entry.Key,Vector3.zero).gameObject.AddComponent<LineRenderer>();line.sharedMaterial=ink;line.useWorldSpace=false;line.positionCount=4;line.startWidth=line.endWidth=.0023f;line.SetPositions(new[]{new Vector3(0,.02f,-.43f),new Vector3(entry.Value.x*.25f,.02f,-.34f),new Vector3(entry.Value.x*.7f,.02f,entry.Value.z-.08f),entry.Value});line.generateLightingData=true;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var plane=root.AddComponent<BoxCollider>();plane.center=new Vector3(0,.01f,0);plane.size=new Vector3(.90f,.01f,1.10f);plane.isTrigger=true;m.SheetPlane=plane;
            MainBreakerMechanism.ControlShape(m.First,.001f);MainBreakerMechanism.ControlShape(m.Second,.001f);MainBreakerMechanism.ControlShape(m.Clip,.002f);MainBreakerMechanism.ControlShape(m.Marker,.002f);
            var lamp=m.Group(root.transform,"Map reading spotlight",new Vector3(-.35f,1.4f,-.40f));lamp.LookAt(root.transform.position);m.InspectionLight=lamp.gameObject.AddComponent<Light>();m.InspectionLight.type=LightType.Spot;m.InspectionLight.renderMode=LightRenderMode.ForcePixel;m.InspectionLight.range=4;m.InspectionLight.spotAngle=80;m.InspectionLight.intensity=2;m.InspectionLight.color=new Color(1,.95f,.85f);m.InspectionLight.shadows=LightShadows.Soft;m.InspectionLight.shadowBias=.005f;m.InspectionLight.shadowNormalBias=.01f;m.Render();return m;
        }
        Material Material(string name,Color color,float shine){var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",shine);materials.Add(m);return m;}
        Transform Group(Transform parent,string name,Vector3 p){var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        Transform Box(Transform parent,string name,Vector3 p,Vector3 scale,Material material){var t=Group(parent,name,p);var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name+" surface";go.transform.SetParent(t,false);go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;Surfaces.Add(go.GetComponent<Collider>());return t;}
        Transform Sphere(Transform parent,string name,Vector3 p,Vector3 scale,Material material){var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;Surfaces.Add(go.GetComponent<Collider>());return go.transform;}
        void Leaf(Transform parent,float left,float right,float u0,float u1,Material front,Material back)
        {
            Surface(parent,"Map printed face",left,right,.001f,u0,u1,front,false);Surface(parent,"Map paper reverse",left,right,-.001f,u0,u1,back,true);
        }
        void Surface(Transform parent,string name,float left,float right,float y,float u0,float u1,Material material,bool reverse)
        {
            var mesh=new Mesh{name=name+" CPU readable"};mesh.vertices=new[]{new Vector3(left,y,-.55f),new Vector3(left,y,.55f),new Vector3(right,y,.55f),new Vector3(right,y,-.55f)};
            mesh.uv=new[]{new Vector2(.27f+.62f*u0,.18f),new Vector2(.27f+.62f*u0,.82f),new Vector2(.27f+.62f*u1,.82f),new Vector2(.27f+.62f*u1,.18f)};mesh.triangles=reverse?new[]{0,2,1,0,3,2}:new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
            var part=Group(parent,name,Vector3.zero);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;var shape=part.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh;Surfaces.Add(shape);
        }
        void Ring(Transform parent,Material material)
        {var line=parent.gameObject.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;line.loop=true;line.positionCount=40;line.startWidth=line.endWidth=.003f;for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;line.SetPosition(i,new Vector3(Mathf.Cos(a)*.060f,0,Mathf.Sin(a)*.060f));}line.generateLightingData=true;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        void Words(Transform parent,string text,Vector3 p){var t=Group(parent,"Printed route "+text,p);t.localRotation=Quaternion.Euler(90,0,0);var label=t.gameObject.AddComponent<TextMesh>();label.font=Resources.Load<Font>("Fonts/RobotoSlab")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=64;label.characterSize=.0018f;label.color=new Color(.09f,.045f,.012f);label.anchor=TextAnchor.UpperLeft;label.text=text;t.GetComponent<Renderer>().sharedMaterial=label.font.material;}
        public void SetState(Dictionary<string,object> state,bool immediate=false)
        {if(Previewing)return;clipTarget=(float)D.F(state,"clip");firstTarget=(float)D.F(state,"first");secondTarget=(float)D.F(state,"second");route=D.S(state,"route");if(immediate){clip=clipTarget;first=firstTarget;second=secondTarget;}markerPreview=false;Render();}
        public void SetRoutesKnown(bool value){known=value;Render();}
        public void SetStoryContext(bool value)
        {
            if(storyContext==value)return;storyContext=value;
            Destinations.Clear();Destinations.Add(value?"upper_trail":"boardwalk",new Vector3(.24f,.022f,.21f));Destinations.Add(value?"unchecked_supports":"service_hatch",new Vector3(-.24f,.022f,-.22f));
            int index=0;foreach(var entry in Destinations)
            {
                var goal=routeMarks.GetChild(index*2);goal.name=entry.Key+" map destination";var label=goal.GetComponentInChildren<TextMesh>();
                label.text=value?(entry.Key=="upper_trail"?"ВЕРХНЯЯ ТРОПА":"ОПОРЫ НЕ ПРОВЕРЕНЫ"):(entry.Key=="boardwalk"?"НАСТИЛ":"ЛАЗ");label.characterSize=value?.00095f:.0018f;
                routeMarks.GetChild(index*2+1).name="Ink route "+entry.Key;index++;
            }
            Render();
        }
        public void Preview(string part,float value){if(part=="clip")clip=value;else if(part=="first")first=value;else second=value;Render();}
        public float PhysicalValue(string part)=>part=="clip"?clip:part=="first"?first:second;
        public void PreviewMarker(Vector3 local){markerPreview=true;Marker.localPosition=new Vector3(Mathf.Clamp(local.x,-.48f,.48f),.035f,Mathf.Clamp(local.z,-.55f,.55f));}
        public string RouteAt(Vector3 local){foreach(var pair in Destinations)if(Vector2.Distance(new Vector2(local.x,local.z),new Vector2(pair.Value.x,pair.Value.z))<=.105f)return pair.Key;return "";}
        void Update(){if(TesterPresentationPause.IsPaused(this)||Previewing)return;float step=Time.unscaledDeltaTime*4;clip=Mathf.MoveTowards(clip,clipTarget,step);first=Mathf.MoveTowards(first,firstTarget,step);second=Mathf.MoveTowards(second,secondTarget,step);Render();}
        void Render(){if(Clip==null)return;Clip.localPosition=new Vector3(.07f+clip*.45f,.022f,-.46f);First.localPosition=new Vector3(-.15f,Mathf.Lerp(.018f,.003f,first),0);Second.localPosition=new Vector3(.15f,Mathf.Lerp(.009f,.003f,second),0);First.localRotation=Quaternion.Euler(0,0,-180*(1-first));Second.localRotation=Quaternion.Euler(0,0,180*(1-second));bool ready=clip>=.95f&&first>=.95f&&second>=.95f;routeMarks.gameObject.SetActive(known&&ready);Marker.gameObject.SetActive(known&&ready);if(!markerPreview)Marker.localPosition=Destinations.TryGetValue(route,out var position)?new Vector3(position.x,.035f,position.z):markerHome;}
        void OnDestroy(){foreach(var mesh in meshes)Release(mesh);foreach(var mat in materials)Release(mat);}
        static void Release(Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
    }
}
