using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool StoryTemperatureAtMainline(string stage)=>stage=="delayed_departure"&&StoryTemperatureSystem.Enabled(Model.State);
        bool TryOpenStoryTemperature(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(room!="map"||!StoryTemperatureAtMainline(Str(stage,"id"))||Bool(Model.TemperatureSnapshot(),"ready"))return false;
            var body=Overlay("temperature_route_guide",780);FocusId="mainline:map";
            Eyebrow(body,"ВЕРА / ПЕРЕД РЕШЕНИЕМ О ВЫХОДЕ");Heading(body,"Сначала сверим признаки",39);
            Paragraph(body,"Вера: «Термометр висит в коридоре, у окна. Сними свежее показание, посмотри во двор и сопоставь признаки. Если радио работает — проверь и сводку. Одной температуры мало, чтобы решить, можно ли идти».",22);
            Small(body,"Затем вернись к карте. Оба решения — остаться ради запаса или выйти проверить опоры — остаются за тобой. Наблюдение не выбирает ответ и не тратит припасы.",19,warm);
            Choice(body,"Подойти к термометру в коридоре",()=>{CloseModal();Notice("Термометр — в коридоре у окна. Сними показание и сопоставь его с видом во дворе.");},true,21).name="Story temperature route return";
            Choice(body,"Вернуться к карте",()=>OpenMainlinePoint("map"),false,19);return true;
        }
        void OpenStoryTemperature()
        {
            var snapshot=Model.TemperatureSnapshot();var body=Overlay("story_temperature",710);FocusId="thermometer";FrameMeshyThermometer(body);
            Eyebrow(body,"ТЕРМОМЕТР У ОКНА / НАБЛЮДЕНИЕ");Heading(body,Bool(snapshot,"has_reading")?TemperatureNumber(Float(snapshot,"value")):"— °C",61,warm);
            if(Bool(snapshot,"has_reading"))
            {
                Paragraph(body,Str(snapshot,"reading_text"),20).name="Story temperature reading history";
                Small(body,Bool(snapshot,"fresh")?"Свежее показание для текущей части суток.":"Это прежнее показание. Сейчас нужно измерить заново.",18,Bool(snapshot,"fresh")?sage:warm);
            }
            else Paragraph(body,"Вера: «Сначала сними показание. Потом сверим с тем, что видно во дворе. Погоду по одному столбику не угадывают».",21);
            Paragraph(body,Str(snapshot,"advice"),20).name="Story temperature advice";
            Small(body,"Окно: "+(Bool(snapshot,"has_window")?"есть свежее наблюдение":"нужно осмотреть двор")+". Радио: "+(Bool(snapshot,"has_radio")?"свежая сводка принята":"свежая сводка не принята; сравнение возможно и без питания")+".",17,sage);
            Small(body,Bool(snapshot,"ready")?"Сведения сопоставлены. Решение принимается отдельно у карты или перед ночной сменой.":"Измерение и сравнение бесплатны. Начало ночи и выход подтверждаются отдельно.",17,warm);
            // Reading can scroll; the controls remain below it at both supported aspect ratios.
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;viewport.offsetMin+=new Vector2(0,220);
            var footer=Node("Story temperature fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(24,16);footer.offsetMax=new Vector2(-24,218);Vertical(footer,4);
            Choice(footer,"Снять показание",()=>TemperatureAct("story_temperature_read"),true,20).name="Story temperature read";
            var compare=Choice(footer,"Сопоставить показания и наблюдения",()=>TemperatureAct("story_temperature_compare"),true,20);compare.name="Story temperature compare";compare.interactable=Bool(snapshot,"fresh")&&Bool(snapshot,"has_window");
            var observations=Row(footer,39);
            Choice(observations,"Осмотреть окно",()=>TemperatureOpenObservation("window"),false,18).name="Story temperature window";
            Choice(observations,"Проверить радио",()=>TemperatureOpenObservation("radio"),false,18).name="Story temperature radio";
            Choice(footer,StoryTemperatureSystem.Current(Model.State)=="route"&&Bool(snapshot,"ready")?"Вернуться в дом · затем к карте":"Отойти",()=>{CloseModal();if(StoryTemperatureSystem.Current(Model.State)=="route")Notice("Оба варианта решения ждут у карты в коридоре.");},false,19).name="Story temperature close";
        }
        static string TemperatureNumber(float value)=>value.ToString("+0.##;-0.##;0",System.Globalization.CultureInfo.InvariantCulture)+" °C";
        void FrameMeshyThermometer(RectTransform body)
        {
            var thermometer=World.Thermometer;if(thermometer==null)return;
            var panel=(RectTransform)body.parent.parent;panel.anchorMin=panel.anchorMax=new Vector2(1,1);panel.pivot=new Vector2(1,1);panel.anchoredPosition=new Vector2(-40,-86);
            World.Thermometer.SetTemperature(Float(Map(Get(Model.State,"weather")),"temperature"));
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            var eye=World.Eye;var target=thermometer.transform.TransformPoint(new Vector3(0,.215f,.015f));eye.transform.rotation=thermometer.transform.rotation*Quaternion.Euler(0,180,0);eye.fieldOfView=43;
            float distance=.72f;float halfWidth=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f)*distance*eye.aspect;
            eye.transform.position=target-eye.transform.forward*distance+eye.transform.right*halfWidth*.48f;
            thermometer.InspectionLight.enabled=true;
        }
        void TemperatureAct(string action)
        {
            var result=Model.Perform(action,AfterTheKnock.C.Obj("source","thermometer"));if(!result.Ok){Notice(result.Message);return;}
            Tick();OpenStoryTemperature();Refresh();
        }
        void TemperatureOpenObservation(string id)
        {CloseModal();SelectObject(id);}
    }
}
