using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterTheKnock
{
    /// <summary>Small independent motion and warm glow for actual flame renderers.</summary>
    public sealed class CandleFlameMotion : MonoBehaviour
    {
        readonly List<Material> owned=new List<Material>();
        public static void Install(GameObject fixture)
        {
            if(fixture.GetComponent<CandleFlameMotion>()!=null)return;
            var motion=fixture.AddComponent<CandleFlameMotion>();
            var shader=Resources.Load<Shader>("Shaders/CandleFlame");
            foreach(var renderer in fixture.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                bool flameOnly=slots.Length>0;
                for(int i=0;i<slots.Length;i++)
                {
                    var source=slots[i];if(source==null||!source.name.ToLowerInvariant().Contains("flame")){flameOnly=false;continue;}
                    var material=new Material(source);material.shader=shader;material.color=new Color(1,.94f,.78f);
                    material.SetColor("_EmissionColor",new Color(1.75f,1.68f,1.42f));material.SetFloat("_Phase",Random.value*12f);
                    material.SetFloat("_Sway",.0018f);slots[i]=material;motion.owned.Add(material);
                }
                // Source prefabs were previously imported with all casting disabled. Restore
                // solid holder shadows explicitly; the transparent fire itself never casts.
                renderer.shadowCastingMode=flameOnly?ShadowCastingMode.Off:ShadowCastingMode.On;
                renderer.sharedMaterials=slots;
            }
        }
        void OnDestroy(){foreach(var material in owned)if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
    }
}
