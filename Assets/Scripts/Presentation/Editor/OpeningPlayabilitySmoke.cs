#if UNITY_EDITOR
using System;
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
    // Isolated private-UI regression, not an acceptance test of natural play.
    public static class OpeningPlayabilitySmoke
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly List<string> report=new List<string>();
        static int checks,failures;
        static object Call(ShelterView view,string method,params object[] args)
            =>typeof(ShelterView).GetMethods(Private).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static object Get(ShelterView view,string field)=>typeof(ShelterView).GetField(field,Private).GetValue(view);
        static void Need(bool ok,string label)
        {checks++;string line=(ok?"PASS: ":"FAIL: ")+label;report.Add(line);Debug.Log(line);if(!ok)failures++;}
        static void Command(ShelterView view,string action,params object[] pairs)
        {
            var payload=new Dictionary<string,object>();
            for(int i=0;i<pairs.Length;i+=2)payload[(string)pairs[i]]=pairs[i+1];
            var result=view.Model.Perform(action,payload);if(!result.Ok)throw new InvalidOperationException(action+": "+result.Message);
        }
        public static void Run()
        {
            GameObject root=null;float volume=AudioListener.volume;int exit=1;
            checks=failures=0;report.Clear();
            try
            {
                AudioListener.volume=0;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Opening playability private UI regression");
                var view=root.AddComponent<ShelterView>();Call(view,"Start");
                Call(view,"PrepareAuthoredPrologue");Call(view,"ShowPrologueScene",3);
                Command(view,"main_breaker_move","source","main_breaker","part","cover","value",1d);
                Command(view,"main_breaker_move","source","main_breaker","part","lever","value",1d);
                Call(view,"FinishAuthoredPrologue");
                Command(view,"conversation_question","npc","vera","topic","sit");
                Command(view,"conversation_question","npc","vera","topic","plan");
                Need(CisternInspectionSystem.Enabled(view.Model.State)&&FuelInspectionSystem.Enabled(view.Model.State)
                    &&OpeningSystem.NextStep(view.Model.State)=="water","current authored physical profile reaches water");

                // Render the existing generator menu explicitly to protect the
                // legacy entry point as well as direct selection of the cistern.
                Call(view,"CloseModal");
                var body=new GameObject("Generator water choice regression",typeof(RectTransform)).transform;
                body.SetParent(root.transform,false);Call(view,"RenderGeneratorControls",body);
                var choice=body.GetComponentsInChildren<Button>().FirstOrDefault();
                Need(choice!=null,"generator menu supplies an actionable water choice");
                if(choice!=null)choice.onClick.Invoke();
                Need((string)Get(view,"modalKind")=="cistern"&&root.GetComponentsInChildren<CisternPartInput>().Length==2,
                    "generator water choice opens physical lid and surface inspection");
                Need(!D.B(D.Map(D.Get(view.Model.State,"flags")),"opening_water_checked"),"opening water choice does not bypass inspection");
                UnityEngine.Object.DestroyImmediate(body.gameObject);Call(view,"CloseModal");

                Command(view,"main_breaker_move","source","main_breaker","part","lever","value",0d);
                Call(view,"SyncCellarPower");
                Need(FirstDaysSystem.GeneratorRunning(view.Model.State)&&!MainBreakerSystem.Connected(view.Model.State),
                    "running engine with disconnected house reproduces the power case before water");
                Call(view,"SelectCellarObject","basement_switch");
                string notice=((Text)Get(view,"noticeText")).text;
                Need(notice.Contains("рубильник")&&!notice.Contains("запуст"),
                    "unpowered cellar switch directs to main breaker, not forbidden generator start; actual: "+notice);
                Need(OpeningSystem.NextStep(view.Model.State)=="water","switch guidance preserves the water objective");
                exit=failures==0?0:1;
            }
            catch(Exception error){report.Add("SMOKE_ERROR: "+error);Debug.LogException(error);exit=2;}
            finally
            {
                report.Add("OpeningPlayabilitySmoke: "+checks+" checks, "+failures+" failures; exit="+exit);
                string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","opening-playability","editor-smoke.txt"));
                Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,report);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                AudioListener.volume=volume;
            }
            if(exit==0)Debug.Log("OPENING_PLAYABILITY_SMOKE_OK: physical water entry, main breaker guidance, no premature progress");
            EditorApplication.Exit(exit);
        }
    }
}
#endif
