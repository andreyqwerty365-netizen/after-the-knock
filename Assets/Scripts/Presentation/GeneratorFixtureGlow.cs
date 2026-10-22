using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Bulb glow fades together with the actual generator-powered light pool.</summary>
    public sealed class GeneratorFixtureGlow : MonoBehaviour
    {
        readonly List<Material> owned=new List<Material>();
        public static void Install(GameObject fixture)
        {
            var glow=fixture.AddComponent<GeneratorFixtureGlow>();
            foreach(var renderer in fixture.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    if(slots[i]==null)continue;
                    var material=new Material(slots[i]);slots[i]=material;glow.owned.Add(material);
                    material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);
                    // Preserve the imported mask of the original light-colored bulb UV islands.
                }
                renderer.sharedMaterials=slots;
            }
        }
        public void SetPower(float power)
        {
            foreach(var material in owned)
                material.SetColor("_EmissionColor",new Color(1.35f,1.16f,.78f)*power*(material.name.Contains("glass")?.06f:1));
        }
        void OnDestroy(){foreach(var material in owned)if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
    }
}
