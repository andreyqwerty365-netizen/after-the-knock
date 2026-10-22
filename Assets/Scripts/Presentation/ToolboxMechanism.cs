using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    // Animates the original, separated Poly Haven meshes, retaining their units
    // and authored hinge. No generated replacement art or hand rig is required.
    public sealed class ToolboxMechanism : MonoBehaviour
    {
        public Transform Left,Right,Lid,Tray,Wrench;
        public bool Previewing,PickingUp;
        public Collider SelectionShape {get;private set;}
        public readonly List<MeshCollider> Surfaces=new List<MeshCollider>();
        Vector3 trayHome,wrenchHome;Quaternion leftHome,rightHome;float trayRestDrop;
        float left,right,lid,tray,leftTarget,rightTarget,lidTarget,trayTarget;bool owned;
        public static ToolboxMechanism Install(Transform root,Transform wrench)
        {
            var old=root.GetComponent<ToolboxMechanism>();if(old!=null)return old;
            var m=root.gameObject.AddComponent<ToolboxMechanism>();var nodes=root.GetComponentsInChildren<Transform>();
            m.Left=nodes.First(t=>t.name=="metal_toolbox_handle_latch_l");m.Right=nodes.First(t=>t.name=="metal_toolbox_handle_latch_r");
            m.Lid=nodes.First(t=>t.name=="metal_toolbox_lid");m.Tray=nodes.First(t=>t.name=="metal_toolbox_tray");m.Wrench=wrench;
            m.trayHome=m.Tray.localPosition;m.leftHome=m.Left.localRotation;m.rightHome=m.Right.localRotation;
            float trayBottom=m.Tray.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.y);m.trayRestDrop=Mathf.Max(0,(trayBottom-root.position.y)/m.Tray.parent.lossyScale.y);
            if(wrench!=null){wrench.SetParent(root,false);wrench.localPosition=new Vector3(0,.047f,.032f);wrench.localRotation=Quaternion.Euler(0,90,0);m.wrenchHome=wrench.localPosition;}
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>())
            {
                if(mesh.sharedMesh==null||mesh.name.StartsWith("Object contour"))continue;
                var shape=mesh.GetComponent<MeshCollider>();if(shape==null)shape=mesh.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh.sharedMesh;shape.isTrigger=false;shape.enabled=true;m.Surfaces.Add(shape);
            }
            m.RenderParts();m.SelectionShape=ControlShape(root,.002f);return m;
        }
        public static Collider ControlShape(Transform target,float padding=.008f)
        {
            var shape=target.GetComponent<BoxCollider>();if(shape==null)shape=target.gameObject.AddComponent<BoxCollider>();bool found=false;var b=new Bounds();
            foreach(var r in target.GetComponentsInChildren<MeshRenderer>())if(!r.name.StartsWith("Object contour"))
                for(int i=0;i<8;i++){var p=target.InverseTransformPoint(r.bounds.center+Vector3.Scale(r.bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(!found){b=new Bounds(p,Vector3.zero);found=true;}else b.Encapsulate(p);}
            var scale=target.lossyScale;var pad=new Vector3(padding/Mathf.Abs(scale.x),padding/Mathf.Abs(scale.y),padding/Mathf.Abs(scale.z));
            shape.center=b.center;shape.size=Vector3.Max(b.size+pad,Vector3.Scale(pad,Vector3.one*2));shape.isTrigger=true;return shape;
        }
        public void SetState(Dictionary<string,object> state,bool immediate=false)
        {
            SetOwned(D.B(state,"owned"));if(Previewing||PickingUp)return;
            leftTarget=D.B(state,"left")?1:0;rightTarget=D.B(state,"right")?1:0;lidTarget=(float)D.F(state,"lid");trayTarget=(float)D.F(state,"tray");
            if(immediate){left=leftTarget;right=rightTarget;lid=lidTarget;tray=trayTarget;RenderParts();}
        }
        public void SetOwned(bool value)
        {
            owned=value;if(Wrench==null)return;
            foreach(var r in Wrench.GetComponentsInChildren<Renderer>())if(!r.name.StartsWith("Object contour"))r.enabled=!owned;
            foreach(var c in Wrench.GetComponentsInChildren<Collider>())c.enabled=!owned;
        }
        public void Preview(string part,float value)
        {if(part=="lid")lid=lidTarget=value;else if(part=="tray")tray=trayTarget=value;RenderParts();}
        public void ResetPickup(){PickingUp=false;if(Wrench!=null)Wrench.localPosition=wrenchHome;SetOwned(owned);}
        public void PreviewPickup(float amount)
        {if(Wrench!=null)Wrench.localPosition=wrenchHome+new Vector3(0,.14f*amount,.13f*amount);}
        void Update()
        {
            float step=Time.unscaledDeltaTime*6;left=Mathf.MoveTowards(left,leftTarget,step);right=Mathf.MoveTowards(right,rightTarget,step);
            if(!Previewing){lid=Mathf.MoveTowards(lid,lidTarget,step);tray=Mathf.MoveTowards(tray,trayTarget,step);}RenderParts();
        }
        void RenderParts()
        {
            if(Lid==null)return;Lid.localRotation=Quaternion.Euler(-90-90*lid,0,0);
            Left.localRotation=leftHome*Quaternion.Euler(-70*left,0,0);Right.localRotation=rightHome*Quaternion.Euler(-70*right,0,0);
            // Lift clear of the rim, slide right, then lower onto the workbench.
            float lift=Mathf.Clamp01(tray/.45f),slide=Mathf.Clamp01((tray-.45f)/.4f),lower=Mathf.Clamp01((tray-.85f)/.15f);
            Tray.localPosition=trayHome+Vector3.up*(.16f*lift-(.16f+trayRestDrop)*lower)+Vector3.left*(.44f*slide);
        }
    }
}
