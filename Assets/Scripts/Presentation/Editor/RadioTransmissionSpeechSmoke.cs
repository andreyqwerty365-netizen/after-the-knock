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
    public static class RadioTransmissionSpeechSmoke
    {
        static int checks;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("RADIO_TRANSMISSION_SPEECH_FAIL: "+message);}
        static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethods(Private|BindingFlags.Public).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static Dictionary<string,object> Map(Dictionary<string,object> value,string key)=>D.Map(D.Get(value,key));
        static object Property(ShelterView view,string name)
        {var property=typeof(ShelterView).GetProperty(name);Need(property!=null,"received radio evidence has a separate API: "+name);return property.GetValue(view);}
        static Text Broadcast(ShelterView view)=>(Text)typeof(ShelterView).GetField("radioBroadcast",Private).GetValue(view);
        static Button Button(ShelterView view,string name)=>view.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name==name);
        static void Reception(ShelterView view,bool story)
        {
            Call(view,"OpenItemInteraction","radio");
            Need(Broadcast(view)!=null,"the actual radio panel is open");
            Need((string)Property(view,"RadioReceivedSource")=="","tuning does not expose the unreached source");
            Need(Broadcast(view).text.Length<100,"before reception the visible text is only a short status");
            var flags=Map(view.Model.State,"flags");int contactCount=D.I(flags,"opening_bunker_contact_count");int radioDay=D.I(flags,"radio_day",-1);
            for(int i=0;i<400&&D.S(view.Model.InteractionSnapshot(),"status")!="ready";i++)
            {
                var op=view.Model.InteractionSnapshot();
                view.Model.Perform("interaction_input",new Dictionary<string,object>{{"operation","tune"},{"value",D.F(op,"frequency")}});
                view.Model.Perform("interaction_tick",new Dictionary<string,object>{{"seconds",.1d}});Call(view,"UpdateItemState");
            }
            Need(D.S(view.Model.InteractionSnapshot(),"status")=="ready","actual Core tuning reaches reception readiness");
            string source=(string)Property(view,"RadioReceivedSource");
            Need(source.Contains(story?"Денис":"Местная сводка"),"the original received source remains inspectable");
            Need(view.DialogueSpeechActive&&!(bool)Property(view,"RadioReceivedSpeechComplete"),"ready reception starts one transient speech, not a permanent transcript");
            string buttonName=story?"Opening bunker contact":"Equipment finish";
            Need(Button(view,buttonName)!=null&&!Button(view,buttonName).IsInteractable(),"manual commitment stays locked until speech is read");
            if(view.DialogueTyping)view.AdvanceDialogue();string firstPage=Broadcast(view).text;
            for(int i=0;i<20;i++)Call(view,"UpdateItemState");
            Need(Broadcast(view).text==firstPage&&firstPage.Length<source.Length,"frame updates neither reset the page nor restore the full source");
            int safety=100;while(view.DialogueSpeechActive&&safety-->0)view.AdvanceDialogue();
            Need(safety>0&&(bool)Property(view,"RadioReceivedSpeechComplete"),"the shared speech lifecycle records completion");
            for(int i=0;i<20;i++)Call(view,"UpdateItemState");
            Need(Broadcast(view).text==""&&!Broadcast(view).gameObject.activeSelf,"completed reception text stays cleared on future frames");
            Need(Button(view,buttonName).IsInteractable(),"only the genuine manual confirmation becomes available");
            Need(D.I(flags,"opening_bunker_contact_count")==contactCount&&D.I(flags,"radio_day",-1)==radioDay,"reading does not transmit the report or commit the bulletin");
            Call(view,"CloseModal");
        }
        public static void Run()
        {
            GameObject root=null;float old=AudioListener.volume;bool success=false;
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Radio transmission speech acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();Reception(view,false);
                view.Model.NewGame();var flags=Map(view.Model.State,"flags");
                foreach(string flag in new[]{"opening_profile","opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","story_radio_flow","manual_cycle"})flags[flag]=true;
                flags["cycle_phase"]="evening";view.Model.State["generator"]=100d;view.Model.State["minute"]=1000;view.Model.Content["events"]=new List<object>();
                Need(OpeningSystem.NextStep(view.Model.State)=="bunker_contact","story fixture isolates the first report without completing it");
                view.BeginGame();Reception(view,true);
                success=true;Debug.Log("RADIO_TRANSMISSION_SPEECH_SMOKE_OK: "+checks+" checks; ordinary and bunker source, stable lifecycle, clear text and manual-only commitment");
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=old;}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
