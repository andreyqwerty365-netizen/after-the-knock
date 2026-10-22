#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class MenuBrandLayoutSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("MENU_BRAND_LAYOUT_FAIL: "+message);}
        static Text Label(Transform parent,string name,int size,Vector2 dimensions,float top)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));node.transform.SetParent(parent,false);var text=node.GetComponent<Text>();
            text.font=Resources.Load<Font>("Fonts/RobotoSlab");text.text=name;text.fontSize=size;text.gameObject.AddComponent<PreferenceTextSize>().Configure(size);
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.06f,1);text.rectTransform.pivot=new Vector2(0,1);text.rectTransform.anchoredPosition=new Vector2(0,-top);text.rectTransform.sizeDelta=dimensions;return text;
        }
        static float Top(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners[1].y;}
        static float Bottom(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners[0].y;}
        public static void Run()
        {
            var preferences=GamePreferences.Capture();GameObject root=null;MenuBrandLayout layout=null;bool success=false;
            try
            {
                GamePreferences.Set("text_scale",1);root=new GameObject("Menu branding acceptance",typeof(RectTransform));((RectTransform)root.transform).sizeDelta=new Vector2(1440,900);
                var logo=Label(root.transform,"ПОСЛЕ\nСТУКА",70,new Vector2(420,176),35);logo.lineSpacing=.88f;logo.verticalOverflow=VerticalWrapMode.Overflow;var caption=Label(root.transform,"НАСТРОЙКИ",18,new Vector2(380,30),224);
                var nav=new GameObject("Menu navigation",typeof(RectTransform)).GetComponent<RectTransform>();nav.SetParent(root.transform,false);nav.anchorMin=new Vector2(.06f,0);nav.anchorMax=new Vector2(.39f,1);nav.offsetMin=new Vector2(0,24);nav.offsetMax=new Vector2(0,-268);
                layout=root.AddComponent<MenuBrandLayout>();layout.Configure(logo,caption);layout.SetNavigation(nav);
                typeof(MenuBrandLayout).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(layout,null);
                Need(logo.rectTransform.sizeDelta.y==176&&caption.rectTransform.anchoredPosition.y==-224&&nav.offsetMax.y==-268,"normal scale preserves the authored layout");
                foreach(var dimensions in new[]{new Vector2(1280,720),new Vector2(1920,1080),new Vector2(2560,1440),new Vector2(2560,1080)})
                {
                    ((RectTransform)root.transform).sizeDelta=dimensions;
                    foreach(float scale in new[]{.85f,1f,1.4f})
                    {
                        GamePreferences.Set("text_scale",scale);Need(logo.fontSize==Mathf.RoundToInt(70*scale)&&caption.fontSize==Mathf.RoundToInt(18*scale),"heading text follows the accessibility size");
                        Need(logo.preferredHeight<=logo.rectTransform.rect.height+1,"title glyph metrics fit the allocated scaled height");
                        Need(Bottom(logo.rectTransform)>=Top(caption.rectTransform)+12,"scaled caption clears the full title rectangle");Need(Bottom(caption.rectTransform)>=Top(nav)+13,"navigation starts below the caption");
                    }
                }
                GamePreferences.Set("text_scale",1);Need(logo.rectTransform.sizeDelta.y==176&&caption.rectTransform.anchoredPosition.y==-224&&nav.offsetMax.y==-268,"returning to normal size restores exact original coordinates");success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(layout!=null)typeof(MenuBrandLayout).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(layout,null);if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);}
            if(success)Debug.Log("MENU_BRAND_LAYOUT_SMOKE_OK: 85–140% text, live brand/caption/navigation spacing at four sizes, unchanged normal layout");EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
