#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class DoorBoltUsabilitySmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("DOOR_BOLT_USABILITY_FAIL: "+message);}
        public static void Run()
        {
            GameObject canvas=null;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                canvas=new GameObject("Door bolt usability regression",typeof(RectTransform),typeof(Canvas),typeof(EventSystem));
                canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var surface=new GameObject("Surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();surface.transform.SetParent(canvas.transform,false);surface.rectTransform.sizeDelta=new Vector2(900,620);Canvas.ForceUpdateCanvases();
                var state=new Dictionary<string,object>{{"position",1d},{"catch_up",false}};
                var stage=surface.gameObject.AddComponent<DoorBoltStage>();stage.Configure(surface,()=>state);
                var input=surface.gameObject.AddComponent<DoorBoltInput>();input.Stage=stage;input.Part="catch";
                int lifted=0;input.Lift=up=>{if(up)lifted++;state["catch_up"]=up;};
                var pointer=new PointerEventData(canvas.GetComponent<EventSystem>()){position=stage.ScreenPoint("catch"),button=PointerEventData.InputButton.Left};
                input.OnPointerDown(pointer);Need(input.PointerActivated,"visible catch accepts first press");
                input.OnPointerExit(pointer);pointer.position+=Vector2.up*28;input.OnDrag(pointer);
                Need(lifted==1,"catch stays grabbed when pointer exits its thin metal before drag begins");
                input.OnPointerUp(pointer);state["catch_up"]=false;stage.Refresh();
                input.Part="bar";float held=0;input.CanCheck=()=>true;input.Check=seconds=>held+=seconds;
                pointer.position=stage.ScreenPoint("bar");input.OnPointerDown(pointer);Need(input.PointerActivated,"visible bar accepts first press");
                pointer.position+=new Vector2(12,9);input.OnDrag(pointer);input.OnPointerExit(pointer);
                typeof(DoorBoltInput).GetField("lastClock",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(input,TesterPresentationPause.Time(input)-.1f);
                typeof(DoorBoltInput).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(input,null);
                Need(held>.01f,"holding the locked bar survives ordinary pointer drift and exit");
                input.OnPointerUp(pointer);float before=held;
                typeof(DoorBoltInput).GetField("lastClock",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(input,TesterPresentationPause.Time(input)-.1f);
                typeof(DoorBoltInput).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(input,null);
                Need(Mathf.Abs(held-before)<.0001f,"release stops hold; no automatic story confirmation");
                Debug.Log("DOOR_BOLT_USABILITY_OK: thin catch capture, stable bar hold despite drift, explicit release");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(canvas!=null)UnityEngine.Object.DestroyImmediate(canvas);}
        }
    }
}
#endif
