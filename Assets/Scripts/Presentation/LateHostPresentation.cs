using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string worldHostAction="";
        void OpenLateHostAtDoor()
        {
            if(!WorldMainlinePlace("door"))return;
            var stage=Model.MainlineSnapshot();if(!Bool(stage,"world_host"))return;
            if(TryOpenStoryPeephole(OpenLateHostAtDoor))return;
            string stageId=Str(stage,"id");
            if(worldHostStage!=stageId){worldHostStage=stageId;worldHostPage=0;worldHostAction="";}
            var options=List(Get(stage,"actions")).Select(Map).Where(a=>Str(a,"room",Str(stage,"room"))=="door").ToList();
            if(options.Count==0)return;
            if(options.Count==1)worldHostAction=Str(options[0],"id");
            var action=options.FirstOrDefault(a=>Str(a,"id")==worldHostAction);
            int pose=LateHostPose(stageId,worldHostPage);
            var body=SceneOverlay("exterior",CharacterArtwork.HostPosePath(pose),true,"door","host");FocusId="door";
            activePortrait=exteriorScene.Artwork.gameObject.AddComponent<PortraitMotion>();activePortrait.ConfigureDoor(exteriorScene.Artwork,"host","neutral");activePortrait.SetHostPose(pose,0);
            Eyebrow(body,"РАЗГОВОР У ВХОДНОЙ ДВЕРИ");StoryPeepholeReadAgain(body,OpenLateHostAtDoor);Heading(body,"Хозяин",40);
            var choices=Node("Visitor response options",body);Vertical(choices,8);
            if(action==null)
            {
                Paragraph(body,Str(stage,"objective"),21);
                foreach(var option in options)
                {
                    string id=Str(option,"id");
                    if(!Bool(option,"available"))Small(choices,Str(option,"problem"),18,warm);
                    var button=Choice(choices,Str(option,"text")+LateHostPrice(option),()=>{worldHostAction=id;worldHostPage=0;OpenLateHostAtDoor();},true,21);
                    button.name="Host response: "+stageId+":"+id;button.interactable=LateHostCanChoose(stageId,option);
                }
                AddLateHostPause(choices);return;
            }
            string speech=Str(action,"result");if(speech.Length==0)speech=Str(stage,"objective");
            var line=Paragraph(body,"",21);line.name="Current dialogue line";MakeDialogue(line,"host",speech);
            choices.SetAsLastSibling();
                string actionId=Str(action,"id");
                if(!Bool(action,"available"))Small(choices,Str(action,"problem"),18,warm);
                var commitButton=Choice(choices,Str(action,"text")+LateHostPrice(action),()=>
                {
                    if(!WorldMainlinePlace("door")){Notice("Подойдите к двери.");return;}
                    if(TryOpenPhysicalMainlineWork(stage,action,"door"))return;
                    var result=Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage",stageId,"action",actionId,"room","door"));
                    if(!result.Ok){Notice(result.Message);return;}
                    worldHostStage="";worldHostAction="";CloseModal();Refresh();
                    if(Str(Model.State,"ending")=="")Notice("Разговор окончен. Запись сохранена; новая цель — в B.");
                },true,21);
                commitButton.name="Mainline action: "+stageId+":"+actionId;commitButton.interactable=LateHostCanChoose(stageId,action);
                if(options.Count>1)Choice(choices,"Вернуться к выбору ответа",()=>{worldHostAction="";worldHostPage=0;OpenLateHostAtDoor();},false,19);
            AddLateHostPause(choices);choices.gameObject.SetActive(false);StartCoroutine(AfterTyping(choices.gameObject));
            if(Application.isPlaying)
            {
                var expected=modalUI;int shownPose=pose;
                modalUI.AddComponent<ItemUpdate>().Step=_=>
                {
                    if(modalUI!=expected||activePortrait==null||!DialogueSpeechActive)return;
                    int nextPose=LateHostPose(stageId,dialoguePage);if(nextPose==shownPose)return;
                    shownPose=nextPose;activePortrait.SetHostPose(nextPose,0);
                };
            }
        }
        bool LateHostCanChoose(string stage,System.Collections.Generic.Dictionary<string,object> action)
        {
            if(Bool(action,"available"))return true;
            string pending=MainlineWorkSystem.Problem(Model.State,stage,Str(action,"id"));
            return pending!=""&&pending==Str(action,"problem");
        }
        void AddLateHostPause(Transform choices)
        {
            Choice(choices,"Отойти · пока не отвечать",()=>
            {
                var result=Model.Perform("mainline_host_defer");if(!result.Ok){Notice(result.Message);return;}
                CloseModal();Refresh();Notice(StoryMode?"Пока не отвечаю. Хозяин остаётся у двери; вернусь к разговору, когда решу.":"Пока не отвечаю. Хозяин остаётся у двери; сроки продолжают идти.");
            },false,19);
        }
        string LateHostPrice(System.Collections.Generic.Dictionary<string,object> action)
        {
            int minutes=Int(action,"quote_minutes",Int(action,"duration"));string stock=StockText(Map(Get(action,"cost")),true);
            return QuotedActionLabel(action)+(stock.Length>0?" · "+stock:"");
        }
        static int LateHostPose(string stage,int page)
        {
            int start=stage=="host_first"?1:stage=="pharmacy_hint"?3:stage=="host_admission"||stage=="enforce_contract"?5:stage=="after_round"?6:3;
            return Mathf.Clamp(start+page,1,6);
        }
    }
}
