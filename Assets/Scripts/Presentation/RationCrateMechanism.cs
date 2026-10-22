using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class RationCrateMechanism : MonoBehaviour
    {
        public Light InspectionLight;
        public float AnimationRate { get; private set; }=1;
        public Collider[] Surfaces { get; private set; }
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly Dictionary<string,Collider> shapes=new Dictionary<string,Collider>();
        readonly List<Material> materials=new List<Material>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly float[] actual=new float[3],goals=new float[3];
        readonly string[] bins=new string[3];
        readonly Transform[] packages=new Transform[3];
        readonly Vector3[] origins=new Vector3[3];
        readonly Dictionary<string,BoxCollider> trays=new Dictionary<string,BoxCollider>();
        readonly Dictionary<string,Renderer> trayFloors=new Dictionary<string,Renderer>();
        readonly Vector3 cratePosition=new Vector3(-.31f,0,0);
        Vector3 lidClosed,latchLeftClosed,latchRightClosed,dragPoint;
        Quaternion latchLeftRotation,latchRightRotation;
        Bounds bodyBounds;
        float previousClock,hoverHeight,packageFloor,lidTravel,guideTop;
        int held=-1;
        public int CarriedPackage=>held;
        string previewPart,hoverBin="";
        float previewValue;
        bool known;
        Material stockMaterial,rejectMaterial;
        public bool IsSettled
        {
            get
            {
                if(!Application.isPlaying)return true;
                if(held>=0)return false;
                for(int i=0;i<3;i++)if(Mathf.Abs(actual[i]-Goal(i))>.002f||Vector3.Distance(packages[i].localPosition,PackageGoal(i))>.001f)return false;
                return true;
            }
        }
        public static RationCrateMechanism Install(Transform parent,Font font)
        {
            var root=new GameObject("Ration crate / isolated physical workbench");root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,-34,0);
            var actor=root.AddComponent<RationCrateMechanism>();actor.Build(font);return actor;
        }
        void Build(Font font)
        {
            var prefab=Resources.Load<GameObject>("Environment/RationCrate/crate");
            if(prefab==null)throw new InvalidOperationException("Missing ready ration crate asset: run RationCrateAssetImport.Build");
            var wood=ShelterSurfaceMaterials.Create("wood",new Color(.46f,.40f,.30f),2);materials.Add(wood);
            var concrete=ShelterSurfaceMaterials.Create("concrete",new Color(.61f,.61f,.57f),1);materials.Add(concrete);
            var lining=Material("Packing insert",new Color(.36f,.32f,.22f),0,.10f);
            stockMaterial=Material("Intact food tray",new Color(.17f,.24f,.19f),.18f,.30f);
            rejectMaterial=Material("Damaged food tray",new Color(.30f,.17f,.13f),.18f,.30f);
            Box(transform,"Pantry workbench",new Vector3(.02f,-.025f,.14f),new Vector3(1.55f,.05f,1.1f),wood,true);
            Box(transform,"Pantry inspection backdrop",new Vector3(.02f,.55f,.78f),new Vector3(2.7f,2.5f,.04f),concrete,false);
            Box(transform,"Pantry floor",new Vector3(0,-.8f,0),new Vector3(3,.02f,2.5f),concrete,false);
            foreach(float x in new[]{-.66f,.67f})foreach(float z in new[]{-.32f,.58f})Box(transform,"Workbench leg",new Vector3(x,-.41f,z),new Vector3(.05f,.77f,.05f),wood,false);
            var crate=Instantiate(prefab,transform).transform;crate.name="Ready wooden ration crate / Poly Haven";crate.localPosition=cratePosition;
            foreach(var entry in new[]{new[]{"lid","Lid"},new[]{"latch_left","LatchLeft"},new[]{"latch_right","LatchRight"}})
            {
                var node=crate.GetComponentsInChildren<Transform>(true).Single(t=>t.name==entry[1]);parts[entry[0]]=node;
            }
            var body=crate.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Body");bodyBounds=LocalBounds(body,transform);
            lidClosed=parts["lid"].localPosition;latchLeftClosed=parts["latch_left"].localPosition;latchRightClosed=parts["latch_right"].localPosition;
            latchLeftRotation=parts["latch_left"].localRotation;latchRightRotation=parts["latch_right"].localRotation;
            lidTravel=bodyBounds.size.z+.035f;hoverHeight=Mathf.Max(.35f,bodyBounds.max.y+.12f);
            guideTop=LocalBounds(parts["lid"],transform).min.y+.022f;
            foreach(float x in new[]{cratePosition.x-.18f,cratePosition.x+.18f})
            {
                Box(transform,"Lid sliding support rail",new Vector3(x,guideTop-.008f,.42f),new Vector3(.025f,.016f,.44f),wood,true);
                Box(transform,"Lid support rear leg",new Vector3(x,(guideTop-.016f)*.5f,.59f),new Vector3(.025f,guideTop-.016f,.025f),wood,true);
            }
            packageFloor=bodyBounds.max.y-.071f;
            // The packing insert supports the cans close enough to the rim to inspect them.
            float insertBottom=bodyBounds.min.y+.0246211f;
            Box(transform,"Solid packing insert",new Vector3(cratePosition.x,(packageFloor+insertBottom)*.5f,0),new Vector3(.475f,packageFloor-insertBottom,.295f),lining,true);
            origins[0]=cratePosition+new Vector3(-.125f,packageFloor,-.077f);origins[1]=cratePosition+new Vector3(.125f,packageFloor,-.077f);origins[2]=cratePosition+new Vector3(0,packageFloor,.077f);
            for(int i=0;i<3;i++)
            {
                string asset=i==0?"ration_intact_a":i==1?"ration_intact_b":"ration_damaged";
                var ration=Resources.Load<GameObject>("Environment/RationCrate/"+asset);if(ration==null)throw new InvalidOperationException("Missing ready food asset: "+asset);
                var node=Instantiate(ration,transform).transform;node.name="Ration package "+i;node.localPosition=origins[i];node.localScale=Vector3.one*2;parts["package_"+i]=packages[i]=node;
                if(i==2)DamagedLabel(node);
            }
            Tray("stock",new Vector3(.34f,0,-.13f),new Vector2(.51f,.25f),stockMaterial,"В ЗАПАС",font);
            Tray("reject",new Vector3(.34f,0,.25f),new Vector2(.30f,.25f),rejectMaterial,"ОТДЕЛЬНО",font);
            var surfaces=new List<Collider>(GetComponentsInChildren<Collider>());
            foreach(var part in parts)
            {
                var colliders=part.Value.GetComponentsInChildren<MeshCollider>();
                if(colliders.Length==0)throw new InvalidOperationException("Ready physical source mesh has no collider: "+part.Key);
                shapes[part.Key]=colliders.OrderByDescending(c=>c.bounds.size.sqrMagnitude).First();
            }
            Surfaces=surfaces.ToArray();
            var lamp=new GameObject("Ration inspection light");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(-.20f,1.05f,-.48f);InspectionLight=lamp.AddComponent<Light>();InspectionLight.type=LightType.Point;InspectionLight.range=2.7f;InspectionLight.intensity=2.2f;InspectionLight.color=new Color(1,.91f,.77f);InspectionLight.enabled=false;
            previousClock=TesterPresentationPause.Time(this);RenderPose();
        }
        void Tray(string key,Vector3 position,Vector2 size,Material material,string label,Font font)
        {
            var node=new GameObject(key+" sorting tray").transform;node.SetParent(transform,false);node.localPosition=position;
            var floor=Box(node,"Tray floor",new Vector3(0,.009f,0),new Vector3(size.x,.018f,size.y),material,true);
            trays[key]=floor.GetComponent<BoxCollider>();trayFloors[key]=floor.GetComponent<Renderer>();
            foreach(float sign in new[]{-1f,1f})
            {
                Box(node,"Tray side",new Vector3(sign*(size.x*.5f+.004f),.025f,0),new Vector3(.008f,.05f,size.y+.016f),material,false);
                Box(node,"Tray end",new Vector3(0,.025f,sign*(size.y*.5f+.004f)),new Vector3(size.x,.05f,.008f),material,false);
            }
            var card=Box(node,"Tray label plate",new Vector3(0,.061f,size.y*.5f+.012f),new Vector3(Mathf.Min(size.x,.25f),.055f,.005f),material,false);
            var textNode=new GameObject(label);textNode.transform.SetParent(card.transform,false);textNode.transform.localScale=new Vector3(1/card.transform.localScale.x,1/card.transform.localScale.y,1/card.transform.localScale.z);textNode.transform.localPosition=new Vector3(0,0,-.7f);
            var text=textNode.AddComponent<TextMesh>();text.text=label;text.font=font;text.fontSize=42;text.characterSize=.009f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.91f,.88f,.74f);text.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        void DamagedLabel(Transform package)
        {
            var paper=Material("Torn inspection label",new Color(.76f,.71f,.55f),0,.06f);
            var red=Material("Damaged package red cross",new Color(.54f,.055f,.025f),0,.15f);
            var points=new[]{new Vector2(-.023f,-.013f),new Vector2(-.004f,-.013f),new Vector2(-.007f,-.006f),new Vector2(-.002f,0),new Vector2(-.007f,.007f),new Vector2(-.004f,.013f),new Vector2(-.023f,.013f)};
            for(int side=0;side<2;side++)
            {
                var vertices=points.Select(p=>new Vector3(side==0?p.x:-p.x,.02326f,p.y)).ToArray();var indices=new List<int>();
                for(int i=1;i<vertices.Length-1;i++)if(side==0)indices.AddRange(new[]{0,i+1,i});else indices.AddRange(new[]{0,i,i+1});
                var mesh=new Mesh{name="Rigid torn paper half"};mesh.vertices=vertices;mesh.triangles=indices.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
                var node=new GameObject("Torn paper label half");node.transform.SetParent(package,false);node.AddComponent<MeshFilter>().sharedMesh=mesh;node.AddComponent<MeshRenderer>().sharedMaterial=paper;
            }
            foreach(float angle in new[]{-52f,52f})
            {
                var stripe=Box(package,"Visible red rejection mark",new Vector3(0,.02365f,0),new Vector3(.004f,.0005f,.040f),red,false);stripe.transform.localRotation=Quaternion.Euler(0,angle,0);
            }
        }
        public Transform Part(string key)=>key.EndsWith("_destination")?trays[key.Substring(0,key.Length-12)].transform:parts.TryGetValue(key,out var value)?value:null;
        public Collider ControlShape(string key)=>key.EndsWith("_destination")?trays[key.Substring(0,key.Length-12)]:shapes[key];
        static int ControlIndex(string part)=>part=="latch_left"?0:part=="latch_right"?1:2;
        float Goal(int i)=>previewPart!=null&&ControlIndex(previewPart)==i?previewValue:goals[i];
        static float Detent(float value)=>value>=.95f?1:value<=.05f?0:value;
        public void Apply(Dictionary<string,object> snapshot,bool immediate=false)
        {
            AnimationRate=D.B(snapshot,"repeat")?1.65f:1;
            for(int i=0;i<3;i++)goals[i]=Detent((float)D.F(snapshot,i==0?"latch_left":i==1?"latch_right":"lid"));
            for(int i=0;i<3;i++)bins[i]=D.S(snapshot,"package_"+i);
            if(immediate||!Application.isPlaying||!known)
            {
                held=-1;previewPart=null;
                for(int i=0;i<3;i++){actual[i]=goals[i];packages[i].localPosition=PackageGoal(i);}
                RenderPose();
            }
            known=true;
        }
        public void PreviewPart(string part,float value)
        {
            if(previewPart==null)previousClock=TesterPresentationPause.Time(this);
            previewPart=part;previewValue=Mathf.Clamp01(value);
            if(!Application.isPlaying){actual[ControlIndex(part)]=previewValue;RenderPose();}
        }
        public void CancelPreview(){previewPart=null;}
        public void BeginPackage(int index)
        {
            held=index;dragPoint=packages[index].localPosition;dragPoint.y=hoverHeight;previousClock=TesterPresentationPause.Time(this);
            if(!Application.isPlaying)packages[index].localPosition=dragPoint;
            HighlightTrays();
        }
        public void DragPackage(Vector2 screen,Camera eye)
        {
            if(held<0)return;
            var plane=new Plane(transform.up,transform.TransformPoint(new Vector3(0,hoverHeight,0)));var ray=eye.ScreenPointToRay(screen);
            if(plane.Raycast(ray,out float distance)){dragPoint=transform.InverseTransformPoint(ray.GetPoint(distance));dragPoint.x=Mathf.Clamp(dragPoint.x,-.60f,.62f);dragPoint.z=Mathf.Clamp(dragPoint.z,-.30f,.51f);dragPoint.y=hoverHeight;}
            hoverBin=BinAt(screen,eye);
        }
        public void EndPackage(){held=-1;hoverBin="";if(!Application.isPlaying)for(int i=0;i<3;i++)packages[i].localPosition=PackageGoal(i);HighlightTrays();}
        public Vector3 BinPoint(string key)=>trays.TryGetValue(key,out var tray)?tray.transform.TransformPoint(new Vector3(0,.5f,0)):transform.TransformPoint(new Vector3(.70f,0,-.30f));
        public string BinAt(Vector2 screen,Camera eye)
        {
            var ray=eye.ScreenPointToRay(screen);
            foreach(var entry in trays)if(entry.Value.Raycast(ray,out var hit,4))return entry.Key;
            return "";
        }
        Vector3 PackageGoal(int i)=>bins[i]=="stock"?new Vector3(Enumerable.Range(0,i).Any(j=>bins[j]=="stock")?.468f:.212f,.018f,-.13f):bins[i]=="reject"?new Vector3(.34f,.018f,.25f):origins[i];
        void Update()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-previousClock,0,.05f)*AnimationRate;previousClock=now;
            for(int i=0;i<3;i++)
            {
                actual[i]=Mathf.MoveTowards(actual[i],Goal(i),dt*(i==2?1.1f:2.1f));
                Vector3 point=packages[i].localPosition,target=held==i?dragPoint:PackageGoal(i);
                bool lateral=new Vector2(point.x-target.x,point.z-target.z).magnitude>.0005f;
                if(held==i||lateral)
                {
                    if(point.y<hoverHeight-.0005f)point.y=Mathf.MoveTowards(point.y,hoverHeight,dt*.85f);
                    else{var next=Vector2.MoveTowards(new Vector2(point.x,point.z),new Vector2(target.x,target.z),dt*1.15f);point.x=next.x;point.z=next.y;point.y=hoverHeight;}
                }
                else point.y=Mathf.MoveTowards(point.y,target.y,dt*.85f);
                packages[i].localPosition=point;
            }
            RenderPose();
            HighlightTrays();
        }
        void HighlightTrays()
        {
            foreach(var entry in trayFloors)
            {
                Color color=entry.Key=="stock"?stockMaterial.color:rejectMaterial.color;
                if(held>=0)color=new Color(.51f,.60f,.30f);
                if(entry.Key==hoverBin)color=new Color(.69f,.67f,.36f);
                var block=new MaterialPropertyBlock();block.SetColor("_Color",color);entry.Value.SetPropertyBlock(block);
            }
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        void RenderPose()
        {
            parts["latch_left"].localPosition=latchLeftClosed;parts["latch_right"].localPosition=latchRightClosed;
            parts["latch_left"].localRotation=latchLeftRotation*Quaternion.Euler(105*Smooth(actual[0]),0,0);parts["latch_right"].localRotation=latchRightRotation*Quaternion.Euler(105*Smooth(actual[1]),0,0);
            parts["lid"].localPosition=lidClosed+new Vector3(0,.022f*Smooth(actual[2]/.12f),lidTravel*Smooth((actual[2]-.12f)/.88f));
        }
        public bool CheckClearances()
        {
            if(bodyBounds.size.x<.50f||bodyBounds.max.y>.28f||parts.Count!=6)return false;
            var lid=LocalBounds(parts["lid"],transform);if(actual[2]>.99f&&(lid.min.z<bodyBounds.max.z+.01f||Mathf.Abs(lid.min.y-guideTop)>.0001f||lid.max.z>.64f))return false;
            for(int i=0;i<3;i++)
            {
                var bounds=LocalBounds(packages[i],transform);
                if(bounds.min.y<-.0002f||bounds.max.x>.73f||bounds.min.x<-.73f)return false;
                for(int j=i+1;j<3;j++)if(bounds.Intersects(LocalBounds(packages[j],transform)))return false;
                if(bins[i].Length>0&&Vector3.Distance(packages[i].localPosition,PackageGoal(i))<.001f&&Mathf.Abs(bounds.min.y-.018f)>.001f)return false;
                if(bins[i].Length==0&&Vector3.Distance(packages[i].localPosition,origins[i])<.001f&&Mathf.Abs(bounds.min.y-packageFloor)>.001f)return false;
            }
            return hoverHeight>bodyBounds.max.y+.10f;
        }
        static Bounds LocalBounds(Transform target,Transform relative)
        {
            bool found=false;var bounds=new Bounds();
            foreach(var mf in target.GetComponentsInChildren<MeshFilter>())
            {
                if(mf.name.StartsWith("Object contour"))continue;
                var matrix=relative.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                foreach(var vertex in mf.sharedMesh.vertices){var point=matrix.MultiplyPoint3x4(vertex);if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}else bounds.Encapsulate(point);}
            }
            return bounds;
        }
        Material Material(string name,Color color,float metal,float shine)
        {
            var material=new Material(Shader.Find("Standard")){name=name,color=color};material.SetFloat("_Metallic",metal);material.SetFloat("_Glossiness",shine);materials.Add(material);return material;
        }
        static GameObject Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,bool collision)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(parent,false);box.transform.localPosition=position;box.transform.localScale=size;box.GetComponent<Renderer>().sharedMaterial=material;if(!collision)RoomStage.Dispose(box.GetComponent<Collider>());return box;
        }
        void OnDestroy(){foreach(var material in materials)RoomStage.Dispose(material);foreach(var mesh in meshes)RoomStage.Dispose(mesh);}
    }
}
