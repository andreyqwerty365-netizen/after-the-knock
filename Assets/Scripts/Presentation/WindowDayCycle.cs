using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    public sealed class WindowDayCycle : MonoBehaviour
    {
        Material material;
        public static bool MoonVisible(int day,string weather)=>day%4==2&&(weather=="clear"||weather=="clearing");
        public static WindowDayCycle Install(Renderer renderer)
        {
            var cycle=renderer.gameObject.AddComponent<WindowDayCycle>();
            cycle.material=new Material(Resources.Load<Shader>("Shaders/WindowSurface")){name="Day and night exterior"};
            cycle.material.SetTexture("_DayTex",Resources.Load<Texture2D>("Art/Textures/window_day"));
            cycle.material.SetTexture("_NightTex",Resources.Load<Texture2D>("Art/Textures/window_night"));
            cycle.material.SetColor("_Color",Color.white);cycle.material.SetFloat("_DayBlend",1);
            renderer.sharedMaterial=cycle.material;renderer.shadowCastingMode=ShadowCastingMode.Off;return cycle;
        }
        public void SetDaylight(float blend,bool moon)
        {material.SetFloat("_DayBlend",blend);material.SetFloat("_Moon",moon?1:0);}
        public void SetDaylight(float blend,bool moon,string weather)
        {SetDaylight(blend,moon);material.SetFloat("_Rain",weather=="acid_rain"?1:0);}
        void OnDestroy(){if(material!=null)RoomStage.Dispose(material);}
    }
}
