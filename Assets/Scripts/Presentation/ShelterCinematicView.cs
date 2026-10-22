using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool cinematicActive,cinematicRevealed,prologueReplay;Action cinematicContinue;Text cinematicText;string cinematicFullText;Coroutine cinematicRoutine;
        bool DiagnosticCapture=>Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")>=0&&!OpeningNaturalCapture;
        void ShowCinematicCard(string text,Action continuation)
        {
            CloseModal(false);modalKind="cinematic";modalUI=Layer("Cinematic black card",1);modalUI.GetComponent<Image>().color=Color.black;cinematicActive=true;cinematicRevealed=false;cinematicContinue=continuation;cinematicFullText=text;
            cinematicText=Text("",modalUI.transform,27,Color.white,Resources.Load<Font>("Fonts/CinematicMono")??bodyFont);cinematicText.name="Cinematic narration";cinematicText.alignment=TextAnchor.MiddleCenter;cinematicText.lineSpacing=1.5f;Center(cinematicText.rectTransform,0,0,1270,220);
            var instruction=Text("Пробел / Enter — дальше     Esc — пропустить",modalUI.transform,13,new Color(.56f,.56f,.56f),bodyFont);Bottom(instruction.rectTransform,0,35,1100,24);instruction.alignment=TextAnchor.MiddleCenter;
            var click=modalUI.AddComponent<Button>();click.targetGraphic=modalUI.GetComponent<Image>();click.onClick.AddListener(AdvanceCinematic);SyncInput();Model.PresentationTransitionActive=true;
            if(Application.isPlaying)cinematicRoutine=StartCoroutine(RevealCinematic());else{cinematicText.text=text;cinematicRevealed=true;}
        }
        IEnumerator RevealCinematic()
        {
            for(int i=1;i<=cinematicFullText.Length&&cinematicActive;i++){cinematicText.text=cinematicFullText.Substring(0,i);cinematicText.color=new Color(1,1,1,Mathf.Min(1,i*.12f));yield return new WaitForSecondsRealtime(.022f);}
            cinematicRevealed=true;cinematicRoutine=null;
        }
        void CancelCinematicPresentation()
        {
            if(cinematicRoutine!=null)StopCoroutine(cinematicRoutine);cinematicRoutine=null;
            if(!cinematicActive)return;cinematicActive=false;cinematicContinue=null;
            if(Model!=null)Model.PresentationTransitionActive=transitioning;
        }
        void AdvanceCinematic(){if(!cinematicActive)return;if(!cinematicRevealed){if(cinematicRoutine!=null)StopCoroutine(cinematicRoutine);cinematicRoutine=null;cinematicText.text=cinematicFullText;cinematicText.color=Color.white;cinematicRevealed=true;return;}FinishCinematicCard();}
        void FinishCinematicCard()
        {if(!cinematicActive)return;var continuation=cinematicContinue;cinematicActive=false;cinematicContinue=null;if(cinematicRoutine!=null)StopCoroutine(cinematicRoutine);cinematicRoutine=null;CloseModal();Model.PresentationTransitionActive=false;continuation?.Invoke();}
        void UpdateCinematicInput(){if(Input.GetKeyDown(KeyCode.Escape)){FinishCinematicCard();return;}if(GamePreferences.Down("complete")||Input.GetKeyDown(KeyCode.Return))AdvanceCinematic();}
        void ReplayPrologue(){prologueReplay=true;if(AuthoredPrologue)PrepareAuthoredPrologue();ShowCinematicCard("Я всё ещё помню тишину перед первым стуком.",()=>ShowPrologueScene(0));}
        bool MorningCinematic(int beforeDay)
        {
            if(DiagnosticCapture||Int(Model.State,"minute")<420||Str(Model.State,"ending").Length>0||Map(Get(Model.State,"pending_event")).Count>0)return false;
            int day=Int(Model.State,"day");string id="cinematic_day_"+day;var flags=Map(Get(Model.State,"flags"));
            string text=day==2?"Утром дом выглядел прежним. Только вещи лежали уже не совсем там, где мы их оставили.":day==5?"Я научился слушать дом. Теперь нужно было понять, кому в нём можно верить.":day==9?"Самое страшное началось, когда знакомый голос прозвучал с обеих сторон двери.":day==14?"Наступил день, к которому я готовился. Нужно было выбрать путь из усадьбы." :"";
            if(Model.MainlineEnabled)
            {
                if(Str(Model.MainlineSnapshot(),"id")=="morning_recovery"&&Model.Phase()=="Утро")
                {id="cinematic_rescue_morning";text="Мы вернулись в усадьбу. Теперь нужно помочь раненым, дать людям отдохнуть и подготовить следующую смену.";}
                else if(day>=14)return false;
            }
            if(text.Length==0||Bool(flags,id))return false;flags[id]=true;ShowCinematicCard(text,()=>{Refresh();Model.AutoSave();});return true;
        }
        void OpenAuthoredInvestigation(string family)
        {
            var snapshot=Model.InvestigationSnapshot(family);var body=Overlay("variant",850);Eyebrow(body,"НАБЛЮДЕНИЕ / ПРОВЕРКА");Heading(body,Str(snapshot,"title","Проверка дома"),40);
            if(Bool(snapshot,"observed"))Paragraph(body,Str(snapshot,"clue"),21);
            else Choice(body,"Осмотреть признаки"+DurationLabel(3),()=>{var result=Model.Perform("variant_observe",Payload("family",family));if(result.Ok)OpenAuthoredInvestigation(family);else Notice(result.Message,warm);},true,21);
            if(Bool(snapshot,"observed")&&!Bool(snapshot,"probed")){Paragraph(body,Str(snapshot,"probe"),20);Choice(body,"Выполнить проверку"+DurationLabel(8)+EnergyLabel("variant_probe",Payload("family",family)),()=>{var result=Model.Perform("variant_probe",Payload("family",family));if(result.Ok)OpenAuthoredInvestigation(family);else Notice(result.Message,warm);},true,21);}
            if(Bool(snapshot,"probed"))Paragraph(body,Str(snapshot,"result"),21);
            if(family=="generator"||family=="supplies")Choice(body,family=="generator"?"Поставить метку на креплении":"Опломбировать шкаф",()=>{var result=Model.Perform("mark_object",Payload("object",family=="generator"?"generator":"storage"));Notice(result.Message);},false,19);
            Choice(body,"Сопоставить с записями",OpenJournal,false,20);Choice(body,"Вернуться",CloseModal,false,19);
        }
    }
}
