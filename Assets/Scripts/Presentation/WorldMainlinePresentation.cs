using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string worldHostNotice="";int worldHostPage;string worldHostStage="";
        bool WorldMainlinePlace(string room)
        {
            if(MainlineOperationSceneActive)return MainlineOperationAllows(room);
            if(IsRoom(room))return currentRoomId==room&&roomUI!=null;
            if(World==null||World.Eye==null||roomUI!=null||!World.Points.TryGetValue(room,out var point))return false;
            var collider=point.GetComponentInChildren<Collider>();
            return collider!=null&&Vector3.Distance(World.Eye.transform.position,collider.ClosestPoint(World.Eye.transform.position))<=2.7f;
        }
        public void RefreshWorldMainlineNotice()
        {
            if(!Model.MainlineEnabled)return;var stage=Model.MainlineSnapshot();string id=Bool(stage,"world_host")?Str(stage,"id"):"";
            if(id!=""){if(visitorText!=null)visitorText.text="У входной двери стук. Ответьте через глазок.";if(worldHostNotice!=id){if(sounds&&knock)sounds.PlayOneShot(knock,.8f);SoundSubtitle("[У входной двери — стук.]");}}
            worldHostNotice=id;
        }
        public bool TryOpenWorldMainline(string point,string room)
        {
            if(!Model.MainlineEnabled||OpeningSystem.Active(Model.State)||!WorldMainlinePlace(room))return false;
            var stage=Model.MainlineSnapshot();if(room!=Str(stage,"room")&&!List(Get(stage,"actions")).Select(Map).Any(a=>Str(a,"room",Str(stage,"room"))==room))return false;
            OpenMainlinePoint(room);return true;
        }
        public void AddWorldMainlineRoomAction(Transform body,string room)
        {
            if(!Model.MainlineEnabled||OpeningSystem.Active(Model.State))return;
            var stage=Model.MainlineSnapshot();if(room!=Str(stage,"room")&&!List(Get(stage,"actions")).Select(Map).Any(a=>Str(a,"room",Str(stage,"room"))==room))return;
            Choice(body,"Текущее дело: "+Str(Model.MainlineSnapshot(),"title"),()=>TryOpenWorldMainline("story",room),true,20);
        }
        public bool TryOpenWorldMainlinePerson(string id)
        {
            if(!Model.MainlineEnabled||!WorldMainlinePersonPlace(id))return false;
            var options=MainlineSystem.ClueOptions(Model.State,Model.MainlineSnapshot(),id);if(options.Count==0)return false;
            var body=Overlay("npc",780);FocusId="npc:"+id;PortraitAside(id);Heading(body,Str(Npc(id),"name"),40);Small(body,"Текущее дело — уточнение сведений",18,warm);
            foreach(var clue in options){string clueId=Str(clue,"id"),flag=Str(clue,"flag");if(Bool(Map(Get(Model.State,"flags")),flag))Small(body,"Уточнено: "+Str(clue,"title",Str(clue,"text")),18,sage);else Choice(body,Str(clue,"text"),()=>
                {if(!WorldMainlinePersonPlace(id)){Notice("Нужен разговор на месте встречи с персонажем.");return;}var result=Model.Perform("mainline_clue",AfterTheKnock.C.Obj("npc",id,"clue",clueId,"room",Str(Npc(id),"location")));if(!result.Ok){Notice(result.Message);return;}ShowWorldMainlineClueResult(id,result.Message);},true,21);}
            Choice(body,"Закончить разговор",CloseModal,false,19);return true;
        }
        void ShowWorldMainlineClueResult(string id,string message)
        {
            var body=Overlay("npc",780);FocusId="npc:"+id;PortraitAside(id);Heading(body,Str(Npc(id),"name"),40);
            var line=Paragraph(body,"",21);line.name="World mainline clue reply";
            MakeTransientDialogue(line,id,message,()=>{CloseModal();TryOpenWorldMainlinePerson(id);});
        }
        bool WorldMainlinePersonPlace(string id)
        {var npc=Npc(id);return Str(npc,"location")=="outside"&&Bool(Map(Get(Model.State,"flags")),"mainline_contact_"+id)?WorldMainlinePlace("door"):WorldMainlinePlace(Str(npc,"location"));}
        bool AddOutsideMainlineClues(Transform body)
        {
            if(Str(Model.MainlineSnapshot(),"id")!="early_facts"||!WorldMainlinePlace("door"))return false;bool any=false;
            foreach(string id in new[]{"lev","nina"})if(Str(Npc(id),"location")=="outside"&&Bool(Map(Get(Model.State,"flags")),"mainline_contact_"+id))
            {any=true;string person=id;Choice(body,"Уточнить сведения: "+Str(Npc(id),"name"),()=>TryOpenWorldMainlinePerson(person),true,20);}
            return any;
        }
        void OpenWorldMainlineHost()=>OpenLateHostAtDoor();
    }
}
