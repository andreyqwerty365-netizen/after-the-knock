using UnityEngine;

namespace AfterTheKnock
{
    public sealed class ClockHands : MonoBehaviour
    {
        Transform hour, minute;
        public int DisplayMinute { get; private set; }
        public void Build(Material handMaterial, Material brass)
        {
            hour=Hand("Clock hour hand",.127f,.013f,handMaterial,.009f);
            minute=Hand("Clock minute hand",.190f,.008f,handMaterial,.012f);
            var pin=GameObject.CreatePrimitive(PrimitiveType.Sphere);pin.name="Clock brass pin";pin.transform.SetParent(transform,false);pin.transform.localPosition=new Vector3(0,0,.017f);pin.transform.localScale=new Vector3(.025f,.025f,.010f);pin.GetComponent<Renderer>().sharedMaterial=brass;DestroyCollider(pin);
        }
        Transform Hand(string name,float length,float width,Material material,float depth)
        {
            var pivot=new GameObject(name);pivot.transform.SetParent(transform,false);
            var leaf=GameObject.CreatePrimitive(PrimitiveType.Cube);leaf.name="Tapered hand";leaf.transform.SetParent(pivot.transform,false);leaf.transform.localPosition=new Vector3(0,length*.36f,depth);leaf.transform.localScale=new Vector3(width,length,.003f);leaf.GetComponent<Renderer>().sharedMaterial=material;DestroyCollider(leaf);return pivot.transform;
        }
        static void DestroyCollider(GameObject value){var collider=value.GetComponent<Collider>();if(Application.isPlaying)Destroy(collider);else DestroyImmediate(collider);}
        public void SetTime(int value)
        {
            DisplayMinute=((value%1440)+1440)%1440;
            if(hour!=null)hour.localRotation=Quaternion.Euler(0,0,DisplayMinute*.5f);
            if(minute!=null)minute.localRotation=Quaternion.Euler(0,0,(DisplayMinute%60)*6);
        }
    }
}
