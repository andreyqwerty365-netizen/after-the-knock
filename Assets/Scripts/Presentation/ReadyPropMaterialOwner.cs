using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Own calibrated material instances; downloaded source assets stay immutable.</summary>
    [ExecuteAlways]
    public sealed class ReadyPropMaterialOwner : MonoBehaviour
    {
        readonly Dictionary<Material,Material> instances=new Dictionary<Material,Material>();
        public Material PaintedSteel(Material original)
        {
            if(instances.TryGetValue(original,out var material))return material;
            material=new Material(original){name=original.name+" / single-bulb painted finish"};
            // Preserve all photographed albedo variation. Its original linear
            // reflectance is only .03-.07: neutral gain calibrates the dark paint
            // for direct illumination without adding emission or ambient fill.
            material.SetColor("_Color",new Color(1.9f,1.9f,1.9f));
            material.SetFloat("_Metallic",.08f);material.SetFloat("_AlbedoDetailStrength",1f);
            material.SetFloat("_RoughnessScale",1.2f);material.SetFloat("_NormalStrength",.08f);
            instances.Add(original,material);return material;
        }
        public void Apply(Renderer renderer)
        {
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=PaintedSteel(slots[i]);
            renderer.sharedMaterials=slots;
        }
        void OnDestroy()
        {
            foreach(var material in instances.Values)
            {
                if(material==null)continue;
                if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);
            }
            instances.Clear();
        }
    }
}
