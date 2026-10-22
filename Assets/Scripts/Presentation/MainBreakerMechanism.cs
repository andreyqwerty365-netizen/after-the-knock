using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed class MainBreakerMechanism : MonoBehaviour
    {
        public Transform Cover,Lever;
        public bool Previewing;
        public readonly List<Collider> Surfaces=new List<Collider>();
        float cover,lever,coverTarget,leverTarget;
        public static MainBreakerMechanism Install(Transform root,Material steel,Material grip,Font font)
        {
            var mechanism=root.gameObject.AddComponent<MainBreakerMechanism>();
            var nodes=root.GetComponentsInChildren<Transform>(true);
            mechanism.Cover=nodes.First(t=>t.name=="metal_toolbox_lid");
            foreach(var node in nodes)if(node.name=="metal_toolbox_tray"||node.name.StartsWith("metal_toolbox_handle_latch")||node.name=="metal_toolbox_handle")node.gameObject.SetActive(false);
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.sharedMesh==null)continue;
                var shape=filter.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=filter.sharedMesh;mechanism.Surfaces.Add(shape);
            }
            mechanism.Lever=new GameObject("Main breaker lever pivot").transform;mechanism.Lever.SetParent(root,false);mechanism.Lever.localPosition=new Vector3(0,.086f,0);
            Part(mechanism.Lever,"Breaker lever steel arm",new Vector3(.045f,0,0),new Vector3(.09f,.016f,.016f),steel);
            var handle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);handle.name="Breaker insulated grip";handle.transform.SetParent(mechanism.Lever,false);handle.transform.localPosition=new Vector3(.09f,0,0);handle.transform.localRotation=Quaternion.Euler(90,0,0);handle.transform.localScale=new Vector3(.03f,.045f,.03f);handle.GetComponent<Renderer>().sharedMaterial=grip;
            Part(root,"Breaker insulated base",new Vector3(0,.069f,0),new Vector3(.07f,.025f,.095f),grip);
            Part(root,"Breaker axle",new Vector3(0,.086f,0),new Vector3(.025f,.025f,.035f),steel);
            Label(root,font,"ВКЛ",new Vector3(-.14f,.073f,0));Label(root,font,"ВЫКЛ",new Vector3(.14f,.073f,0));
            foreach(var shape in mechanism.Lever.GetComponentsInChildren<Collider>())mechanism.Surfaces.Add(shape);
            ControlShape(mechanism.Cover,.003f);ControlShape(mechanism.Lever,.003f);
            mechanism.RenderParts();return mechanism;
        }
        static void Part(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name=name;part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localScale=scale;part.GetComponent<Renderer>().sharedMaterial=material;}
        static void Label(Transform parent,Font font,string text,Vector3 position)
        {
            var node=new GameObject("Breaker plate "+text);node.transform.SetParent(parent,false);node.transform.localPosition=position;node.transform.localRotation=Quaternion.Euler(90,90,0)*Quaternion.Euler(0,0,180);
            var label=node.AddComponent<TextMesh>();label.text=text;label.font=font;label.fontSize=36;label.characterSize=.007f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.85f,.84f,.71f);
            if(font!=null)node.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        public void SetState(Dictionary<string,object> state,bool immediate=false)
        {
            if(Previewing)return;coverTarget=(float)D.F(state,"cover");leverTarget=(float)D.F(state,"lever");
            if(immediate){cover=coverTarget;lever=leverTarget;RenderParts();}
        }
        public void Preview(string part,float value)
        {if(part=="cover")cover=coverTarget=value;else lever=leverTarget=value;RenderParts();}
        public static Collider ControlShape(Transform target,float padding=.004f)
        {
            var shape=target.GetComponent<BoxCollider>();if(shape==null)shape=target.gameObject.AddComponent<BoxCollider>();var bounds=new Bounds();bool found=false;
            // Local mesh bounds remain stable after loading a partly open hinge.
            // Inverting an already rotated world AABB would inflate the hit box.
            foreach(var filter in target.GetComponentsInChildren<MeshFilter>())
            {
                var renderer=filter.GetComponent<Renderer>();
                if(filter.sharedMesh==null||renderer==null||!renderer.enabled||filter.name.StartsWith("Object contour"))continue;var b=filter.sharedMesh.bounds;var matrix=target.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                for(int i=0;i<8;i++){var point=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}else bounds.Encapsulate(point);}
            }
            var scale=target.lossyScale;var pad=new Vector3(padding/Mathf.Abs(scale.x),padding/Mathf.Abs(scale.y),padding/Mathf.Abs(scale.z));shape.center=bounds.center;shape.size=bounds.size+pad;shape.isTrigger=true;return shape;
        }
        void Update()
        {if(Previewing)return;float step=Time.unscaledDeltaTime*5;cover=Mathf.MoveTowards(cover,coverTarget,step);lever=Mathf.MoveTowards(lever,leverTarget,step);RenderParts();}
        void RenderParts()
        {Cover.localRotation=Quaternion.Euler(-90-105*cover,0,0);Lever.localRotation=Quaternion.Euler(0,0,180*lever);}
    }
    public sealed partial class CorridorWorld
    {
        public MainBreakerMechanism MainBreaker {get;private set;}
        public void SyncMainBreaker(Dictionary<string,object> state)
        {
            bool enabled=D.B(state,"enabled");
            if(enabled&&MainBreaker==null)
            {
                var prefab=Resources.Load<GameObject>("Environment/PolyHaven/metal_toolbox");if(prefab==null)return;
                var enclosure=Instantiate(prefab,transform);enclosure.name="House main breaker enclosure";enclosure.transform.localPosition=new Vector3(-.935f,1.45f,4.15f);enclosure.transform.localRotation=Quaternion.Euler(0,0,-90);enclosure.transform.localScale=Vector3.one*1.35f;
                MainBreaker=MainBreakerMechanism.Install(enclosure.transform,Resources.Load<Material>("Environment/PolyHaven/Materials/metal_toolbox"),dark,labelFont);
                Bind(enclosure,"main_breaker");names["main_breaker"]="Главный рубильник дома";
            }
            if(MainBreaker!=null){MainBreaker.gameObject.SetActive(enabled);MainBreaker.SetState(state,!Application.isPlaying);}
        }
    }
}
