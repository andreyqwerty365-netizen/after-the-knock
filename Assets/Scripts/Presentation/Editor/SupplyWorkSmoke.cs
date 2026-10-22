#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class SupplyWorkSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("SUPPLY_WORK_FAIL: "+message);}
        static MethodInfo Method(string name)=>typeof(ShelterView).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic);
        static Button[] Buttons(ShelterView view)=>((GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view)).GetComponentsInChildren<Button>(true);
        static Button Button(ShelterView view,string name)=>Buttons(view).FirstOrDefault(b=>b.name==name);
        public static void Run()
        {
            GameObject root=null;bool success=false;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Supply work acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");
                string profile=(string)typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model);
                Need(!string.Equals(System.IO.Path.GetFullPath(profile),System.IO.Path.GetFullPath(Application.persistentDataPath),StringComparison.OrdinalIgnoreCase),"Editor acceptance must use an isolated save profile before any gameplay action");view.BeginGame();
                view.Model.Perform("opening_start",new Dictionary<string,object>{{"manual_cycle",true}});view.Model.Perform("mainline_start");
                var state=view.Model.State;var flags=D.Map(D.Get(state,"flags"));flags["opening_profile"]=true;flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["cycle_phase"]="evening";MechanicGuideSystem.Read(state,"supplies");state["day"]=2;state["minute"]=960;
                CampaignSystem.OnAdvance(state,D.Map(D.Get(view.Model.Content,"campaign")),2400);
                view.OpenRoom("storage");Method("OpenStorage").Invoke(view,null);
                Need(Button(view,"Choice: Разобрать запас на сегодня")!=null,"supply work is reachable from the real storage object");
                Need(Method("OpenSupplyWork")!=null,"physical supply source entry exists");Method("OpenSupplyWork").Invoke(view,null);
                var job=view.Model.DayJobs().First(j=>D.F(D.Map(D.Get(j,"reward")),"food")>0);string id=D.S(job,"id");
                Method("OpenSupplyWorkDetail").Invoke(view,new object[]{id,"storage"});var action=Button(view,"Supply work: "+id);Need(action!=null,"selected source has a real work button");
                double food=D.F(D.Map(D.Get(state,"resources")),"food");int now=D.I(state,"minute");action.onClick.Invoke();
                Debug.Log("SUPPLY_WORK_PROBE: food="+D.F(D.Map(D.Get(view.Model.State,"resources")),"food")+" before="+food+" minute="+D.I(view.Model.State,"minute")+" energy="+D.F(D.Map(D.Get(view.Model.State,"flags")),"energy")+" messages="+string.Join(" | ",view.GetComponentsInChildren<Text>(true).Select(t=>t.text).Where(t=>t.Contains("сил")||t.Contains("припас")||t.Contains("Сначала")).Take(5)));
                Need(D.F(D.Map(D.Get(view.Model.State,"resources")),"food")>food,"actual source work increases available food");Need(D.I(view.Model.State,"minute")>now,"actual work advances time");Need(!view.Model.DayJobs().Any(j=>D.S(j,"id")==id),"source cannot be harvested repeatedly");
                var progress=D.Map(D.Get(view.Model.State,"mainline_state"));progress["status"]="active";
                foreach(string stage in new[]{"pavel_useful","lantern_page","recording_dispute","paperwork_room","rescue_ready"})
                {
                    progress["stage"]=stage;view.OpenRoom("storage");Method("OpenStorage").Invoke(view,null);
                    Need(Button(view,"Choice: Разобрать запас на сегодня")!=null,"supply work stays available at story stage "+stage);
                    Need(Button(view,"Choice: Пересчитать припасы вручную")!=null,"ordinary inventory stays available at "+stage);
                    if(D.S(view.Model.MainlineSnapshot(),"room")=="storage")Need(Buttons(view).Any(b=>b.name.StartsWith("Choice: Текущее дело: ",StringComparison.Ordinal)),"story action is separately available at "+stage);
                }
                MechanicGuideSystem.Read(view.Model.State,"medicine");
                foreach(string stage in new[]{"early_facts","nina_injury"})
                {
                    progress["stage"]=stage;view.OpenRoom("infirmary");Method("OpenMedical").Invoke(view,null);
                    Need(Button(view,"Choice: Выбрать того, кто лечит")!=null,"ordinary treatment stays available at "+stage);
                    Need(Buttons(view).Any(b=>b.name.StartsWith("Choice: Текущее дело: ",StringComparison.Ordinal)),"medical story action is separately available at "+stage);
                }
                success=true;Debug.Log("SUPPLY_WORK_RUNTIME_OK: actual storage source, reward, time and single completion");
            }
            catch(Exception e){Debug.LogException(e);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
