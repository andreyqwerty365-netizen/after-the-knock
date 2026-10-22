#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class HorrorSmoke
    {
        public static void Run()
        {
            var type=Type.GetType("AfterTheKnock.HorrorAtmosphere, Assembly-CSharp");
            Need(type!=null,"Horror atmosphere must be a running component, not unused content");
            Need(type.GetMethod("PlayCue")!=null,"Authored events must be able to trigger audiovisual cues");
            var open=typeof(ShelterView).GetMethod("OpenHouseInvestigation");
            Need(open!=null,"Player needs an accessible investigation screen");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var go=new GameObject("Horror smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");view.BeginGame();
            Need(go.GetComponent(type)!=null,"Atmosphere must be installed on the live view");
            open.Invoke(view,null);
            Need(go.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("Прислушаться")),"Immediate clue must have an actionable listening button");
            view.Model.Perform("listen");open.Invoke(view,null);
            Need(go.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("батарею")),"Observed clue must identify a physical next action");
            Need(go.GetComponentsInChildren<Button>(true).Any(b=>b.gameObject.name.Contains("Радио")),"Correct response must be reachable through a UI control");
            UnityEngine.Object.DestroyImmediate(go);Debug.Log("HORROR_SMOKE_OK: installed atmosphere, immediate clue, physical investigation controls");EditorApplication.Exit(0);
        }
        static void Need(bool value,string label){if(!value)throw new InvalidOperationException(label);}
    }
}
#endif
