#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // Run only in batchmode/nographics. No Player, screenshots or audio output are needed.
    public static class HorrorPhysicalResponseSmoke
    {
        static int checks;
        static System.Collections.Generic.Dictionary<string,object> Map(System.Collections.Generic.Dictionary<string,object> s,string key)=>D.Map(D.Get(s,key));
        static int Now(System.Collections.Generic.Dictionary<string,object> s)=>(D.I(s,"day",1)-1)*1440+D.I(s,"minute");
        static void Need(bool ok,string message){checks++;if(!ok)throw new Exception("HORROR_PHYSICAL_RESPONSE: "+message);}
        static GameObject Modal(ShelterView v)=>(GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(v);
        static Button Button(ShelterView v,string name)=>Modal(v)?.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name==name);
        static string Copy(ShelterView v)=>Modal(v)==null?"":string.Join("\n",Modal(v).GetComponentsInChildren<Text>().Select(t=>t.text));
        static void Click(ShelterView v,string name)
        {var b=Button(v,name);Need(b!=null&&b.interactable,"available UI button: "+name);b.onClick.Invoke();Canvas.ForceUpdateCanvases();}
        static System.Collections.Generic.Dictionary<string,object> H(ShelterView v)=>Map(v.Model.State,"horror_state");
        static void Fresh(ShelterView v,string anomaly)
        {
            v.Model.NewGame();v.Model.Content["events"]=new System.Collections.Generic.List<object>();var s=v.Model.State;var f=Map(s,"flags");
            f["opening_profile"]=true;f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["basement_unlocked"]=true;f["generator_started"]=true;f["story_mirror_flow"]=true;f["reflection_narrative_lead"]=true;
            MainlineSystem.Begin(s,v.Model.Content);
            Need(MainlineSystem.Validate(s,v.Model.Content),"fixture has a valid initialized mainline state");
            StoryProgressionSystem.Enable(s,v.Model.Content);f["cycle_phase"]="morning";f["energy"]=10d;s["day"]=9;s["minute"]=480;s["visitor"]="";s["pending_event"]=new System.Collections.Generic.Dictionary<string,object>();
            HorrorSystem.Initialize(s,v.Model.Content);H(v)["active"]=anomaly;H(v)["observed"]=true;H(v)["pressure"]=30d;H(v)["story_started_boundary"]="9:morning";
            v.BeginGame();AudioListener.volume=0;
        }
        static void Cellar(ShelterView v,string anomaly,string correct,string wrong)
        {
            Fresh(v,anomaly);int now=Now(v.Model.State);v.OpenHouseInvestigation();
            Need(Copy(v).Contains("тревог")&&Copy(v).Contains("журнал")&&!Copy(v).Contains("новые решения"),"actual mainline investigation explains rule effects without a disabled event promise");
            Click(v,"Choice: Пойти проверить: "+(correct=="pump"?"Насос":"Ремень генератора"));
            Need(D.S(H(v),"active")==anomaly&&D.F(Map(v.Model.State,"flags"),"energy")==10&&Button(v,"House countermeasure: "+correct)==null,"shortcut navigates to basement without executing or presenting a remote test");
            H(v)["observed"]=false;v.SelectObject(wrong);
            Need(Button(v,"House countermeasure: "+wrong)==null,"physical test first requires listening");
            Click(v,"Choice: Прислушаться к странному звуку");
            Need(D.B(H(v),"observed")&&D.F(Map(v.Model.State,"flags"),"energy")==10,"physical listening reveals the response without spending energy");
            Need(Button(v,"House countermeasure: "+wrong)!=null&&Button(v,"House countermeasure: "+wrong).GetComponentInChildren<Text>().text.Contains("1 энергии"),"wrong physical hypothesis declares one energy");
            Click(v,"House ordinary equipment: "+wrong);
            Need(Button(v,"House countermeasure: "+wrong)==null&&D.S(H(v),"active")==anomaly,"ordinary equipment bypass reaches its original menu without solving or recursion");
            v.SelectObject(wrong);Click(v,"House countermeasure: "+wrong);
            Need(D.S(H(v),"active")==anomaly&&D.F(H(v),"pressure")==42&&D.F(Map(v.Model.State,"flags"),"energy")==9,"wrong physical UI response retains anomaly and spends one energy");
            v.SelectObject(correct);
            Need(Button(v,"House countermeasure: "+correct)!=null&&Button(v,"House countermeasure: "+correct).GetComponentInChildren<Text>().text.Contains("1 энергии"),"correct physical hypothesis declares one energy");
            Click(v,"House countermeasure: "+correct);
            Need(D.S(H(v),"active")==""&&D.F(H(v),"pressure")==24&&D.F(Map(v.Model.State,"flags"),"energy")==8&&D.B(Map(v.Model.State,"flags"),"house_rule_"+anomaly)&&Now(v.Model.State)==now,"correct UI response resolves and records physical rule without moving calendar");
        }
        static void Mirror(ShelterView v)
        {
            Fresh(v,"reflection");v.SelectObject("mirror");
            Need(Button(v,"House countermeasure: mirror")!=null,"mirror physical test is available");Click(v,"House countermeasure: mirror");
            var planar=v.World.GetComponent<PlanarRoomMirror>();
            Need(D.B(v.Model.MirrorSnapshot(),"covered")&&planar!=null&&planar.Covered,"mirror snapshot and actual renderer agree immediately after the UI countermeasure");
            string path=Path.GetFullPath(".runtime/player-fixes-six-20261018/horror/ui-mirror.save.json");
            Need(!v.Model.PresentationTransitionActive,"mirror outcome has no unfinished presentation transition before save");
            Need(MainlineSystem.Validate(v.Model.State,v.Model.Content),"mainline fixture remains valid before mirror save");
            Need(v.Model.SaveGame(path),"mirror UI response saves through SaveStore validation");
            Need(v.Model.LoadGame(path),"mirror UI response reloads through SaveStore validation");
            Need(D.B(v.Model.MirrorSnapshot(),"covered"),"saved UI response retains the covered mirror snapshot after reload");
            Need(planar.Covered,"saved UI response retains the physical cloth renderer after reload");
        }
        public static void Run()
        {
            GameObject root=null;bool success=false;AudioListener.volume=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Horror physical response acceptance");var view=root.AddComponent<ShelterView>();typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);AudioListener.volume=0;
                string profile=(string)typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model);
                Need(Path.GetFullPath(profile).Contains("editor-smoke-profiles"),"isolated editor profile");
                Cellar(view,"water_voice","pump","generator");Cellar(view,"second_engine","generator","pump");Mirror(view);
                Debug.Log("HORROR_PHYSICAL_RESPONSE_SMOKE_OK: checks="+checks+"; pump/generator correct and wrong UI choices, truthful costs, ordinary actions, navigation-only shortcut, physical mirror and save");success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=0;}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
