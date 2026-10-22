using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureHorror(string directory)
        {
            var args=Environment.GetCommandLineArgs();int width=1280,height=800;
            for(int i=0;i<args.Length-1;i++){if(args[i]=="-screen-width")int.TryParse(args[i+1],out width);if(args[i]=="-screen-height")int.TryParse(args[i+1],out height);}
            Screen.SetResolution(width,height,FullScreenMode.Windowed);Directory.CreateDirectory(directory);yield return new WaitForSecondsRealtime(1);
            Model.NewGame();BeginGame();atmosphere.SetVolumes(.8f,.42f,.72f);
            if(!CaptureCheck(HorrorSystem.Enabled(Model.Content)&&horrorAtmosphere!=null,"Horror package and director must be live"))yield break;
            if(!CaptureCheck(CaptureNode("Compact resource HUD")==null,"Permanent resource strip must be absent"))yield break;
            OpenHouseInvestigation();yield return new WaitForSecondsRealtime(.25f);Capture(Path.Combine(directory,"investigation_start.png"));yield return new WaitForSecondsRealtime(.2f);
            var listen=CaptureButton("Choice: Прислушаться · 3 мин");
            if(!CaptureCheck(listen!=null&&CaptureClick(listen.gameObject),"Listening must receive an actual pointer click"))yield break;
            yield return null;yield return new WaitForSecondsRealtime(.25f);
            if(!CaptureCheck(Bool(Map(Get(Model.State,"horror_state")),"observed")&&CaptureNode("Conversation: house").GetComponentsInChildren<Text>().Any(t=>t.text.Contains("батарею")),"Listening must reveal an actionable clue"))yield break;
            if(!CaptureCheck(noticeText.text.Length==0,"Long listening result must not overlap investigation controls"))yield break;
            Capture(Path.Combine(directory,"investigation_clue.png"));yield return new WaitForSecondsRealtime(.2f);
            var inspect=CaptureButton("Choice: Пойти проверить: Радио");if(!CaptureCheck(inspect!=null&&CaptureClick(inspect.gameObject),"Radio hypothesis must be reachable from clue"))yield break;
            yield return null;yield return new WaitForSecondsRealtime(.2f);
            int previousCues=horrorAtmosphere.CueCount;var solve=CaptureButton("Choice: Вынуть батарею радио · 5 мин");if(!CaptureCheck(solve!=null&&CaptureClick(solve.gameObject),"Physical countermeasure must receive pointer input"))yield break;
            yield return new WaitForSecondsRealtime(.25f);
            if(!CaptureCheck(Bool(Map(Get(Model.State,"flags")),"house_rule_echo")&&modalKind=="house_result","Correct hypothesis must unlock a persistent rule and visible result"))yield break;
            if(!CaptureCheck(horrorAtmosphere.CueCount==previousCues,"Successful source removal must not replay the threatening sound"))yield break;
            Capture(Path.Combine(directory,"investigation_result.png"));yield return new WaitForSecondsRealtime(.3f);
            string save=Path.Combine(directory,"horror-save.json");if(!CaptureCheck(Model.SaveGame(save)&&Model.LoadGame(save)&&Bool(Map(Get(Model.State,"flags")),"house_rule_echo"),"Learned rule must survive actual Player save/load"))yield break;
            var stock=Map(Get(Model.State,"resources"));object materials=stock["materials"];stock["materials"]=0d;OpenHouseInvestigation();yield return null;yield return new WaitForSecondsRealtime(.2f);
            var ward=CaptureButton("Choice: Заклеить щели · 1 материал · 15 мин");if(!CaptureCheck(ward!=null&&CaptureClick(ward.gameObject),"Seal action must receive pointer input"))yield break;yield return null;
            if(!CaptureCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("нужен один комплект материалов")),"Unaffordable seal must preserve a visible refusal in the panel"))yield break;stock["materials"]=materials;
            Debug.Log("HORROR_INVESTIGATION_RUNTIME_OK: pointer listening, clue, object response, learned rule, save/load");
            ReturnToCorridor();yield return new WaitForSecondsRealtime(4);
            if(!CaptureCheck(horrorAtmosphere.CueCount==previousCues,"Resolved sound must also stay quiet after returning to the corridor"))yield break;
            Model.State["day"]=2;Model.State["minute"]=780;Refresh();
            // Emulate only the new cue fixture; game logic is covered separately by playable actions.
            var h=Map(Get(Model.State,"horror_state"));h["active"]="reflection";h["cue_serial"]=99;Refresh();
            horrorAtmosphere.PlayCue("footsteps");yield return new WaitForSecondsRealtime(.55f);
            if(!CaptureCheck(horrorAtmosphere.CueCount>0&&horrorAtmosphere.ApparitionVisible&&horrorAtmosphere.VisualPulse>.4f,"Cue must create an actual rendered silhouette and darkness pulse"))yield break;
            Capture(Path.Combine(directory,"corridor_presence.png"));yield return new WaitForSecondsRealtime(.1f);
            float signal=0;for(int sample=0;sample<20;sample++){signal=Mathf.Max(signal,atmosphere.EffectSpeechSignalLevel);yield return new WaitForSecondsRealtime(.04f);}
            if(!CaptureCheck(signal>.000001f,"Spatial cue must produce real audio output"))yield break;
            yield return new WaitForSecondsRealtime(1.1f);if(!CaptureCheck(!horrorAtmosphere.ApparitionVisible,"Silhouette must leave after its brief appearance"))yield break;
            Debug.Log("HORROR_CUE_RUNTIME_OK: live spatial output, rendered silhouette, darkness pulse and restoration");
            int cues=horrorAtmosphere.CueCount;OpenHouseInvestigation();yield return new WaitForSecondsRealtime(4);
            if(!CaptureCheck(!horrorAtmosphere.ApparitionVisible&&horrorAtmosphere.CueCount==cues,"Reading must pause automatic cues"))yield break;
            atmosphere.SetVolumes(0,.42f,.72f);yield return new WaitForSecondsRealtime(.15f);if(!CaptureCheck(atmosphere.AudibleSignalLevel<.00001f,"Master mute must also silence new sound layers"))yield break;
            atmosphere.SetVolumes(.8f,.42f,.72f);Debug.Log("HORROR_PAUSE_MUTE_RUNTIME_OK: reading pause and actual zero audio");
            ReturnToCorridor();var e=List(Get(Model.Content,"events")).Select(Map).First(item=>Str(item,"id")=="house_paper_latch");Model.State["pending_event"]=D.Clone(e);Model.State["minute"]=1300;Refresh();yield return new WaitForSecondsRealtime(.4f);
            var disabled=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.GetComponentInChildren<Text>().text.Contains("правило пока не проверено"));
            if(!CaptureCheck(disabled!=null&&!disabled.interactable,"Unlearned story solution must be visibly disabled"))yield break;
            Capture(Path.Combine(directory,"night_voice_event.png"));yield return new WaitForSecondsRealtime(.3f);
            string[] names={"investigation_start","investigation_clue","investigation_result","corridor_presence","night_voice_event"};
            if(!ValidateCaptures(directory,names)){Application.Quit(1);yield break;}
            Debug.Log("HORROR_CAPTURE_OK: 5 fresh images; physical investigation, actual spatial sound and temporary visual threat");Application.Quit(0);
        }
    }
}
