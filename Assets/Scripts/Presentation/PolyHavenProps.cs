using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Place selected downloaded props on existing surfaces. Architecture and furniture stay intact.</summary>
    public static class PolyHavenProps
    {
        public static int Install(Transform parent,string room,int layer=30)
        {
            if(parent==null||parent.Find("Poly Haven real props")!=null)return 0;
            var root=new GameObject("Poly Haven real props").transform;root.SetParent(parent,false);int count=0;
            switch(room)
            {
                case "kitchen":
                    count+=Place(root,"tea_set_01",new Vector3(-.06f,.815f,2.76f),new Vector3(0,12,0),.70f,layer);
                    count+=Place(root,"wall_clock",new Vector3(1.35f,1.54f,.19f),Vector3.zero,1,layer);break;
                case "bedroom":
                    count+=Place(root,"alarm_clock_01",new Vector3(.16f,.714f,.52f),new Vector3(0,180,0),1,layer);break;
                case "infirmary":
                    count+=Place(root,"binder_notebook",new Vector3(.87f,1.036f,.55f),new Vector3(0,-12,0),.60f,layer);break;
                case "storage":
                    count+=Replace(root,parent,"Barrel_02",new Vector3(.59f,.012f,2.62f),Vector3.zero,.86f,layer,"Detailed staved storage barrel");
                    count+=Place(root,"Lantern_01",new Vector3(.54f,.435f,3.27f),new Vector3(0,-18,0),1,layer);break;
                case "basement":
                    if(parent.GetComponent<BasementWorld>()!=null)
                    {
                        count+=Replace(root,parent,"metal_toolbox",new Vector3(2.83f,BasementWorld.Floor+.838f,14.45f),new Vector3(0,180,0),1,layer,"Old toolbox");
                        count+=Replace(root,parent,"combination_wrench",new Vector3(3.57f,BasementWorld.Floor+.840f,14.32f),new Vector3(0,23,0),1,layer,"Wrench handle");
                        count+=Place(root,"Barrel_02",new Vector3(6.85f,BasementWorld.Floor+.008f,10.35f),Vector3.zero,1,layer);
                    }
                    else
                    {
                        count+=Place(root,"metal_toolbox",new Vector3(-1.56f,.741f,.65f),new Vector3(0,180,0),1,layer);
                        count+=Place(root,"combination_wrench",new Vector3(-1.10f,.741f,.59f),new Vector3(0,24,0),1,layer);
                    }
                    break;
                case "corridor":
                    var old=parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Radio cabinet");
                    if(old!=null)
                    {
                        var point=parent.InverseTransformPoint(old.position);var renderer=old.GetComponent<Renderer>();float baseHeight=renderer==null?point.y:parent.InverseTransformPoint(new Vector3(renderer.bounds.center.x,renderer.bounds.min.y,renderer.bounds.center.z)).y;
                        count+=Replace(root,parent,"vintage_radio_transceiver",new Vector3(point.x,baseHeight,point.z),new Vector3(0,90,0),.92f,layer,"Radio cabinet","Radio front");
                        var visual=root.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Poly Haven / vintage_radio_transceiver");
                        if(visual!=null)old.GetComponent<ShelterPoint>()?.AttachVisual(visual);
                    }
                    break;
            }
            return count;
        }
        static int Replace(Transform root,Transform furnished,string asset,Vector3 position,Vector3 angles,float scale,int layer,params string[] prefixes)
        {
            int added=Place(root,asset,position,angles,scale,layer);if(added==0)return 0;
            foreach(var renderer in furnished.GetComponentsInChildren<Renderer>())
                if(!renderer.transform.IsChildOf(root)&&prefixes.Any(prefix=>renderer.name.Replace('_',' ').StartsWith(prefix,StringComparison.OrdinalIgnoreCase)))
                {renderer.enabled=false;foreach(var shape in renderer.GetComponents<Collider>())shape.enabled=false;}
            return added;
        }
        static int Place(Transform parent,string asset,Vector3 position,Vector3 angles,float scale,int layer)
        {
            var prefab=Resources.Load<GameObject>("Environment/PolyHaven/"+asset);if(prefab==null){Debug.LogWarning("Real model prefab not imported yet: "+asset);return 0;}
            var prop=UnityEngine.Object.Instantiate(prefab,parent);prop.name="Poly Haven / "+asset;prop.transform.localPosition=position;prop.transform.localRotation=Quaternion.Euler(angles);prop.transform.localScale=Vector3.one*scale;
            foreach(var child in prop.GetComponentsInChildren<Transform>(true))child.gameObject.layer=layer;
            // Small surface props do not introduce invisible obstacles into authored walking routes.
            foreach(var collider in prop.GetComponentsInChildren<Collider>())collider.enabled=false;return 1;
        }
    }
}

