using UnityEngine;
namespace AfterTheKnock
{
    public sealed class HouseRadioSpindle : MonoBehaviour
    {
        public Transform Dial {get;private set;}Quaternion rest;float tuning;
        public const float DialTravel=720f;
        public static HouseRadioSpindle Install(Transform radio)
        {
            var existing=radio.GetComponent<HouseRadioSpindle>();if(existing!=null)return existing;
            var mechanism=radio.gameObject.AddComponent<HouseRadioSpindle>();
            foreach(var child in radio.GetComponentsInChildren<Transform>())if(child.name=="vintage_radio_transceiver_dial")
            {
                var renderer=child.GetComponent<Renderer>();var dial=new GameObject("House physical radio tuning spindle").transform;dial.SetParent(radio,false);dial.position=renderer.bounds.center;child.SetParent(dial,true);mechanism.Dial=dial;mechanism.rest=dial.localRotation;break;
            }
            return mechanism;
        }
        public void Set(float value){tuning=Mathf.Clamp01(value);if(Dial!=null)Dial.localRotation=rest*Quaternion.Euler(0,0,tuning*DialTravel);}
    }
    public sealed class NeighborSignalMechanism : MonoBehaviour
    {
        public Transform Switch {get;private set;}Material porcelain,metal;bool on,signaling;float shown;
        Light[] houseLights=new Light[0];bool[] previousLightState=new bool[0];float[] previousIntensity=new float[0];
        public static NeighborSignalMechanism Install(Transform window)
        {
            var old=window.parent.Find("Neighbor physical signal switch");if(old!=null)return old.GetComponent<NeighborSignalMechanism>();
            var root=new GameObject("Neighbor physical signal switch");root.transform.SetParent(window.parent,false);root.transform.position=window.position+new Vector3(.07f,-.26f,.55f);root.transform.rotation=Quaternion.Euler(0,90,0);
            var m=root.AddComponent<NeighborSignalMechanism>();m.porcelain=Mat("Signal switch aged porcelain",new Color(.72f,.70f,.62f));m.metal=Mat("Signal switch dark metal",new Color(.12f,.14f,.13f));
            Part(root.transform,"Real porcelain signal switch plate",Vector3.zero,new Vector3(.16f,.22f,.04f),m.porcelain);
            m.Switch=new GameObject("Signal switch rocker").transform;m.Switch.SetParent(root.transform,false);m.Switch.localPosition=new Vector3(0,0,.034f);Part(m.Switch,"Signal switch finger grip",Vector3.zero,new Vector3(.055f,.095f,.032f),m.metal);
            var lights=new System.Collections.Generic.List<Light>();foreach(var light in window.parent.GetComponentsInChildren<Light>())if(light.name.StartsWith("Generator chandelier pool"))lights.Add(light);
            m.houseLights=lights.ToArray();m.previousLightState=new bool[m.houseLights.Length];m.previousIntensity=new float[m.houseLights.Length];return m;
        }
        static Material Mat(string name,Color color){return new Material(Shader.Find("Standard")){name=name,color=color};}
        static void Part(Transform parent,string name,Vector3 position,Vector3 size,Material material){var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name=name;part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localScale=size;part.GetComponent<Renderer>().sharedMaterial=material;RoomStage.Dispose(part.GetComponent<Collider>());}
        public void Set(bool value)
        {
            on=value;ApplySignal();
        }
        public void BeginSignal()
        {
            if(signaling)return;
            for(int i=0;i<houseLights.Length;i++)if(houseLights[i]!=null){previousLightState[i]=houseLights[i].enabled;previousIntensity[i]=houseLights[i].intensity;}
            signaling=true;on=false;ApplySignal();
        }
        public void EndSignal()
        {
            if(!signaling)return;signaling=false;on=false;
            for(int i=0;i<houseLights.Length;i++)if(houseLights[i]!=null){houseLights[i].enabled=previousLightState[i];houseLights[i].intensity=previousIntensity[i];}
        }
        void ApplySignal(){if(!signaling)return;for(int i=0;i<houseLights.Length;i++)if(houseLights[i]!=null){houseLights[i].enabled=on;houseLights[i].intensity=on?Mathf.Max(.8f,previousIntensity[i]):0;}}
        void LateUpdate(){ApplySignal();}
        void Update(){shown=Mathf.MoveTowards(shown,on?1:0,Time.unscaledDeltaTime*8);if(Switch!=null)Switch.localRotation=Quaternion.Euler(Mathf.Lerp(-23,23,shown),0,0);}
        void OnDestroy(){EndSignal();foreach(var material in new[]{porcelain,metal})if(material!=null)RoomStage.Dispose(material);}
    }
}
