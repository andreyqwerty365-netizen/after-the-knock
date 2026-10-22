using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Independent presentation settings. Never changes campaign state or advances time.</summary>
    public static class GamePreferences
    {
        public static event Action Changed;
        public static readonly string[] FloatKeys={"camera_effects","camera_grade","camera_grain","camera_vignette","camera_blur","camera_distortion","image_shake","image_flashes","image_brightness","text_scale","mouse_sensitivity","volume_master","volume_music","volume_effects","sound_subtitles"};
        public static readonly string[] IntKeys={"camera_retro","display_width","display_height","display_mode","display_vsync","display_frame_cap"};
        public static readonly string[] Actions={"forward","backward","left","right","sprint","interact","journal","people","plan","listen","save","complete"};
        static readonly Dictionary<string,KeyCode> Defaults=new Dictionary<string,KeyCode>{{"forward",KeyCode.W},{"backward",KeyCode.S},{"left",KeyCode.A},{"right",KeyCode.D},{"sprint",KeyCode.LeftShift},{"interact",KeyCode.E},{"journal",KeyCode.J},{"people",KeyCode.Tab},{"plan",KeyCode.B},{"listen",KeyCode.Q},{"save",KeyCode.F5},{"complete",KeyCode.Space}};
        static readonly Dictionary<string,string> Labels=new Dictionary<string,string>{{"forward","Вперёд"},{"backward","Назад"},{"left","Влево"},{"right","Вправо"},{"sprint","Быстрый шаг"},{"interact","Осмотреть / открыть"},{"journal","Журнал"},{"people","Жильцы"},{"plan","Дела на сегодня"},{"listen","Прислушаться"},{"save","Быстрое сохранение"},{"complete","Показать реплику"}};
        static readonly Dictionary<string,float> captureFloats=new Dictionary<string,float>();
        internal static void SetCaptureFloat(string key,float value)
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")<0||float.IsNaN(value)||float.IsInfinity(value))throw new InvalidOperationException("A transient preference requires a capture session and a finite value.");
            captureFloats[key]=value;Changed?.Invoke();
        }
        public static float Get(string key,float fallback,float min=0,float max=1)
        {float value=captureFloats.TryGetValue(key,out var captured)?captured:PlayerPrefs.GetFloat(key,fallback);return float.IsNaN(value)||float.IsInfinity(value)?Mathf.Clamp(fallback,min,max):Mathf.Clamp(value,min,max);}
        public static float Grade=>Get("camera_grade",.45f);
        public static float Grain=>Get("camera_grain",.08f);
        public static float Vignette=>Get("camera_vignette",.18f);
        public static float Blur=>Get("camera_blur",0);
        public static float Distortion=>Get("camera_distortion",0);
        public static float Shake=>Get("image_shake",.25f);
        public static float MotionScale=>Mathf.Clamp01(Shake/.25f);
        public static bool Retro=>PlayerPrefs.GetInt("camera_retro",0)==1;
        public static float TextScale=>Get("text_scale",1,.85f,1.4f);
        public static float MouseSensitivity=>Get("mouse_sensitivity",1,.25f,2.5f);
        public static int FrameCap {get {int value=PlayerPrefs.GetInt("display_frame_cap",60);return value==0||value==30||value==60||value==90||value==120||value==144?value:60;}}
        public static FullScreenMode WindowMode {get {int value=PlayerPrefs.GetInt("display_mode",(int)FullScreenMode.FullScreenWindow);return value==(int)FullScreenMode.Windowed?FullScreenMode.Windowed:value==(int)FullScreenMode.ExclusiveFullScreen?FullScreenMode.ExclusiveFullScreen:FullScreenMode.FullScreenWindow;}}
        public static bool VSync=>PlayerPrefs.GetInt("display_vsync",0)==1;
        public static void Set(string key,float value)
        {if(float.IsNaN(value)||float.IsInfinity(value))return;PlayerPrefs.SetFloat(key,value);PlayerPrefs.Save();Changed?.Invoke();}
        public static void SetRetro(bool enabled){PlayerPrefs.SetInt("camera_retro",enabled?1:0);PlayerPrefs.Save();Changed?.Invoke();}
        public static void SetDisplay(int width,int height,FullScreenMode mode,bool vsync,int cap)
        {PlayerPrefs.SetInt("display_width",Mathf.Clamp(width,640,7680));PlayerPrefs.SetInt("display_height",Mathf.Clamp(height,400,4320));PlayerPrefs.SetInt("display_mode",(int)mode);PlayerPrefs.SetInt("display_vsync",vsync?1:0);PlayerPrefs.SetInt("display_frame_cap",cap);PlayerPrefs.Save();ApplyDisplay();Changed?.Invoke();}
        public static void ApplyDisplay(bool applyResolution=true)
        {
            QualitySettings.vSyncCount=VSync?1:0;Application.targetFrameRate=FrameCap==0?-1:FrameCap;
            // Capture sessions own their window dimensions, and editor windows must remain unchanged.
            if(!Application.isPlaying||!applyResolution)return;
            int width=Mathf.Clamp(PlayerPrefs.GetInt("display_width",1920),640,7680),height=Mathf.Clamp(PlayerPrefs.GetInt("display_height",1080),400,4320);
            Screen.SetResolution(width,height,WindowMode);
        }
        public static KeyCode Key(string action)
        {
            if(!Defaults.TryGetValue(action,out var fallback))throw new ArgumentException("Unknown input action: "+action);
            int value=PlayerPrefs.GetInt("input_"+action,(int)fallback);
            return Enum.IsDefined(typeof(KeyCode),value)&&value!=(int)KeyCode.None&&value!=(int)KeyCode.Escape?(KeyCode)value:fallback;
        }
        public static bool Down(string action)=>Input.GetKeyDown(Key(action));
        public static bool Held(string action)=>Input.GetKey(Key(action));
        public static Vector2 Movement=>new Vector2((Held("right")?1:0)-(Held("left")?1:0),(Held("forward")?1:0)-(Held("backward")?1:0));
        public static string ActionLabel(string action)=>Labels.TryGetValue(action,out var value)?value:action;
        public static string KeyLabel(string action)=>KeyLabel(Key(action));
        public static string MovementKeyLabels=>string.Join(" / ",new[]{KeyLabel("forward"),KeyLabel("left"),KeyLabel("backward"),KeyLabel("right")});
        public static string KeyLabel(KeyCode key)
        {switch(key){case KeyCode.Space:return "Пробел";case KeyCode.LeftShift:return "Левый Shift";case KeyCode.RightShift:return "Правый Shift";case KeyCode.Return:return "Enter";case KeyCode.Tab:return "Tab";default:return key.ToString();}}
        public static bool Rebind(string action,KeyCode key)
        {
            if(!Defaults.ContainsKey(action)||key==KeyCode.None||key==KeyCode.Escape||!Enum.IsDefined(typeof(KeyCode),key))return false;
            KeyCode previous=Key(action);
            // Swapping a conflict keeps every command reachable, including WASD and journal hotkeys.
            foreach(string other in Actions)if(other!=action&&Key(other)==key)PlayerPrefs.SetInt("input_"+other,(int)previous);
            PlayerPrefs.SetInt("input_"+action,(int)key);PlayerPrefs.Save();Changed?.Invoke();return true;
        }
        public static void ResetControls(){foreach(string action in Actions)PlayerPrefs.DeleteKey("input_"+action);PlayerPrefs.DeleteKey("mouse_sensitivity");PlayerPrefs.Save();Changed?.Invoke();}
        public static void ResetImage(){foreach(string key in new[]{"camera_effects","camera_grade","camera_grain","camera_vignette","camera_blur","camera_distortion","image_shake","image_flashes","image_brightness"})PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey("camera_retro");PlayerPrefs.Save();Changed?.Invoke();}
        public sealed class Snapshot
        {internal readonly Dictionary<string,float> Floats=new Dictionary<string,float>();internal readonly Dictionary<string,int> Ints=new Dictionary<string,int>();internal readonly List<string> Missing=new List<string>();}
        public static Snapshot Capture()
        {
            var snapshot=new Snapshot();foreach(string key in FloatKeys)if(PlayerPrefs.HasKey(key))snapshot.Floats[key]=PlayerPrefs.GetFloat(key);else snapshot.Missing.Add(key);
            foreach(string key in IntKeys)if(PlayerPrefs.HasKey(key))snapshot.Ints[key]=PlayerPrefs.GetInt(key);else snapshot.Missing.Add(key);
            foreach(string action in Actions){string key="input_"+action;if(PlayerPrefs.HasKey(key))snapshot.Ints[key]=PlayerPrefs.GetInt(key);else snapshot.Missing.Add(key);}return snapshot;
        }
        public static void Restore(Snapshot snapshot)
        {if(snapshot==null)return;foreach(string key in snapshot.Missing)PlayerPrefs.DeleteKey(key);foreach(var pair in snapshot.Floats)PlayerPrefs.SetFloat(pair.Key,pair.Value);foreach(var pair in snapshot.Ints)PlayerPrefs.SetInt(pair.Key,pair.Value);PlayerPrefs.Save();Changed?.Invoke();}
    }

    /// <summary>Updates existing text when the accessibility scale changes.</summary>
    public sealed class PreferenceTextSize:MonoBehaviour
    {
        Text target;int original;
        public void Configure(int size){target=GetComponent<Text>();original=size;Apply();}
        void OnEnable(){GamePreferences.Changed+=Apply;}void OnDisable(){GamePreferences.Changed-=Apply;}
        void Start(){Apply();}
        void Apply(){if(target==null||original<=0)return;target.fontSize=Mathf.RoundToInt(original*GamePreferences.TextScale);if(target.resizeTextForBestFit){target.resizeTextMinSize=Mathf.RoundToInt(Mathf.Max(10,original-4)*GamePreferences.TextScale);target.resizeTextMaxSize=Mathf.RoundToInt(original*GamePreferences.TextScale);}var layout=GetComponent<LayoutElement>();if(layout!=null)layout.minHeight=Mathf.Max(original+7,target.fontSize+7);}
    }
    public sealed class KeyBindingCapture:MonoBehaviour
    {
        public Action<KeyCode> Accepted;public Action Cancelled;int armFrame;
        void Awake(){armFrame=Time.frameCount+1;}
        void OnGUI(){if(Time.frameCount<=armFrame)return;var keyEvent=Event.current;if(keyEvent==null||keyEvent.type!=EventType.KeyDown||keyEvent.keyCode==KeyCode.None)return;keyEvent.Use();if(keyEvent.keyCode==KeyCode.Escape)Cancelled?.Invoke();else Accepted?.Invoke(keyEvent.keyCode);}
    }
}
