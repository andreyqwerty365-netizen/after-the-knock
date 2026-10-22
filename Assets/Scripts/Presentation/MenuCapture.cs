using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureMenus(string dir)
        {
            Directory.CreateDirectory(dir);
            GamePreferences.Set("image_shake",.25f);
            GamePreferences.Set("image_flashes",.45f);
            foreach(var resolution in new[]{new Vector2Int(1280,800),new Vector2Int(1920,1080),new Vector2Int(1024,768)})
            {
                Screen.SetResolution(resolution.x,resolution.y,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
                ReturnToMenu();yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();
                if(!CaptureCheck(MenuTargetsVisible(menuUI)&&MenuSectionFits(menuUI),"main menu fits without scrolling at "+resolution))yield break;
                Capture(Path.Combine(dir,"main_"+resolution.x+".png"));yield return new WaitForSecondsRealtime(.2f);
                var backdrop=GetComponentInChildren<MenuBackdrop>();
                if(!CaptureCheck(backdrop!=null&&backdrop.Host is SkinnedMeshRenderer&&backdrop.Eye.enabled,"live skeletal corridor backdrop"))yield break;
                if(!CaptureCheck(backdrop.Door!=null&&Quaternion.Angle(backdrop.Door.localRotation,Quaternion.identity)>65,"entrance remains physically open"))yield break;
                if(resolution.x==1920)
                {
                    var lightning=backdrop.GetComponentsInChildren<Light>().Single(l=>l.name=="Menu storm / outside lightning");
                    float deadline=Time.unscaledTime+24;
                    while(lightning.intensity<.7f&&Time.unscaledTime<deadline)yield return null;
                    if(!CaptureCheck(lightning.enabled&&lightning.intensity>.7f,"distant storm animates behind the villain"))yield break;
                    CaptureBasementFrame(Path.Combine(dir,"storm_1920.png"));
                    GamePreferences.Set("image_flashes",0);yield return null;yield return null;
                    if(!CaptureCheck(!lightning.enabled&&lightning.intensity==0,"zero flashes setting disables lightning"))yield break;
                    GamePreferences.Set("image_flashes",.45f);
                }
                var startingCamera=backdrop.Eye.transform.localPosition;
                var startingHead=backdrop.Host.GetComponent<SkinnedMeshRenderer>().bones.First(b=>b.name=="mixamorig:Head").localRotation;
                yield return new WaitForSecondsRealtime(3);
                if(!CaptureCheck(Vector3.Distance(startingCamera,backdrop.Eye.transform.localPosition)>.0001f,"menu camera moves slowly"))yield break;
                if(!CaptureCheck(Quaternion.Angle(startingHead,backdrop.Host.GetComponent<SkinnedMeshRenderer>().bones.First(b=>b.name=="mixamorig:Head").localRotation)>.01f,"skeletal figure has subtle motion"))yield break;
                GamePreferences.Set("image_shake",0);yield return null;
                var fixedCamera=backdrop.Eye.transform.localPosition;
                yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(Vector3.Distance(fixedCamera,backdrop.Eye.transform.localPosition)<.00001f,"zero motion preference fixes the menu camera"))yield break;
                GamePreferences.Set("image_shake",.25f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Настройки")),"main settings pointer"))yield break;
                yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();
                var master=modalUI.GetComponentsInChildren<Slider>().Single(s=>s.name.Contains("volume_master"));
                var sliderRect=master.GetComponent<RectTransform>();float fraction=master.value>.5f?.25f:.75f;
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,sliderRect.TransformPoint(new Vector2(Mathf.Lerp(sliderRect.rect.xMin+8,sliderRect.rect.xMax-8,fraction),0))),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
                if(!CaptureCheck(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(master.transform),"pointer reaches sound slider"))yield break;
                ExecuteEvents.Execute(master.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(master.gameObject,pointer,ExecuteEvents.pointerUpHandler);yield return null;
                if(!CaptureCheck(Mathf.Abs(PlayerPrefs.GetFloat("volume_master")-fraction)<.025f&&Mathf.Abs(atmosphere.MasterVolume-fraction)<.025f,"sound pointer persists and applies volume"))yield break;
                var captions=modalUI.GetComponentInChildren<Toggle>();bool wasOn=captions.isOn;
                if(!CaptureCheck(CaptureClick(captions.gameObject)&&captions.isOn!=wasOn,"sound captions pointer toggles"))yield break;
                if(!CaptureCheck(MenuTargetsVisible(modalUI),"sound buttons onscreen at "+resolution))yield break;
                Capture(Path.Combine(dir,"sound_"+resolution.x+".png"));yield return new WaitForSecondsRealtime(.2f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Изображение")),"image tab pointer"))yield break;
                yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(modalUI.GetComponentsInChildren<Slider>().Length==8,"eight independent image controls"))yield break;
                var imageScroll=modalUI.GetComponentInChildren<ScrollRect>();
                if(!CaptureCheck(imageScroll!=null&&imageScroll.content.rect.height>imageScroll.viewport.rect.height,"image settings have scrollable content"))yield break;
                Capture(Path.Combine(dir,"image_"+resolution.x+".png"));yield return new WaitForSecondsRealtime(.2f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Управление")),"controls tab pointer"))yield break;
                yield return new WaitForSecondsRealtime(.3f);Capture(Path.Combine(dir,"controls_"+resolution.x+".png"));yield return new WaitForSecondsRealtime(.2f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Вернуться в меню"))&&menuUI.activeInHierarchy,"settings return to title"))yield break;
                BeginGame();ShowPause();yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(!backdrop.gameObject.activeInHierarchy&&World.Eye.enabled,"entering gameplay disables corridor backdrop"))yield break;
                if(!CaptureCheck(MenuTargetsVisible(modalUI)&&!MovementEnabled&&modalUI.GetComponentsInChildren<Slider>().Length==0,"pause controls fit without inline settings"))yield break;
                Capture(Path.Combine(dir,"pause_"+resolution.x+".png"));yield return new WaitForSecondsRealtime(.2f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Настройки")),"pause settings pointer"))yield break;
                yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Вернуться к паузе")),"settings return to pause pointer"))yield break;
                yield return new WaitForSecondsRealtime(.3f);
                if(!CaptureCheck(CaptureClick(MenuCaptureButton("Продолжить"))&&MovementEnabled,"resume pointer restores walking"))yield break;
                Debug.Log("MENU_PLAYER_OK: "+resolution+" pointer controls, persisted audio, captions, tabs, pause and resume");
            }
            RestoreCapturePreferences();Debug.Log("MENU_CAPTURE_OK: main, pause and three settings sections at 1280x800, 1920x1080 and 1024x768");Application.Quit(0);
        }
        GameObject MenuCaptureButton(string label)
        {var root=modalUI!=null?modalUI:menuUI;return root.GetComponentsInChildren<Button>().First(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text==label)).gameObject;}
        bool MenuTargetsVisible(GameObject root)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var button in root.GetComponentsInChildren<Button>())
            {
                var rect=button.GetComponent<RectTransform>();var corners=new Vector3[4];rect.GetWorldCorners(corners);
                if(corners.Any(p=>p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)){Debug.Log("MENU_OFFSCREEN: "+button.name);return false;}
                var scroll=button.GetComponentInParent<ScrollRect>();if(scroll!=null){var viewportCorners=new Vector3[4];scroll.viewport.GetWorldCorners(viewportCorners);if(corners[0].y<viewportCorners[0].y-1||corners[2].y>viewportCorners[2].y+1){Debug.Log("MENU_CLIPPED: "+button.name);return false;}}
            }
            return true;
        }
        bool MenuSectionFits(GameObject root)
        {
            Canvas.ForceUpdateCanvases();var scroll=root.GetComponentInChildren<ScrollRect>();if(scroll==null)return true;
            if(scroll.content.rect.height>scroll.viewport.rect.height+1){Debug.Log("MENU_SECTION_OVERFLOW: "+scroll.content.rect.height+" > "+scroll.viewport.rect.height);return false;}
            return true;
        }
    }
}
