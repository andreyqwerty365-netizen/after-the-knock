using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    // A separate instance of the proven manipulator, with its own materials and water state.
    public sealed class StoryWaterAppearance:MonoBehaviour
    {
        readonly List<Material> owned=new List<Material>();
        public static void Install(FuelTransferMechanism mechanism)
        {
            mechanism.name="Drinking water / dedicated clean canister";mechanism.transform.localPosition=new Vector3(0,-35,0);
            var appearance=mechanism.gameObject.AddComponent<StoryWaterAppearance>();
            foreach(var renderer in mechanism.GetComponentsInChildren<Renderer>(true))
            {
                bool vessel=renderer.transform.name.Contains("Actual recovered fuel"),stream=renderer is LineRenderer;
                bool canister=renderer.transform.IsChildOf(mechanism.Part("tilt").parent);
                if(!vessel&&!stream&&!canister)continue;
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    if(materials[i]==null)continue;var m=new Material(materials[i]);appearance.owned.Add(m);m.name="Drinking water / "+m.name;
                    if(m.HasProperty("_Color"))m.color=stream||vessel?new Color(.23f,.65f,.84f,.9f):new Color(.28f,.62f,.78f);
                    if(canister&&m.HasProperty("_MainTex"))m.SetTexture("_MainTex",null);materials[i]=m;
                }
                renderer.sharedMaterials=materials;
            }
            mechanism.InspectionLight.color=new Color(.82f,.94f,1);
            var label=new GameObject("Explicit drinking water marking");label.transform.SetParent(mechanism.Part("tilt").parent,false);label.transform.localPosition=new Vector3(-.10f,-.21f,-.173f);
            var text=label.AddComponent<TextMesh>();text.text="ПИТЬЕВАЯ\nВОДА";text.characterSize=.012f;text.fontSize=44;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=Color.white;
        }
        void OnDestroy(){foreach(var material in owned)if(material!=null)Destroy(material);}
    }
}
