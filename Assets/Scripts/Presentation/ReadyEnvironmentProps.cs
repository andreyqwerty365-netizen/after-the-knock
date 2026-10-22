using System;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Visible replacements use original downloaded models; existing interaction roots remain intact.</summary>
    public static class ReadyEnvironmentProps
    {
        public static int InstallCorridor(CorridorWorld world)
        {
            if(world==null||world.transform.Find("Ready corridor journal")!=null)return 0;
            var original=world.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name=="Field journal");
            if(original==null)return 0;
            var prefab=Resources.Load<GameObject>("Environment/PolyHaven/binder_notebook");
            if(prefab==null)return 0;
            var holder=new GameObject("Ready corridor journal").transform;holder.SetParent(world.transform,false);
            var bottom=original.bounds.center;bottom.y=original.bounds.min.y;
            holder.localPosition=world.transform.InverseTransformPoint(bottom);
            var prop=UnityEngine.Object.Instantiate(prefab,holder,false);prop.name="Ready model: binder_notebook";
            prop.transform.localScale=Vector3.one*.41f; // original .584m open notebook fits the .24m console footprint.
            prop.transform.localRotation=Quaternion.Euler(0,-10,0);
            foreach(var child in prop.GetComponentsInChildren<Transform>(true))child.gameObject.layer=world.gameObject.layer;
            foreach(var collider in prop.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            original.enabled=false;
            original.GetComponent<ShelterPoint>()?.AttachVisual(holder);return 1;
        }

        public static int InstallBasement(BasementWorld basement)
        {
            if(basement==null||basement.transform.Find("Ready environment replacements")!=null)return 0;
            var marker=new GameObject("Ready environment replacements").transform;
            marker.SetParent(basement.transform,false);
            var engine=basement.transform.Find("Cellar generator");
            int count=0;
            // The existing service plate at local z=-.398..-.54 remains in front
            // of the imported frame's z=-.409 face, with all controls unchanged.
            count+=Replace(engine,"portable_generator",new Vector3(0,-.50f,0),Vector3.zero,1.45f,
                "Engine skid","Protective frame","Diesel housing","Fuel tank","Radiator cooling fin","Generator gauge");
            // Keep the previous authored cabinet, including its closed doors and
            // the physical blocker hiding the reserve from the entrance.
            count+=ReplaceAt(marker,basement.transform,"small_oil_can_01",
                new Vector3(1.2f,BasementWorld.Floor+.012f,10.35f),new Vector3(0,25,0),1f,"Loose oil can");
            count+=ReplaceAt(marker,basement.transform,"wooden_stool_01",
                new Vector3(4.2f,BasementWorld.Floor+.012f,13.7f),new Vector3(0,-15,0),1f,"Weathered wooden stool");
            var bench=basement.transform.Find("Damp workbench");
            count+=Replace(bench,"WoodenTable_03",new Vector3(0,-.792f,0),Vector3.zero,1f,
                "Rough bench plank","Iron bench leg","Tool drawer");
            // Keep the previous rectangular technical hatch.
            count+=ReplacePump(basement.transform);
            return count;
        }

        static int ReplacePump(Transform basement)
        {
            var original=basement.Find("Old water pump");
            var prefab=Resources.Load<GameObject>("Environment/ArtecWaterPump/WaterPump");
            if(original==null||prefab==null)return 0;
            var pump=UnityEngine.Object.Instantiate(prefab,original,false);pump.name="Ready model: Artec3D water pump";
            var point=original.GetComponent<ShelterPoint>();if(point!=null)point.VisualRoot=pump.transform;
            // Imported scan is centered in x/z, .55m across and grounded at y=0.
            // The existing interaction collider, pressure vessel and feed remain anchored.
            var originalScale=original.localScale;
            pump.transform.localScale=new Vector3(1/originalScale.x,1/originalScale.y,1/originalScale.z);
            pump.transform.localPosition=new Vector3(0,-.45f/originalScale.y,0);pump.transform.localRotation=Quaternion.identity;
            foreach(var child in pump.GetComponentsInChildren<Transform>(true))child.gameObject.layer=basement.gameObject.layer;
            foreach(var collider in pump.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            // Restore the previous neutral photographed steel. The recent olive
            // paint and reflectance gain made the whole assembly look plastic.
            var metal=basement.Find("Pump pressure vessel").GetComponent<Renderer>().sharedMaterial;
            foreach(var renderer in pump.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=metal;
            foreach(string name in new[]{"Pump pressure vessel","Pump feed"})
            {
                var part=basement.Find(name);if(part!=null)part.GetComponent<Renderer>().sharedMaterial=metal;
            }
            original.GetComponent<Renderer>().enabled=false;return 1;
        }

        static int ReplaceHatch(Transform holder,Transform basement)
        {
            var prefab=Resources.Load<GameObject>("Environment/Bunker/VaultDoor");
            var original=basement.Find("Sealed technical hatch");
            if(prefab==null||original==null)return 0;
            var source=prefab.transform.Find("Leaf");
            if(source==null)return 0;
            // Reuse the author's actual circular door and wheel as a .75m
            // inspection hatch. No frame, generated mesh or new puzzle parts.
            var hatch=UnityEngine.Object.Instantiate(source.gameObject,holder,false);
            hatch.name="Ready model: CC0 inspection hatch";
            hatch.transform.localPosition=Vector3.zero;hatch.transform.localRotation=Quaternion.identity;
            hatch.transform.localScale=Vector3.one*.30f;
            var renderers=hatch.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0){UnityEngine.Object.Destroy(hatch);return 0;}
            var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
            var anchor=original.position;
            hatch.transform.position+=new Vector3(anchor.x-bounds.center.x,anchor.y-bounds.center.y,anchor.z-.085f-bounds.min.z);
            foreach(var child in hatch.GetComponentsInChildren<Transform>(true))child.gameObject.layer=basement.gameObject.layer;
            foreach(var collider in hatch.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var materials=hatch.AddComponent<ReadyPropMaterialOwner>();
            foreach(var renderer in renderers)materials.Apply(renderer);
            original.GetComponent<Renderer>().enabled=false;return 1;
        }

        static int Replace(Transform original,string asset,Vector3 localPosition,Vector3 angles,float scale,params string[] names)
        {
            if(original==null)return 0;
            var instance=Place(original,asset,localPosition,angles,scale);
            if(instance==null)return 0;
            HideOriginals(original,instance,names);return 1;
        }

        static int ReplaceAt(Transform holder,Transform furnished,string asset,Vector3 position,Vector3 angles,float scale,params string[] names)
        {
            var instance=Place(holder,asset,position,angles,scale);
            if(instance==null)return 0;
            HideOriginals(furnished,instance,names);return 1;
        }

        static void HideOriginals(Transform furnished,Transform replacement,string[] names)
        {
            foreach(var renderer in furnished.GetComponentsInChildren<Renderer>(true))
                if(!renderer.transform.IsChildOf(replacement)&&names.Any(name=>renderer.name==name))renderer.enabled=false;
            // Preserve all authored colliders and ShelterPoints: generator controls
            // and the cabinet's occlusion depend on these existing physical roots.
        }

        static Transform Place(Transform parent,string asset,Vector3 position,Vector3 angles,float scale)
        {
            var prefab=Resources.Load<GameObject>("Environment/ReadyEnvironment/"+asset);
            if(prefab==null){Debug.LogWarning("Ready environment model needs importing: "+asset);return null;}
            var prop=UnityEngine.Object.Instantiate(prefab,parent,false);prop.name="Ready model: "+asset;
            prop.transform.localPosition=position;prop.transform.localRotation=Quaternion.Euler(angles);prop.transform.localScale=Vector3.one*scale;
            foreach(var child in prop.GetComponentsInChildren<Transform>(true))child.gameObject.layer=parent.gameObject.layer;
            foreach(var collider in prop.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            return prop.transform;
        }
    }
}

