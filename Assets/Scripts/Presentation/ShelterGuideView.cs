using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool RequireMechanicGuide(string kind,Action continuation)
        {
            // The object explains its controls; the handbook is available on demand.
            return false;
        }
        void PreviewMechanicThought(string kind)
        {
            // Approaching an object is exploration; its controls explain it after the player chooses to act.
        }
        void AddGuideAccess(Transform parent)
        {
            if(modalKind=="guide")return;
            var button=Choice(parent,"Справочник",OpenGlossary,false,17);button.name="Guide reopen";
            var rect=button.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(1,1);rect.pivot=new Vector2(1,1);rect.anchoredPosition=new Vector2(-48,-40);rect.sizeDelta=new Vector2(195,45);
        }
        void OpenGlossary()
        {
            var body=GuidePaper();Heading(body,"Памятка жильца усадьбы",39).color=GuideInk;
            Paragraph(body,"У каждого места своя работа. Кухня — еда, спальня — сон и дежурства, лазарет — помощь, склад — припасы и вылазки, подвал — техника. Для сна нажмите кровать, для дежурства — записную книжку. Наведите курсор на предмет или человека: тонкий контур покажет, с чем можно взаимодействовать. Нажмите на сам предмет или человека.",20).color=GuideInk;
            foreach(var chapter in MechanicGuideSystem.Chapters){string key=chapter.Id;GuideChoice(body,chapter.Title,()=>ShowMechanicGuide(key,OpenGlossary));}
            GuideChoice(body,"Закрыть книгу",CloseModal);
        }
        static Color GuideInk=>new Color(.19f,.15f,.10f);
        void FrameRoomInteraction()
        {
            if(modalUI==null||modalKind=="npc"||modalKind=="guide"||modalKind=="mirror"||modalKind=="journal"||modalKind=="story_temperature"||modalKind=="story_rats"||FocusId=="map")return;
            var shade=modalUI.GetComponent<Image>();if(shade!=null){var color=shade.color;color.a=.16f;shade.color=color;}
            var reading=modalUI.transform.Find("Reading area") as RectTransform;if(reading==null)return;
            Box(reading,800,80,600,745);
        }
        RectTransform GuidePaper()
        {
            var body=Overlay("guide",865);var sheet=Image("Open handbook pages",modalUI.transform);Box(sheet.rectTransform,88,48,1000,805);sheet.color=new Color(.85f,.79f,.64f,1);sheet.raycastTarget=true;sheet.transform.SetSiblingIndex(1);
            var binding=Image("Handbook binding",sheet.transform);binding.color=new Color(.32f,.22f,.13f);binding.rectTransform.anchorMin=new Vector2(0,0);binding.rectTransform.anchorMax=new Vector2(0,1);binding.rectTransform.offsetMin=new Vector2(0,0);binding.rectTransform.offsetMax=new Vector2(16,0);
            Small(body,"КРАТКАЯ МЕТОДИЧКА / МОЖНО ПЕРЕЧИТАТЬ",15,GuideInk);
            if(Application.isPlaying)StartCoroutine(OpenGuideAnimation(modalUI.GetComponent<RectTransform>()));return body;
        }
        Button GuideChoice(Transform parent,string label,Action action)
        {
            var b=Choice(parent,label,action,false,19);var hover=b.GetComponent<ShelterTextHover>();hover.BaseColor=GuideInk;hover.HoverColor=new Color(.48f,.25f,.10f);b.GetComponentInChildren<Text>().color=GuideInk;return b;
        }
        void ShowMechanicGuide(string kind,Action continuation=null)
        {
            var chapter=MechanicGuideSystem.Chapter(Model.State,kind);if(chapter==null){continuation?.Invoke();return;}
            var body=GuidePaper();Heading(body,chapter.Title,39).color=GuideInk;
            Small(body,"ДЛЯ ЧЕГО",15,GuideInk);Paragraph(body,chapter.Purpose,21).color=GuideInk;
            string steps=StoryMode?chapter.Steps:kind=="watch"?"В спальне нажмите записную книжку у места дежурства. Можно остаться у двери самому или поручить смену свободному жильцу. В первую ночь договоритесь с Верой. Дежурство и сон выбирают у разных предметов.":kind=="rest"?Model.TimeCycleEnabled?"В спальне ваша кровать стоит справа. Вечером возьмите лежащий на ней молитвенник и листайте правой страницей по одной; левой можно вернуться назад. После последней молитвы завершите чтение ещё одним кликом — начнётся ночная смена. Ночью нажмите на свою кровать и выберите сон до утра; утром — сон до вечера. Отдых жильцу назначают у кровати, кушетки или доски поручений в кухне.":"Для собственного сна нажмите кровать в спальне и выберите число часов. Отдых жильцу назначают у кровати, кушетки или доски поручений в кухне. Перед сном договоритесь о смене у записной книжки.":kind=="rations"?"На кухне нажмите на общий стол и выберите полный, экономный или минимальный паёк. Последствия и расход указаны рядом с выбором. Проверьте запас еды и воды на всех жильцов и себя.":chapter.Steps;
            if(!StoryMode&&kind=="rest"&&StoryPrayerSystem.Enabled(Model.State))steps="Вечером или ночью в спальне возьмите молитвенник с вашей кровати. Правая страница автоматически перелистает оставшиеся молитвы; левая возвращает назад. Можно положить книгу: прочитанные страницы сохранятся. Полное чтение готовит к нынешней ночной смене. Вечером начало ночи подтверждается отдельной кнопкой; ночью вернитесь к карте для решения о выходе. Утром читать не требуется. Дежурство назначают у записной книжки, сон — у кровати.";
            Small(body,"КАК ДЕЙСТВОВАТЬ",15,GuideInk);Paragraph(body,steps,20).color=GuideInk;
            Small(body,"ЧТО ИЗМЕНИТСЯ",15,GuideInk);Paragraph(body,StoryMode?chapter.Result:kind=="rest"&&StoryPrayerSystem.Enabled(Model.State)?StoryPrayerSystem.Consequence(Model.State)+" Книга не защищает дом, не раскрывает личность людей и не заменяет пайки, дежурство, термометр или будильник. Решения у карты и начало ночи подтверждаются отдельно; их цена и последствия указаны при выборе.":Model.TimeCycleEnabled&&kind=="rest"?"Разговоры, работа и сюжетные действия занимают указанное время. Сон и ожидание переводят к выбранному времени: расходуются припасы, приходят гости, действуют сроки обещаний. Утром даётся новый суточный запас энергии с учётом ночи. Дневной сон снимает усталость, но повторно энергию не пополняет. Чтение книги завершает вечер.":Model.TimeCycleEnabled&&kind=="window"?"Обычное наблюдение доступно без расхода времени и энергии. Сюжетный сеанс связи может занимать время: цена указана у его действия. Окно можно открыть или закрыть ручкой на раме.":chapter.Result,20).color=GuideInk;
            GuideChoice(body,continuation!=null?"Понятно · перейти к действию":"Закрыть книгу",()=>{MechanicGuideSystem.Read(Model.State,kind);CloseModal();continuation?.Invoke();}).name="Guide close";
            if(continuation==null)GuideChoice(body,"Все главы",OpenGlossary);
        }
        IEnumerator OpenGuideAnimation(RectTransform rect)
        {
            float t=0;while(rect!=null&&t<.18f*GamePreferences.MotionScale){t+=Time.unscaledDeltaTime;float p=Mathf.SmoothStep(0,1,t/Mathf.Max(.001f,.18f*GamePreferences.MotionScale));rect.localScale=new Vector3(Mathf.Lerp(.985f,1,p),Mathf.Lerp(.95f,1,p),1);yield return null;}if(rect!=null)rect.localScale=Vector3.one;
        }
    }
}

