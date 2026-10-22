using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed class ThermometerMechanism:MonoBehaviour
    {
        public Transform Column {get;private set;}
        public float Temperature {get;private set;}
        public Light InspectionLight {get;private set;}
        Material glass,liquid;
        public static ThermometerMechanism Create(Transform parent)
        {
            var prefab=Resources.Load<GameObject>("Environment/MeshyInteractiveV2/Thermometer");
            if(prefab==null)throw new InvalidOperationException("Missing approved Meshy thermometer prefab");
            var root=Instantiate(prefab,parent,false);root.name="Термометр";
            var mechanism=root.AddComponent<ThermometerMechanism>();mechanism.Initialize();return mechanism;
        }
        Transform Part(string name)=>GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        void Initialize()
        {
            Column=Part("TemperatureColumn");
            glass=InteractivePropGlass.Create("Thermometer clear capillary",new Color(.86f,.95f,.94f,.06f));
            liquid=new Material(Shader.Find("Standard")){name="Thermometer separate red liquid",color=new Color(.52f,.025f,.025f)};liquid.SetFloat("_Glossiness",.52f);
            foreach(var name in new[]{"GlassCapillary","GlassBulb"}){Part(name).GetComponent<Renderer>().sharedMaterial=glass;foreach(var c in Part(name).GetComponents<Collider>())c.enabled=false;}
            foreach(var name in new[]{"TemperatureColumn","ThermometerBulb"}){Part(name).GetComponent<Renderer>().sharedMaterial=liquid;foreach(var c in Part(name).GetComponents<Collider>())c.enabled=false;}
            var hit=gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,.215f,.015f);hit.size=new Vector3(.12f,.43f,.035f);
            var lamp=new GameObject("Thermometer inspection light");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(-.13f,.34f,.42f);InspectionLight=lamp.AddComponent<Light>();InspectionLight.type=LightType.Point;InspectionLight.range=1.1f;InspectionLight.intensity=.7f;InspectionLight.color=new Color(1,.94f,.82f);InspectionLight.enabled=false;
            SetTemperature(0);
        }
        public void SetTemperature(float value){Temperature=value;var scale=Column.localScale;scale.y=Mathf.Clamp((value+40f)/100f,.008f,1f);Column.localScale=scale;}
        void OnDestroy(){foreach(var material in new[]{glass,liquid})if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
    }
}
