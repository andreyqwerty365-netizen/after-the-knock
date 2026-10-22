using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed class CisternMechanism : MonoBehaviour
    {
        public Transform Lid,Water;
        public readonly List<Collider> Surfaces=new List<Collider>();
        public bool Previewing;
        public Light InspectionLight {get;private set;}
        float lid,target,progress,lastClock;bool hovering;
        Material waterMaterial,rippleMaterial;LineRenderer ripple;
        readonly List<Mesh> controlMeshes=new List<Mesh>();
        public static CisternMechanism Install(BasementWorld cellar)
        {
            var root=new GameObject("Cistern water inspection");root.transform.SetParent(cellar.transform,false);
            // Between the existing pressure vessel and the workbench, away from the stair route.
            root.transform.localPosition=new Vector3(2.02f,BasementWorld.Floor+.003f,14.60f);
            root.transform.localRotation=Quaternion.Euler(0,180,0);
            var m=root.AddComponent<CisternMechanism>();var prefab=Resources.Load<GameObject>("Environment/MeshyInteractive/Cistern");
            if(prefab==null)throw new InvalidOperationException("Missing prepared Meshy cistern prefab: Environment/MeshyInteractive/Cistern");
            // Keep the authored hinge and imported PBR surfaces; only the water stays procedural.
            var imported=Instantiate(prefab,root.transform).transform;imported.name="Prepared Meshy cistern";imported.localPosition=Vector3.zero;imported.localRotation=Quaternion.identity;imported.localScale=Vector3.one;
            m.Lid=imported.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name=="Lid");
            if(m.Lid==null||!imported.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Tank"))throw new InvalidOperationException("Prepared Meshy cistern needs separate Tank and Lid");
            foreach(var filter in imported.GetComponentsInChildren<MeshFilter>())
            {
                var shape=filter.GetComponent<MeshCollider>();
                if(filter.sharedMesh==null||!filter.sharedMesh.isReadable||shape==null||shape.sharedMesh!=filter.sharedMesh)throw new InvalidOperationException("Prepared Meshy cistern needs matching readable mesh collider: "+filter.name);
                m.Surfaces.Add(shape);
            }
            m.waterMaterial=new Material(Shader.Find("Standard")){name="Cistern water surface",color=new Color(.13f,.21f,.21f)};m.waterMaterial.SetFloat("_Glossiness",.88f);m.waterMaterial.EnableKeyword("_EMISSION");
            m.Water=m.Cylinder("Visible cistern water",root.transform,new Vector3(0,.58f,0),new Vector3(.224f,.002f,.224f),m.waterMaterial).transform;
            m.rippleMaterial=new Material(Shader.Find("Standard")){name="Cistern observation ripple",color=new Color(.25f,.39f,.39f)};m.rippleMaterial.EnableKeyword("_EMISSION");m.rippleMaterial.SetColor("_EmissionColor",new Color(.08f,.14f,.14f));
            var rippleRoot=new GameObject("Cistern gentle water ripple");rippleRoot.transform.SetParent(root.transform,false);m.ripple=rippleRoot.AddComponent<LineRenderer>();m.ripple.useWorldSpace=false;m.ripple.loop=true;m.ripple.positionCount=48;m.ripple.widthMultiplier=.0026f;m.ripple.generateLightingData=true;m.ripple.sharedMaterial=m.rippleMaterial;m.ripple.enabled=false;
            var lightRoot=new GameObject("Cistern inspection light");lightRoot.transform.SetParent(root.transform,false);lightRoot.transform.localPosition=new Vector3(.15f,1.4f,.85f);lightRoot.transform.LookAt(root.transform.TransformPoint(new Vector3(0,.45f,0)));m.InspectionLight=lightRoot.AddComponent<Light>();m.InspectionLight.type=LightType.Spot;m.InspectionLight.renderMode=LightRenderMode.ForcePixel;m.InspectionLight.range=3f;m.InspectionLight.spotAngle=72;m.InspectionLight.intensity=3f;m.InspectionLight.color=new Color(.85f,.90f,.89f);m.InspectionLight.shadows=LightShadows.Soft;m.InspectionLight.shadowStrength=.6f;m.InspectionLight.shadowBias=.01f;m.InspectionLight.shadowNormalBias=.02f;m.InspectionLight.enabled=false;
            m.lastClock=TesterPresentationPause.Time(m);m.Render();var pick=ControlShape(root.transform,.002f);pick.isTrigger=false;return m;
        }
        void AddSurface(GameObject go)
        {var shape=go.AddComponent<MeshCollider>();shape.sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;Surfaces.Add(shape);}
        GameObject Cylinder(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=new Vector3(scale.x*2,scale.y,scale.z*2);Remove(go.GetComponent<Collider>());go.GetComponent<MeshRenderer>().sharedMaterial=material;AddSurface(go);return go;}
        public static Collider ControlShape(Transform part,float padding=.004f)
        {
            // PhysicalPointerHit supplies the grab margin. Exact mesh geometry keeps the
            // hollow neck and the raised lid from becoming solid bounding boxes.
            var geometry=part;
            if(part.GetComponent<CisternMechanism>()!=null)
            {
                // The world target must stay on the stationary tank. Baking the closed lid
                // or water here would leave phantom surfaces after the real lid rotates.
                geometry=part.GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name=="Tank");
                if(geometry==null)throw new InvalidOperationException("Cistern world control requires stationary Tank geometry");
            }
            var filters=geometry.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&!f.name.StartsWith("Object contour")).ToArray();
            if(filters.Length==1&&filters[0].transform==part)
            {
                var existing=part.GetComponents<MeshCollider>().FirstOrDefault(c=>c.sharedMesh==filters[0].sharedMesh);
                if(existing!=null)return existing;
            }
            var cached=part.GetComponents<MeshCollider>().FirstOrDefault(c=>c.sharedMesh!=null&&c.sharedMesh.name=="Cistern combined physical control");if(cached!=null)return cached;
            var pieces=new List<CombineInstance>();
            foreach(var filter in filters)
            {
                if(!filter.sharedMesh.isReadable)throw new InvalidOperationException("Cistern control requires CPU readable mesh: "+filter.name);
                for(int i=0;i<filter.sharedMesh.subMeshCount;i++)pieces.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=i,transform=part.worldToLocalMatrix*filter.transform.localToWorldMatrix});
            }
            if(pieces.Count==0)throw new InvalidOperationException("Cistern control has no visible mesh: "+part.name);
            var mesh=new Mesh{name="Cistern combined physical control",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);mesh.RecalculateBounds();
            var owner=part.GetComponentInParent<CisternMechanism>();if(owner!=null)owner.controlMeshes.Add(mesh);
            var shape=part.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh;return shape;
        }
        public void SetState(Dictionary<string,object> state,bool immediate=false)
        {
            if(Previewing)return;target=(float)D.F(state,"lid");progress=(float)D.F(state,"progress");if(immediate){lid=target;Render();}
        }
        public void PreviewLid(float value){lid=target=value;Render();}
        public void PreviewObservation(float value){progress=value;Render();}
        public void WaterHover(bool on){hovering=on;Render();}
        void Update()
        {
            float clock=TesterPresentationPause.Time(this),delta=Mathf.Clamp(clock-lastClock,0,.1f);lastClock=clock;if(TesterPresentationPause.IsPaused(this))return;
            if(!Previewing)lid=Mathf.MoveTowards(lid,target,delta*4);Render();
            if(ripple.enabled){float radius=.07f+Mathf.Repeat(clock*.04f,.11f);for(int i=0;i<48;i++){float angle=i*Mathf.PI*2/48;ripple.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,.589f,Mathf.Sin(angle)*radius));}}
        }
        void Render()
        {
            if(Lid==null)return;Lid.localRotation=Quaternion.Euler(-105*lid,0,0);
            waterMaterial.SetColor("_EmissionColor",new Color(.02f,.035f,.035f)*(hovering?3.5f:1));ripple.enabled=lid>=.75f&&hovering&&progress<.999f;
        }
        static void Remove(UnityEngine.Object value){if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        void OnDestroy(){foreach(var mesh in controlMeshes)if(mesh!=null)Remove(mesh);if(waterMaterial!=null)Remove(waterMaterial);if(rippleMaterial!=null)Remove(rippleMaterial);}
    }
    public sealed partial class CorridorWorld
    {
        public CisternMechanism Cistern {get;private set;}
        public void SyncCistern(Dictionary<string,object> snapshot)
        {
            bool enabled=D.B(snapshot,"enabled");if(enabled&&Cistern==null&&Basement!=null)
            {Cistern=CisternMechanism.Install(Basement);var point=Cistern.gameObject.AddComponent<ShelterPoint>();point.Id="cistern";Points["cistern"]=point;names["cistern"]="Крышка цистерны";}
            if(Cistern!=null){Cistern.gameObject.SetActive(enabled);Cistern.SetState(snapshot,!Application.isPlaying);}
        }
    }
}
