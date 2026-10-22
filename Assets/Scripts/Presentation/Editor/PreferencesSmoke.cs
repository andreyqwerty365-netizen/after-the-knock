#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class PreferencesSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("PREFERENCES_FAIL: "+message);}
        public static void Run()
        {
            var saved=GamePreferences.Capture();
            try
            {
                foreach(string key in GamePreferences.FloatKeys)PlayerPrefs.DeleteKey(key);
                foreach(string key in GamePreferences.IntKeys)PlayerPrefs.DeleteKey(key);
                GamePreferences.ResetControls();
                Need(!GamePreferences.Retro&&GamePreferences.Blur==0&&GamePreferences.Distortion==0,"default profile is sharp and native");
                float grade=GamePreferences.Grade,grain=GamePreferences.Grain,vignette=GamePreferences.Vignette;
                GamePreferences.Set("camera_blur",.8f);Need(GamePreferences.Grade==grade&&GamePreferences.Grain==grain&&GamePreferences.Vignette==vignette&&!GamePreferences.Retro,"blur cannot alter grading, grain, vignette or pixel grid");
                GamePreferences.SetRetro(true);Need(GamePreferences.Blur==.8f&&GamePreferences.Grade==grade,"retro cannot change the lens settings");
                PlayerPrefs.SetFloat("camera_grade",float.NaN);Need(GamePreferences.Grade==.45f,"invalid numeric preferences fall back safely");
                Need(GamePreferences.Rebind("interact",KeyCode.J),"key can be rebound");Need(GamePreferences.Key("interact")==KeyCode.J&&GamePreferences.Key("journal")==KeyCode.E,"conflicting keys swap rather than losing an action");
                Need(!GamePreferences.Rebind("interact",KeyCode.Escape)&&!GamePreferences.Rebind("interact",KeyCode.None),"pause and empty inputs remain protected");
                var profile=GamePreferences.Capture();GamePreferences.ResetControls();GamePreferences.SetRetro(false);GamePreferences.Restore(profile);Need(GamePreferences.Key("interact")==KeyCode.J&&GamePreferences.Retro,"profile snapshot restores int and float preferences together");
                var font=Resources.Load<Font>("Fonts/RobotoSlab");Need(font!=null,"Roboto Slab is bundled");font.RequestCharactersInTexture("После стука Ёё",32);foreach(char letter in "После стукаЁё")Need(font.HasCharacter(letter),"heading font contains Cyrillic glyph "+letter);
                Need(Resources.Load<TextAsset>("Fonts/RobotoSlab-LICENSE")!=null,"font license ships with the build");
                foreach(string kind in new[]{"wood","woodfloor","plaster","paint","metal","tile","wallpaper"})
                {var material=ShelterSurfaceMaterials.Create(kind,Color.white);try{Need(material.mainTexture!=null&&material.GetTexture("_BumpMap")!=null&&material.GetTexture("_RoughnessMap")!=null,"surface maps present: "+kind);Need(material.shader.isSupported,"surface shader is supported: "+kind);}finally{UnityEngine.Object.DestroyImmediate(material);}}
                GamePreferences.Restore(saved);Debug.Log("PREFERENCES_SMOKE_OK: independent optics, native default, safe rebinding, typed snapshots, Cyrillic font and material maps");EditorApplication.Exit(0);
            }
            catch(Exception error){GamePreferences.Restore(saved);Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
