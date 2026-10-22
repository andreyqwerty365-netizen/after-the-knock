#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class IllustrationTransitionSmoke
    {
        const string Pending="AfterTheKnock.IllustrationTransitionSmoke";
        static IEnumerator checks;
        static int lastFrame=-1;
        static double deadline;
        [InitializeOnLoadMethod]
        static void Register(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Pending,true);
            EditorApplication.EnterPlaymode();
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;
            SessionState.SetBool(Pending,false);deadline=EditorApplication.timeSinceStartup+90;
            checks=Check();EditorApplication.update+=Step;
        }
        static void Step()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Illustration transition check timed out");
                if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
                if(checks.MoveNext())return;
                EditorApplication.update-=Step;Debug.Log("ILLUSTRATION_TRANSITION_SMOKE_OK: opaque first frame, repeated observation, changed artwork, door replies, events, journal and manual/automatic prologue transitions");EditorApplication.Exit(0);
            }
            catch(Exception error){EditorApplication.update-=Step;Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static object Call(ShelterView view,string method,params object[] args)
        {return typeof(ShelterView).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(view,args);}
        static GameObject Modal(ShelterView view)
        {return (GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(view);}
        static void Covered(ShelterView view,string label)
        {
            var modal=Modal(view);Need(modal!=null&&modal.activeInHierarchy,label+": modal is visible");
            Need(modal.GetComponentsInParent<CanvasGroup>().All(g=>g.alpha==1),label+": illustration must be fully opaque from its first frame");
            Need(!view.MovementEnabled,label+": player movement stays blocked");
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("ILLUSTRATION_TRANSITION_FAIL: "+message);}
        static IEnumerator Check()
        {
            var root=new GameObject("Illustration transition acceptance");var view=root.AddComponent<ShelterView>();
            while(view.Model==null)yield return null;
            view.BeginGame();view.Model.Content["events"]=new List<object>();view.Model.State["pending_event"]=new Dictionary<string,object>();
            Call(view,"RenderExterior","neighbor");Covered(view,"neighbor opening");
            for(int repeat=0;repeat<3;repeat++)
            {
                var old=Modal(view);int before=D.I(view.Model.State,"minute");
                old.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Choice: Понаблюдать за домом",StringComparison.Ordinal)).onClick.Invoke();
                Need(D.I(view.Model.State,"minute")>before,"real observation advances game time");Need(Modal(view)!=old,"observation really rebuilds the screen");Covered(view,"neighbor observation");
                for(int frame=0;frame<16;frame++){yield return null;Covered(view,"neighbor observation frame "+frame);}
            }
            string previous=view.ExteriorArtworkPath;view.Model.State["day"]=3;view.Model.State["minute"]=660;Call(view,"RenderExterior","neighbor");
            Need(view.ExteriorArtworkPath!=previous,"neighbor change uses another illustration");Covered(view,"changed illustration");
            Call(view,"CaptureBasementFrame",Path.Combine(Application.dataPath,"../tests/artifacts/illustration-transitions/neighbor_immediate.png"));
            view.Model.State["day"]=1;view.Model.State["minute"]=1200;view.Model.State["visitor"]="lev";D.Map(D.Get(view.Model.State,"flags"))["visitor_until"]=1600;Call(view,"RenderExterior","door");Covered(view,"visitor");
            foreach(string question in new[]{"route","weather","companion"})
            {Call(view,"CompleteTyping");yield return null;yield return null;Modal(view).GetComponentsInChildren<Button>().Single(b=>b.name=="Door question: "+question).onClick.Invoke();Covered(view,"door reply "+question);yield return null;Covered(view,"door reply next frame");}
            Call(view,"SceneOverlay","event","Art/Events/mirror",false,"mirror","","");Covered(view,"event illustration");
            view.OpenJournal();Covered(view,"journal after illustration");
            Call(view,"ShowPrologueScene",0);Covered(view,"first prologue frame");
            Modal(view).GetComponentsInChildren<Button>().Single(b=>b.name=="Choice: Дальше").onClick.Invoke();Covered(view,"manual prologue change");
            var scene=Modal(view);float until=Time.unscaledTime+9;
            while(Modal(view)==scene&&Time.unscaledTime<until){Covered(view,"automatic prologue transition");yield return null;}
            Need(Modal(view)!=scene,"prologue still advances automatically");Covered(view,"automatic prologue next image");
            Call(view,"FinishPrologue");Need(view.MovementEnabled,"entering the house restores movement");
            UnityEngine.Object.Destroy(root);
        }
    }
}
#endif
