#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class MenuSmoke
    {
        public static void Run()
        {
            GameObject root=null;
            float saved=PlayerPrefs.GetFloat("volume_master",.8f);
            float subtitles=PlayerPrefs.GetFloat("sound_subtitles",1);
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Menu acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");
                Need(root.GetComponentsInChildren<MonoBehaviour>().Any(m=>m.GetType().Name=="MenuBackdrop"),"title has a live 3D backdrop");
                var backdrop=root.GetComponentInChildren<MenuBackdrop>();
                var architecture=backdrop.transform.Find("Our corridor from the stair landing");
                Need(backdrop.RoomId=="corridor"&&architecture!=null&&architecture.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh!=null).Sum(m=>m.sharedMesh.vertexCount)>1000&&architecture.Find("Entrance carved door")!=null,"menu shows the imported corridor architecture and its entrance");
                Need(backdrop.Door!=null&&Quaternion.Angle(backdrop.Door.localRotation,Quaternion.identity)>65,"end door is physically open onto the night");
                var skin=backdrop.Host as SkinnedMeshRenderer;
                Need(skin!=null&&skin.sharedMesh.vertexCount>1000&&skin.bones.Length>10,"far-end figure is the supplied skeletal 3D model");
                var poseMesh=new Mesh();skin.BakeMesh(poseMesh,true);var posedBounds=new Bounds(skin.transform.TransformPoint(poseMesh.vertices[0]),Vector3.zero);
                foreach(var vertex in poseMesh.vertices)posedBounds.Encapsulate(skin.transform.TransformPoint(vertex));
                UnityEngine.Object.DestroyImmediate(poseMesh);
                Need(Mathf.Abs(posedBounds.size.y-1.94f)<.005f,"standing villain is exactly 1.94 metres; actual "+posedBounds.size.y);
                Need(Mathf.Abs(backdrop.transform.InverseTransformPoint(posedBounds.min).y-.026f)<.005f,"posed figure stands on the runner; soles "+backdrop.transform.InverseTransformPoint(posedBounds.min).y);
                var top=backdrop.Eye.WorldToViewportPoint(new Vector3(posedBounds.center.x,posedBounds.max.y,posedBounds.center.z));
                var bottom=backdrop.Eye.WorldToViewportPoint(new Vector3(posedBounds.center.x,posedBounds.min.y,posedBounds.center.z));
                Need(top.y-bottom.y>.20f,"villain occupies at least a fifth of the frame height");
                var sideLight=backdrop.GetComponentsInChildren<Light>().SingleOrDefault(l=>l.type==LightType.Spot);
                Need(sideLight!=null&&sideLight.transform.localPosition.x<0&&sideLight.transform.localPosition.y>2.3f,"only a dim upper-right spotlight picks out the villain");
                Need(backdrop.GetComponentsInChildren<Light>().Any(l=>l.transform.localPosition.z<-12),"lightning originates outdoors beyond the open door");
                Need(backdrop.Eye.transform.localPosition.z>2&&backdrop.transform.InverseTransformPoint(skin.bounds.center).z<-9,"shot spans the corridor from its beginning to its far end");
                foreach(float aspect in new[]{4f/3,16f/10,16f/9,21f/9})
                {
                    backdrop.Eye.aspect=aspect;var hostPoint=backdrop.Eye.WorldToViewportPoint(skin.bounds.center);
                    Need(hostPoint.x>.4f&&hostPoint.x<.72f&&hostPoint.y>.15f&&hostPoint.y<.8f&&hostPoint.z>0,"far-end model remains in the clear central vista at "+aspect);
                    var feet=backdrop.Eye.WorldToViewportPoint(new Vector3(skin.bounds.center.x,skin.bounds.min.y,skin.bounds.center.z));
                    Need(feet.y>0,"full figure stays within the frame");
                }
                Need(backdrop.GetComponentsInChildren<Light>().All(l=>l.cullingMask==(1<<MenuBackdrop.Layer)),"menu lighting stays isolated from gameplay");
                Need(!root.GetComponentsInChildren<Image>().Any(i=>i.name=="Menu frame"&&i.color.a>.5f),"title leaves the room visible instead of covering it with a panel");
                Button(root,"Настройки").onClick.Invoke();
                Need(!view.MovementEnabled,"settings from title must keep walking disabled");
                Need(root.GetComponentsInChildren<Slider>().Length==3,"sound opens as its own settings section");
                var master=root.GetComponentsInChildren<Slider>().Single(s=>s.name.Contains("volume_master"));
                Canvas.ForceUpdateCanvases();
                Need(master.handleRect.rect.height<=master.GetComponent<RectTransform>().rect.height,"slider handle stays within its own control");
                master.value=.31f;
                Need(Mathf.Abs(PlayerPrefs.GetFloat("volume_master")-.31f)<.001f,"sound control persists changes");
                Button(root,"Изображение").onClick.Invoke();
                Need(root.GetComponentsInChildren<Slider>().Length==8,"image has independent brightness, flash, motion, grade, grain, vignette, blur, distortion and geometry controls");
                Need(root.GetComponentsInChildren<Toggle>().Any(t=>t.name=="Setting: camera_retro"),"retro has a separate optional toggle");
                Button(root,"Экран").onClick.Invoke();Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Choice: Разрешение:")),"display resolution is adjustable");
                Button(root,"Управление").onClick.Invoke();Need(root.GetComponentsInChildren<Slider>().Any(s=>s.name.Contains("text_scale")),"text size is adjustable");
                Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Choice: Осмотреть / открыть")),"keys can be rebound from settings");
                Button(root,"Звук").onClick.Invoke();
                Need(Mathf.Abs(root.GetComponentsInChildren<Slider>().Single(s=>s.name.Contains("volume_master")).value-.31f)<.001f,"switching sections retains sound settings");
                var toggle=root.GetComponentInChildren<Toggle>();Need(toggle!=null,"sound captions have a toggle");toggle.isOn=!toggle.isOn;
                Need((PlayerPrefs.GetFloat("sound_subtitles")>.5f)==toggle.isOn,"caption toggle persists state");
                Button(root,"Вернуться в меню").onClick.Invoke();Need(Button(root,"Начать историю")!=null,"title settings return to title");
                view.BeginGame();typeof(ShelterView).GetMethod("ShowPause",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Need(!backdrop.gameObject.activeInHierarchy&&view.World.Eye.enabled,"gameplay disables the menu scene and restores its camera");
                Need(!view.MovementEnabled,"pause stops walking");
                Need(root.GetComponentsInChildren<Slider>().Length==0,"pause keeps settings out of game actions");
                Button(root,"Настройки").onClick.Invoke();Button(root,"Вернуться к паузе").onClick.Invoke();
                Need(root.GetComponentsInChildren<Slider>().Length==0,"settings return to compact pause");
                Canvas.ForceUpdateCanvases();
                foreach(var button in root.GetComponentsInChildren<Button>())
                {
                    var rect=button.GetComponent<RectTransform>();Need(rect.rect.height>=34,"button has a comfortable target: "+button.name);
                    var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    Need(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"pause action is onscreen: "+button.name);
                }
                Button(root,"Продолжить").onClick.Invoke();Need(view.MovementEnabled,"resume restores walking");
                Debug.Log("MENU_SMOKE_OK: separate title/pause/settings, persisted sound and captions, section navigation, onscreen controls and resume");
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);return;}
            finally{PlayerPrefs.SetFloat("volume_master",saved);PlayerPrefs.SetFloat("sound_subtitles",subtitles);PlayerPrefs.Save();if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(0);
        }
        static Button Button(GameObject root,string label)
        {
            var button=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text==label));
            Need(button!=null,"reachable action: "+label);return button;
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("MENU_SMOKE_FAIL: "+message);}
        public static void Render()
        {
            var preferences=GamePreferences.Capture();GameObject root=null;RenderTexture target=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Open door menu preview");root.AddComponent<ShelterView>();root.SendMessage("Start");
                GamePreferences.Set("image_flashes",.45f);GamePreferences.Set("image_shake",0);
                var backdrop=root.GetComponentInChildren<MenuBackdrop>();
                target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);target.Create();
                backdrop.Eye.targetTexture=target;backdrop.Eye.aspect=16f/9;
                Directory.CreateDirectory("tests/artifacts/menu-open-door");
                foreach(var phase in new[]{"dark","storm"})
                {
                    typeof(MenuBackdrop).GetMethod("Animate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(backdrop,new object[]{phase=="dark"?0f:7.72f});
                    backdrop.Eye.Render();var previous=RenderTexture.active;RenderTexture.active=target;
                    var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();
                    File.WriteAllBytes("tests/artifacts/menu-open-door/preview_"+phase+".png",pixels.EncodeToPNG());
                    RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);
                }
                Debug.Log("MENU_PREVIEW_OK: open entrance and dim upper-right lighting, dark and distant storm");
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);return;}
            finally
            {
                if(root!=null){var backdrop=root.GetComponentInChildren<MenuBackdrop>();if(backdrop!=null)backdrop.Eye.targetTexture=null;UnityEngine.Object.DestroyImmediate(root);}
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}GamePreferences.Restore(preferences);
            }
            EditorApplication.Exit(0);
        }
    }
}
#endif
