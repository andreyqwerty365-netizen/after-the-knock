using System;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    public static class LightingSmoke
    {
        public static void Run()
        {
            var type = Type.GetType("AfterTheKnock.CorridorLighting,Assembly-CSharp");
            Need(type != null, "CorridorLighting is missing: day/night atmosphere has not been implemented.");
            Need(type.GetProperty("DayBounceIntensity") != null, "Day window bounce is missing: shadowed doors are unreadable in the actual daylight capture.");
            var root = new GameObject("Lighting smoke");
            try
            {
                var font = Font.CreateDynamicFontFromOSFont("Segoe UI", 20);
                var world = CorridorWorld.Build(root.transform, font, _ => { }, _ => { });
                var component = (Component)type.GetMethod("Install", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { world });
                var setTime = type.GetMethod("SetTime");
                setTime.Invoke(component, new object[] { 12 * 60, "clear" });
                float dayAmbient = RenderSettings.ambientLight.maxColorComponent;
                float sun = Value<float>(type, component, "SunIntensity");
                Need(!Value<bool>(type, component, "IsNight"), "Noon must be daylight.");
                Need(Value<float>(type, component, "DayBlend") > .99f, "Noon daylight blend must be complete.");
                Need(Value<int>(type, component, "ActiveBeamCount") >= 2, "Daylight must have visible window shafts.");
                Need(sun > .1f, "Sun must illuminate the floor from the window.");
                Need(Value<float>(type, component, "DayBounceIntensity") < .001f, "No room-wide detached bounce lamps.");
                Need(dayAmbient < .001f, "Daylight and candles supply all illumination; ambient stays zero.");
                setTime.Invoke(component, new object[] { 23 * 60, "clear" });
                Need(Value<bool>(type, component, "IsNight"), "23:00 must be night.");
                Need(Value<float>(type, component, "DayBlend") < .01f, "Night must contain no daylight blend.");
                Need(Value<int>(type, component, "ActiveSunBeamCount") == 0, "Sun shafts must disappear at night.");
                Need(Value<float>(type, component, "MoonIntensity") < .001f, "Ordinary nights have candle light without moonlight.");
                type.GetMethod("SetDay").Invoke(component,new object[]{2});
                setTime.Invoke(component, new object[] { 23 * 60, "clear" });
                Need(Value<int>(type, component, "ActiveBeamCount") >= 2, "Weak moon shafts must remain visible through the blinds, as in the night reference.");
                Need(Value<float>(type, component, "ShaftStrength") > 0 && Value<float>(type, component, "ShaftStrength") < .2f, "Night shafts must be substantially weaker than daylight shafts.");
                Need(Value<float>(type, component, "MoonIntensity") > 0 && Value<float>(type, component, "MoonIntensity") < .2f, "Moon is a faint secondary night source.");
                Need(Value<float>(type, component, "SunIntensity") < .001f, "No sun illumination at night.");
                Need(Value<float>(type, component, "DayBounceIntensity") < .001f, "All scattered daylight must be zero at night.");
                Need(RenderSettings.ambientLight.maxColorComponent < .012f, "Night must be almost black.");
                var wax=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle pool")||l.name.StartsWith("Candle / stair approach")).ToArray();
                var ceiling=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).ToArray();
                Need(wax.Length==7&&wax.All(l=>l.enabled&&l.intensity>.5f&&l.shadows!=LightShadows.None),"Four wall and three stair/cellar wax lights illuminate the night with real shadows.");
                Need(ceiling.Length==3,"Three downloaded chandeliers have real bulb light sources.");
                world.Lighting.SetAtmosphere(0,0);
                Need(ceiling.All(l=>!l.enabled&&l.intensity<.001f)&&wax.All(l=>l.enabled),"Generator loss darkens chandeliers and preserves every reserve candle.");
                foreach(var glow in world.GetComponentsInChildren<GeneratorFixtureGlow>())
                    Need(glow.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).All(m=>m.GetColor("_EmissionColor").maxColorComponent<.001f),"Ceiling emission is off together with generator power.");
                world.Lighting.SetAtmosphere(1,0);
                Need(ceiling.All(l=>l.enabled&&l.intensity>2f),"Restoring generator power relights all actual ceiling light pools.");
                setTime.Invoke(component, new object[] { 12 * 60, "acid_rain" });
                Need(Value<float>(type, component, "SunIntensity") < sun * .7f, "Acid rain must dim the sun.");
                Need(Value<int>(type, component, "ActiveBeamCount") >= 2, "Overcast daylight retains muted shafts.");
                setTime.Invoke(component, new object[] { 12 * 60 + 3 * 1440, "clear" });
                Need(!Value<bool>(type, component, "IsNight"), "Time must wrap correctly after multiple days.");
                Debug.Log("LIGHTING_SMOKE_OK: physical reserve candles and generator-controlled chandeliers, zero ambient fill, weak lunar shafts, weather attenuation");
                EditorApplication.Exit(0);
            }
            catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static T Value<T>(Type type, Component target, string property) => (T)type.GetProperty(property).GetValue(target);
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
