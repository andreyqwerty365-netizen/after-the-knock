using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterTheKnock
{
    /// <summary>Local wall candles reveal the dogleg and first steps independently of electric power.</summary>
    public sealed class StairApproachLighting : MonoBehaviour
    {
        public static void Install(CorridorWorld world)
        {
            if(world.GetComponent<StairApproachLighting>()!=null)return;
            var component=world.gameObject.AddComponent<StairApproachLighting>();
            component.CreateCandle("hall",new Vector3(1.48f,1.92f,2.15f));
            component.CreateCandle("landing",new Vector3(4.17f,1.44f,4.90f));
            // The stair enclosure blocks the top flame from lighting the cellar.
            // A visible reserve sconce carries that route to the generator and workbench.
            component.CreateCandle("cellar",new Vector3(4.10f,BasementWorld.Floor+1.72f,9.58f));
        }
        void CreateCandle(string location,Vector3 position)
        {
            var prefab=Resources.Load<GameObject>("Environment/Candleholders/WallSconce");
            if(prefab==null)throw new InvalidOperationException("Import real Poly Haven sconces with CandleholderImport.Prepare.");
            var root=Instantiate(prefab,transform,false);root.name="Wall candlestick / "+location;
            root.transform.localPosition=position-new Vector3(0,.14f,0);root.transform.localRotation=Quaternion.Euler(0,-90,0);
            CandleFlameMotion.Install(root);
            var anchor=root.transform.Find("Wick light anchor");
            if(anchor==null)throw new InvalidOperationException("Imported wall candle is missing its visible wick anchor.");
            var lightObject=new GameObject("Candle / stair approach / "+location);lightObject.transform.SetParent(root.transform,false);lightObject.transform.localPosition=anchor.localPosition;
            var lamp=lightObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1f,.79f,.46f);lamp.intensity=location=="landing"?1.35f:location=="cellar"?1.25f:1.05f;lamp.range=location=="cellar"?7.6f:location=="landing"?6.2f:4.4f;
            lamp.renderMode=LightRenderMode.ForcePixel;lamp.shadows=LightShadows.Soft;lamp.shadowBias=.02f;lamp.shadowNormalBias=.04f;
            GetComponent<CorridorLighting>()?.RegisterReserveCandle(lamp);
        }
    }
}
