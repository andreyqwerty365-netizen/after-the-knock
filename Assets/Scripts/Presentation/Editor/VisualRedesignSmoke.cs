#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class VisualRedesignSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Visual redesign smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");view.BeginGame();view.OpenRoom("bedroom");
                RawImage roomImage=null;
                foreach(var image in go.GetComponentsInChildren<RawImage>())if(image.texture is RenderTexture)roomImage=image;
                Require(roomImage!=null,"Entering bedroom must show room artwork");
                var r=roomImage.rectTransform;
                Require(r.anchorMin==Vector2.zero&&r.anchorMax==Vector2.one,"Room artwork must fill the screen, not remain in a sidebar card");
                UnityEngine.Object.DestroyImmediate(go);Debug.Log("VISUAL_REDESIGN_SMOKE_OK: fullscreen room artwork");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Require(bool condition,string message){if(!condition)throw new Exception("VISUAL_REDESIGN_SMOKE_FAIL: "+message);}
    }
}
#endif
