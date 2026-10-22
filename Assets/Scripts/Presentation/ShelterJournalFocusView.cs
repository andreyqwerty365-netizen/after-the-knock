using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void RenderFocusedJournal(Transform body)
        {
            var stage=Model.MainlineEnabled?Model.MainlineSnapshot():null;
            if(stage==null)
            {
                Paragraph(body,"Здесь сохраняются наблюдения и ответы людей. Для проверки найдите запись, прочитайте источник, затем сравните её с новым наблюдением. Все прежние записи находятся в архиве.",21);
                Small(body,OpeningSystem.Active(Model.State)?OpeningSystem.Goal(Model.State):"Начните с осмотра предмета или разговора. Журнал сам по себе не выполняет поручения.",18,warm);return;
            }
            Heading(body,Str(stage,"title"),32);Paragraph(body,Str(stage,"objective"),20);
            if(Str(stage,"id")=="early_facts")
            {
                Small(body,"Сначала уточните сведения у Льва и Нины в их комнатах. Их ответы появятся ниже. Затем откройте эти записи в лазарете и сопоставьте сведения перед осмотром.",18,warm);
                var entries=List(Get(Model.State,"journal")).Select(Map).ToList();
                foreach(string id in new[]{"lev","nina"})
                {
                    string flag="mainline_clue_"+id;var entry=entries.FirstOrDefault(e=>Str(e,"id")==flag);
                    Heading(body,Str(Npc(id),"name",id),25);
                    if(entry==null)Paragraph(body,"Ответ ещё не записан. Найдите персонажа и выберите вопрос о текущем деле.",19);
                    else{Paragraph(body,Str(entry,"text"),20);Small(body,"Источник: личный разговор. Это уточнение, а не доказательство вины.",15,sage);}
                }
                bool complete=Bool(Map(Get(Model.State,"flags")),"mainline_clues_compared");
                if(complete){Small(body,"Сведения сопоставлены. Следующий шаг — медицинский осмотр в лазарете.",18,sage);return;}
                bool collected=entries.Any(e=>Str(e,"id")=="mainline_clue_lev")&&entries.Any(e=>Str(e,"id")=="mainline_clue_nina");
                var compare=Choice(body,"Сопоставить два уточнения",()=>
                {
                    if(currentRoomId!="infirmary"){Notice("Записи для общего осмотра лежат в лазарете. Сверим их там.");return;}
                    var result=Model.Perform("mainline_compare",Payload("room","infirmary"));OpenJournal();Notice(result.Message,result.Ok?paper:warm);
                },true,21);compare.name="Journal compare early facts";compare.interactable=collected&&currentRoomId=="infirmary";
                if(!collected)Small(body,"Для сверки нужны оба ответа — сначала разговоры.",17,warm);
                else if(currentRoomId!="infirmary")Small(body,"Откройте журнал у записей в лазарете. Сверка доступна на месте осмотра.",17,warm);
                return;
            }
            Small(body,Str(stage,"step_hint"),18,warm);
            Heading(body,"Последние записи",25);
            var recent=List(Get(Model.State,"journal")).Select(Map).Reverse().Take(3).ToList();
            if(recent.Count==0)Paragraph(body,"Отдельных записей пока нет. Сведения появляются после наблюдения и разговора.",19);
            foreach(var entry in recent)
            {
                string text=Str(entry,"text",Str(entry,"body"));string preview=text.Length>180?text.Substring(0,177)+"…":text;
                string id=Str(entry,"id");Choice(body,Str(entry,"source","Запись")+" · день "+Int(entry,"day",1),()=>{journalFilter="all";selectedJournalId=id;OpenJournal();},false,19);Paragraph(body,preview,18);
            }
            Small(body,"Полный текст и связанные источники — во вкладке «Архив записей». Расхождения не означают, что персонаж лжёт.",16,sage);
        }
    }
}
