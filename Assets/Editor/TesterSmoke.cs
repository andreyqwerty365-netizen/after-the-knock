using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock.EditorTools
{
    public static class TesterSmoke
    {
        static void Need(bool ok,string message) { if(!ok)throw new Exception("TESTER_SMOKE_FAIL: "+message); }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                var marker=Type.GetType("AfterTheKnock.TesterBuildMarker, Assembly-CSharp");
                Need(marker!=null,"separate tester build marker is available");
                root=new GameObject("Tester smoke");root.AddComponent(marker);
                var view=root.AddComponent<ShelterView>();
                typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Need((bool)typeof(ShelterView).GetProperty("TesterMode").GetValue(view),"tester starts without ordinary playthrough");
                Need(view.GetComponentsInChildren<Button>().Any(b=>b.GetComponentInChildren<Text>()?.text=="Механики"),"mechanics category is visible at startup");
                var launch=typeof(ShelterView).GetMethod("LaunchTesterScenario");
                foreach(string id in new[]{"generator","radio","neighbor_signal","pump","storage","infirmary","toolbox"})
                {
                    launch.Invoke(view,new object[]{"mechanics",id});
                    Need((string)typeof(ShelterView).GetProperty("TesterCurrentPanel").GetValue(view)!="tester_error","mechanic has no fixture error: "+id);
                    Need(view.TesterCurrentPanel==(id=="toolbox"?"toolbox":"item"),"actual equipment panel opens: "+id);
                    Need(view.GetComponentsInChildren<Button>().Length>0,"interactive mechanic opens: "+id);
                }
                launch.Invoke(view,new object[]{"animation","host"});
                Need(view.GetComponentsInChildren<PortraitMotion>().Any(p=>p.IsHostDoor),"host animation uses real portrait renderer");
                launch.Invoke(view,new object[]{"mechanics","door"});
                var doorPerson=D.Map(D.Get(D.Map(D.Get(view.Model.State,"npcs")),"lev"));
                Need(D.S(doorPerson,"status")=="visitor","door checkpoint has a visitor who is outside the household");
                Need(view.Model.Perform("door_admit").Ok,"visitor admission is actually available without playing earlier days");
                int scenarios=8;
                foreach(var stage in D.List(D.Get(MainlineSystem.Definition(view.Model.Content),"stages")).Select(D.Map).ToArray())
                {
                    string id=D.S(stage,"id");
                    launch.Invoke(view,new object[]{"stage",id});
                    Need(view.TesterCurrentPanel!="tester_error"&&view.TesterCurrentPanel.Length>0,"authored stage opens: "+id);scenarios++;
                    if(D.List(D.Get(stage,"actions")).Select(D.Map).Any(a=>MainlineWorkSystem.Kind(id,D.S(a,"id"))!=""))
                    {
                        launch.Invoke(view,new object[]{"work",id});
                        Need(view.TesterCurrentPanel=="mainline_work","physical work opens directly: "+id);scenarios++;
                        var dial=view.GetComponentsInChildren<PrologueDialTarget>().FirstOrDefault(d=>d.name=="Work radio dial");
                        Need(dial==null||dial.GetComponent<CanvasRenderer>()!=null,"radio interaction has its CanvasRenderer: "+id);
                    }
                }
                foreach(var item in new[]{new[]{"duties","duty_board"},new[]{"prayer","prayer_book"},new[]{"sleep","sleep"},new[]{"supply","supply_trip"}})
                {
                    launch.Invoke(view,new object[]{"mechanics",item[0]});Need(view.TesterCurrentPanel==item[1],"prepared advanced mechanic opens: "+item[0]);scenarios++;
                }
                typeof(ShelterView).GetMethod("OpenTesterMenu").Invoke(view,null);
                Need(!view.MovementEnabled,"catalog releases mouse and pauses movement");
                Debug.Log("TESTER_SMOKE_OK: isolated startup, categories, "+scenarios+" prepared scenarios, real host animation, menu return");
                UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
