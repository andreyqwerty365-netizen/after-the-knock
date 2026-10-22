#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;
namespace AfterTheKnock
{
    /// <summary>Integrated presentation acceptance without writing the player's own save slots.</summary>
    public static class ModernizationPresentationSmoke
    {
        static void Need(bool condition,string reason){if(!condition)throw new InvalidOperationException("MODERNIZATION_PRESENTATION_FAIL: "+reason);}
        static object Call(ShelterView view,string name,params object[] args)
        {
            var method=typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).SingleOrDefault(m=>m.Name==name&&m.GetParameters().Length==args.Length);
            Need(method!=null,"presentation entry point exists: "+name);return method.Invoke(view,args);
        }
        static Button Button(GameObject root,string exactName)
        {var button=root.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name==exactName);Need(button!=null,"reachable control: "+exactName);return button;}
        static void CaptureRoom(RoomStage room)
        {
            var previous=RenderTexture.active;Texture2D image=null;
            try
            {
                room.Eye.Render();RenderTexture.active=room.Texture;image=new Texture2D(room.Texture.width,room.Texture.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();var pixels=image.GetPixels32();int visible=0;
                foreach(var color in pixels)if((color.r+color.g+color.b)>24)visible++;
                Need(visible>pixels.Length*.02f,"furnished camera produces visible geometry: "+room.RoomId);
                var effect=room.Eye.GetComponent<HorrorCameraEffect>();Need(effect!=null&&effect.IsSupported,"room optics supported: "+room.RoomId);Need(effect.PixelGridWidth==room.Texture.width&&effect.RetroAmount==0,"room default retains native detail: "+room.RoomId);
            }
            finally{RenderTexture.active=previous;if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
        }
        public static void Run()
        {
            var preferences=GamePreferences.Capture();GameObject root=null;bool success=false;
            int previousVsync=QualitySettings.vSyncCount,previousFrameCap=Application.targetFrameRate;
            try
            {
                foreach(string key in GamePreferences.FloatKeys)PlayerPrefs.DeleteKey(key);foreach(string key in GamePreferences.IntKeys)PlayerPrefs.DeleteKey(key);GamePreferences.ResetControls();
                Need(!GamePreferences.Retro&&GamePreferences.Blur==0&&GamePreferences.Distortion==0,"default is sharp, native and free of lens warping");
                float grade=GamePreferences.Grade,grain=GamePreferences.Grain;
                GamePreferences.Set("camera_blur",.8f);GamePreferences.Set("camera_vignette",.6f);Need(GamePreferences.Grade==grade&&GamePreferences.Grain==grain&&!GamePreferences.Retro,"lens effects leave color, grain and resolution independent");
                GamePreferences.Rebind("interact",KeyCode.J);Need(GamePreferences.Key("interact")==KeyCode.J&&GamePreferences.Key("journal")==KeyCode.E,"rebind swaps conflicting commands");
                var modified=GamePreferences.Capture();GamePreferences.ResetControls();GamePreferences.Set("camera_blur",0);GamePreferences.Restore(modified);Need(GamePreferences.Key("interact")==KeyCode.J&&GamePreferences.Blur==.8f,"typed snapshot restores bindings and image settings");GamePreferences.ResetControls();GamePreferences.ResetImage();

                Font heading=Resources.Load<Font>("Fonts/RobotoSlab"),body=Resources.Load<Font>("Fonts/Manrope"),diary=Resources.Load<Font>("Fonts/Caveat");Need(heading!=null&&body!=null&&diary!=null,"all three font roles are bundled");
                heading.RequestCharactersInTexture("После стукаЁё",32);foreach(char letter in "После стукаЁё")Need(heading.HasCharacter(letter),"heading supports Cyrillic: "+letter);Need(Resources.Load<TextAsset>("Fonts/RobotoSlab-LICENSE")!=null,"font license bundled");

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Modernization presentation acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                // Edit-mode batch does not run EventSystem.OnEnable; exercise the
                // same lifecycle explicitly. The Player capture checks real focus.
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                Call(view,"SelectMenuEntry");
                // Replace the profile before exercising any slot action, preserving personal saves.
                var isolated=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime","modernization-presentation-smoke",Guid.NewGuid().ToString("N"),"profile"));isolated.NewGame();typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{isolated});
                var logo=root.GetComponentsInChildren<Text>().Single(t=>t.text=="ПОСЛЕ\nСТУКА");Need(logo.font==heading,"title uses bundled display font");Need(UIEventSystem.current!=null&&UIEventSystem.current.currentSelectedGameObject!=null,"menu has initial keyboard focus");
                Call(view,"ShowSettings","image");Need(root.GetComponentsInChildren<Slider>().Length==8,"independent image controls exposed");Need(root.GetComponentsInChildren<Toggle>().Any(t=>t.name=="Setting: camera_retro"),"retro has explicit opt-in");
                Call(view,"ShowSettings","controls");var size=root.GetComponentsInChildren<Slider>().Single(s=>s.name.Contains("text_scale"));var sample=root.GetComponentsInChildren<Text>().First(t=>t.text=="Размер текста");int originalSize=sample.fontSize;var sizing=sample.GetComponent<PreferenceTextSize>();
                typeof(PreferenceTextSize).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sizing,null);
                try{size.value=1.25f;Need(sample.fontSize>originalSize,"text size setting updates existing labels");GamePreferences.Set("text_scale",1);}finally{typeof(PreferenceTextSize).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sizing,null);}
                Call(view,"ShowSettings","display");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Choice: Разрешение:")),"screen controls available");

                view.BeginGame();int minute=D.I(isolated.State,"minute");string supplies=Json.Stringify(D.Map(D.Get(isolated.State,"resources")));
                foreach(string id in new[]{"kitchen","bedroom","infirmary","storage"})
                {
                    view.OpenRoom(id);var room=root.GetComponentsInChildren<RoomStage>().Single();Need(room.RoomId==id&&room.GetComponentsInChildren<MeshRenderer>().Length>30,"actual furnished 3D room: "+id);
                    Need(view.RoomOverlayFullscreen&&!view.MovementEnabled,"room retains fixed camera: "+id);CaptureRoom(room);view.ReturnToCorridor();Need(view.MovementEnabled,"return restores corridor controls");
                }
                Need(D.I(isolated.State,"minute")==minute&&Json.Stringify(D.Map(D.Get(isolated.State,"resources")))==supplies,"room inspection and camera effects do not spend gameplay resources");

                Need(isolated.Perform("tutorial_start").Ok,"first service tutorial can start");view.OpenRoom("basement");Vector3 originalEye=view.World.Eye.transform.position;
                Call(view,"OpenItemInteraction","generator");Need(!root.GetComponentsInChildren<PhysicalEquipmentInput>().Any(i=>i.Mode=="rotate"),"generator requires diagnosis before exposing rotation input");Need(root.GetComponentsInChildren<GeneratorMechanism>().Length==1,"equipment has physical wrench, primer and pressure needle");
                Need(root.GetComponentsInChildren<RectTransform>().Any(r=>r.name=="Equipment controls")&&root.GetComponentsInChildren<Text>().Any(t=>t.name=="Equipment state"),"equipment UI contains live status and actual controls");Need(Vector3.Distance(originalEye,view.World.Eye.transform.position)>.2f,"camera approaches physical generator");
                minute=D.I(isolated.State,"minute");supplies=Json.Stringify(D.Map(D.Get(isolated.State,"resources")));
                Button(root,"Choice: Проверить крепление").onClick.Invoke();Call(view,"PhysicalBreakerPull");Call(view,"CloseModal");Need((bool)Call(view,"ToolboxPickupForSmoke"),"actual toolbox parts supply service wrench");Call(view,"CloseModal");Call(view,"OpenItemInteraction","generator");
                var rotation=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="Wrench rotation input");Canvas.ForceUpdateCanvases();Physics.SyncTransforms();Need(rotation.Target!=null,"rotation is anchored to the actual bolt");Vector2 center=rotation.ScreenCenter();var pointer=new PointerEventData(UIEventSystem.current){position=center+Vector2.right*3};rotation.OnPointerDown(pointer);rotation.OnBeginDrag(pointer);
                pointer.position+=Vector2.right*PhysicalEquipmentInput.RotationPixels/8;rotation.OnDrag(pointer);double tightened=D.F(isolated.InteractionSnapshot(),"tightening");Need(tightened>40,"rightward drag reaches model through actual bolt input");pointer.position=center+Vector2.right*3;rotation.OnDrag(pointer);Need(D.F(isolated.InteractionSnapshot(),"tightening")==tightened,"reverse drag does not count as tightening");rotation.OnEndDrag(pointer);rotation.OnPointerUp(pointer);
                Need(D.I(isolated.State,"minute")==minute&&Json.Stringify(D.Map(D.Get(isolated.State,"resources")))==supplies,"tool input spends neither time nor supplies");
                Call(view,"CloseModal");Need(Vector3.Distance(originalEye,view.World.Eye.transform.position)<.01f,"cancel restores walking camera");Call(view,"OpenItemInteraction","generator");Need(D.F(isolated.InteractionSnapshot(),"tightening")==tightened,"reopening preserves completed repair steps");Call(view,"CloseModal");
                Call(view,"OpenItemInteraction","radio");Need(root.GetComponentsInChildren<PhysicalEquipmentInput>().Any(s=>s.name=="House radio physical dial input"),"second equipment uses real tuning control");Need(!view.MovementEnabled,"equipment inspection suspends movement");Call(view,"CloseModal");

                Call(view,"OpenSaveSlots",true);Need(root.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Choice: Слот "))==3,"save menu exposes three manual slots");Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Choice: Авто ")),"manual saving does not overwrite rotating auto slots");
                Call(view,"OpenSaveSlots",false);Need(root.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Choice: Слот "))==3&&root.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Choice: Авто "))==3,"load menu exposes three manual and three auto slots");
                foreach(bool automatic in new[]{false,true})foreach(var slot in isolated.SlotSnapshot(automatic).Select(D.Map))
                {
                    string prefix="Choice: "+(automatic?"Авто ":"Слот ")+D.I(slot,"slot")+" · ";
                    var slotButton=root.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith(prefix));
                    Need(slotButton.interactable==D.B(slot,"exists"),"empty slots are disabled and actual autosaves remain loadable: "+prefix);
                }
                success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);QualitySettings.vSyncCount=previousVsync;Application.targetFrameRate=previousFrameCap;}
            if(success)Debug.Log("MODERNIZATION_PRESENTATION_SMOKE_OK: furnished rooms, native sharp default, independent effects, bundled Cyrillic fonts, text size, safe keybinding profiles, physical generator input, resumed operations, radio and six save slots");EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
