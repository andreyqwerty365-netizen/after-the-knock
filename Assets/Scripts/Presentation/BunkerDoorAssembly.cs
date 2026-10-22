using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>CC0 vault door, with separate pivots for the player's saved hand movements.</summary>
    public sealed class BunkerDoorAssembly
    {
        public Transform Wheel {get;private set;}
        public Transform Pin {get;private set;}
        public Transform Bar {get;private set;}
        public Transform Leaf {get;private set;}
        public Transform Edge {get;private set;}
        public float PinPull,BarPull;
        Vector3 pinStart,barStart;
        Quaternion wheelStart,leafStart;

        public static BunkerDoorAssembly Build(Transform parent,Material steel,Material brass,int layer=26,Material darkerSteel=null,Material hingeSteel=null)
        {
            var prefab=Resources.Load<GameObject>("Environment/Bunker/VaultDoor");
            if(prefab==null)throw new InvalidOperationException("The CC0 vault door prefab has not been imported. Run BunkerDoorImport.EnsureImported before building.");
            var visual=UnityEngine.Object.Instantiate(prefab,parent,false);visual.name="CC0 vault door by tbbk";
            var a=new BunkerDoorAssembly();a.Leaf=visual.transform.Find("Leaf");a.Wheel=a.Leaf.Find("Wheel");
            a.Edge=a.Leaf.Find("Pull edge");
            foreach(var renderer in a.Leaf.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    string name=slots[i]==null?"":slots[i].name;
                    slots[i]=name.Contains("hinges")?(hingeSteel??steel):name.Contains("Dark")?(darkerSteel??steel):steel;
                }
                renderer.sharedMaterials=slots;
            }
            a.Edge.name="Right pull handle";a.Edge.localPosition=new Vector3(2.26f,1.68f,-.20f);
            foreach(float y in new[]{-.19f,.19f})
                Part("Pull handle mount",a.Edge,new Vector3(0,y,.015f),new Vector3(.15f,.07f,.18f),steel);
            var grip=GameObject.CreatePrimitive(PrimitiveType.Cylinder);grip.name="Vertical pull grip";grip.transform.SetParent(a.Edge,false);
            grip.transform.localPosition=new Vector3(0,0,-.075f);grip.transform.localScale=new Vector3(.065f,.22f,.065f);
            grip.GetComponent<Renderer>().sharedMaterial=darkerSteel??steel;RoomStage.Dispose(grip.GetComponent<Collider>());
            // The original art supplies the door, wheel and frame. These are the existing
            // stop pin and bolt, retained as separate movable parts of the puzzle.
            // Reach the imported frame's right strike while locked, then retract
            // completely inside the circular leaf before it can swing open.
            a.Bar=Part("Moving steel bar",a.Leaf,new Vector3(1.94f,1.06f,-.16f),new Vector3(1.45f,.12f,.10f),steel).transform;
            foreach(float x in new[]{1.65f,2.18f})Part("Bolt saddle fixed to leaf",a.Leaf,new Vector3(x,1.06f,-.095f),new Vector3(.15f,.20f,.12f),darkerSteel??steel);
            a.Pin=Part("Removable stop pin",a.Leaf,new Vector3(2.35f,1.14f,-.21f),new Vector3(.065f,.29f,.07f),brass).transform;
            a.pinStart=a.Pin.localPosition;a.barStart=a.Bar.localPosition;a.wheelStart=a.Wheel.localRotation;a.leafStart=a.Leaf.localRotation;
            foreach(var t in visual.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
            return a;
        }
        static GameObject Part(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=material;RoomStage.Dispose(o.GetComponent<Collider>());return o;
        }
        public void Update(Dictionary<string,object> flags,float dt)
        {
            int stage=D.I(flags,"opening_latch_stage");float ease=dt<=0?1:Mathf.Min(1,dt*18);
            Wheel.localRotation=Quaternion.Slerp(Wheel.localRotation,wheelStart*Quaternion.Euler(0,0,-(float)D.F(flags,"opening_latch_turn")),ease);
            var pinTarget=pinStart+Vector3.up*.38f*(stage>=1?1:PinPull);
            Pin.localPosition=Vector3.Lerp(Pin.localPosition,pinTarget,ease);
            // The extracted pin leaves the mechanism rather than floating over
            // the wheel or continuing to look like a second retaining latch.
            Pin.gameObject.SetActive(stage==0||(Pin.localPosition-pinTarget).sqrMagnitude>.0001f);
            Bar.localPosition=Vector3.Lerp(Bar.localPosition,barStart+Vector3.left*.42f*(stage>=3?1:BarPull),ease);
            Leaf.localRotation=Quaternion.Slerp(Leaf.localRotation,leafStart*Quaternion.Euler(0,(float)D.F(flags,"opening_door_angle"),0),ease);
        }
    }
}
