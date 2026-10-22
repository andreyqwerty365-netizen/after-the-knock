using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        MedicineCabinetMechanism medicineCabinet,activeMedicineCabinet;
        Text medicineHint,medicineProgress;
        Button medicineContinue;
        string medicineError="";
        float medicineErrorUntil;
        bool closingMedicine;
        void OpenMedicineCabinet()
        {OpenMedicineCabinet(false);}
        void OpenMedicineCabinet(bool story)
        {
            var result=Model.Perform("medicine_cabinet_enable");if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);
            storyMedicineContext=story;
            medicineError="";
            if(medicineCabinet==null)medicineCabinet=MedicineCabinetMechanism.Install(World.transform,bodyFont);
            float compact=Mathf.Clamp01((16f/9f-World.Eye.aspect)*2.25f);
            activeMedicineCabinet=medicineCabinet;activeMedicineCabinet.gameObject.SetActive(true);activeMedicineCabinet.SetInspectionScale(Mathf.Lerp(2.4f,3f,compact));activeMedicineCabinet.Apply(Model.MedicineCabinetSnapshot(),true);activeMedicineCabinet.InspectionLight.enabled=true;
            FocusId="medicine_cabinet";modalKind="medicine_cabinet";modalUI=Layer("Physical medicine cabinet",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;HideRoomForItemInspection();
            World.Eye.transform.position=activeMedicineCabinet.transform.TransformPoint(new Vector3(.35f,.98f,Mathf.Lerp(-2.6f,-3.1f,compact)));World.Eye.transform.LookAt(activeMedicineCabinet.transform.TransformPoint(new Vector3(Mathf.Lerp(.29f,.40f,compact),.50f,-.02f)));World.Eye.fieldOfView=45;
            foreach(string part in new[]{"door","latch","bottle_0","bottle_1","bottle_2","tray","shelf_0","shelf_1","shelf_2"})
            {
                var image=Image("Medicine cabinet physical input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<MedicineCabinetInput>();input.Mechanism=activeMedicineCabinet;input.Target=activeMedicineCabinet.Part(part);input.HitShape=activeMedicineCabinet.ControlShape(part);input.Eye=World.Eye;input.Part=part;
                input.Begin=()=>MedicineBegin(part);input.Read=()=>part.StartsWith("bottle_")?Float(Model.MedicineCabinetSnapshot(),"angle_"+part.Substring(7)):Float(Model.MedicineCabinetSnapshot(),part);
                input.Commit=value=>MoveMedicine(part,value);input.Click=()=>ClickMedicine(part);
            }
            var panel=Image("Medicine cabinet instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.94f);
            var rect=panel.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(1,.5f);rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(390,720);rect.anchoredPosition=new Vector2(-30,0);
            var body=Node("Medicine instruction contents",panel.transform);Fill(body,24,24,24,24);Vertical(body,10);Eyebrow(body,"ЛАЗАРЕТ / ПРОВЕРКА ЗАПАСА");Heading(body,"Шкафчик с лекарствами",30);medicineHint=Paragraph(body,"",19);medicineProgress=Small(body,"",18,sage);
            if(storyMedicineContext)
            {
                Paragraph(body,"Нина: «Марку нужно обработать рану. Поверни флакон этикеткой к себе: нужны действующая отметка и целая пломба. Проверенный — на лоток, остальные — на полку».",18);
                Small(body,"Щёлкните, чтобы взять флакон; зажмите и двигайте мышью в стороны, чтобы повернуть. Осмотр бесплатен; обработка раны — после подтверждения.",17,sage);
            }
            else
            {
                Small(body,"Защёлка — вверх, дверца — влево. Щёлкните по флакону, чтобы взять. Зажмите его и двигайте мышь в стороны, чтобы повернуть. Щёлкните по подсвеченному месту: полка возвращает флакон, лоток принимает проверенный препарат.",17,sage);
                Small(body,"Нужна отметка «Годен к выдаче» и целая пломба. Осмотр не тратит лекарства, время или энергию; лечение назначается отдельно.",17,sage);
            }
            medicineContinue=Choice(body,"Продолжить · выбрать лечение",ContinueMedicineCabinet,true,19);medicineContinue.name="Continue medicine cabinet";
            var exit=Node("Leave medicine cabinet",modalUI.transform);BottomLeft(exit,45,30,300,60);Vertical(exit,0);Choice(exit,"Отложить проверку",CloseModal,false,19);
            RefreshMedicineHint();SyncInput();FadeIn(modalUI,.15f);
        }
        bool MedicineBegin(string part)
        {
            var state=Model.MedicineCabinetSnapshot();string error="";int held=Int(state,"held",-1);
            if(!activeMedicineCabinet.IsSettled&&!(part.StartsWith("bottle_")&&activeMedicineCabinet.CanRotateBottle(int.Parse(part.Substring(7)))))error="Дождитесь, пока предмет остановится.";
            else if(part=="door"&&Float(state,"latch")<.95f)error="Сначала поднимите защёлку.";
            else if(part=="door"&&held>=0)error="Сначала верните флакон или поставьте его на лоток.";
            else if(part=="latch"&&Float(state,"door")>.05f)error="Сначала закройте дверцу.";
            else if(part.StartsWith("bottle_")&&Float(state,"door")<.95f)error="Полностью откройте дверцу.";
            else if(part.StartsWith("bottle_")&&held>=0&&held!=int.Parse(part.Substring(7)))error="Верните текущий флакон, прежде чем брать другой.";
            else if((part=="tray"||part.StartsWith("shelf_"))&&held<0)error="Сначала возьмите флакон.";
            else if(part.StartsWith("shelf_")&&part!="shelf_"+held)error="Верните флакон на его подсвеченное место на полке.";
            if(error.Length>0){MedicineError(error);return false;}
            medicineError="";
            RefreshMedicineHint();return true;
        }
        void MoveMedicine(string part,float value)
        {
            if(activeMedicineCabinet==null)return;
            var payload=AfterTheKnock.C.Obj("source","medicine_cabinet","value",Math.Round((double)value,6));string action;
            if(part.StartsWith("bottle_")){payload["index"]=int.Parse(part.Substring(7));action="medicine_cabinet_rotate";}
            else{payload["part"]=part;action="medicine_cabinet_move";}
            var result=Model.Perform(action,payload);if(result.Ok)activeMedicineCabinet.CompletePreview();else activeMedicineCabinet.CancelPreview();activeMedicineCabinet.Apply(Model.MedicineCabinetSnapshot());RefreshMedicineHint();
            if(!result.Ok){MedicineError(result.Message);return;}
            if(!part.StartsWith("bottle_"))MedicineSound(part=="latch"?"latch":"lid");
        }
        void ClickMedicine(string part)
        {
            var state=Model.MedicineCabinetSnapshot();int held=Int(state,"held",-1);ActionResult result;
            if(part.StartsWith("bottle_"))
            {
                int index=int.Parse(part.Substring(7));if(held==index){RefreshMedicineHint();return;}result=Model.Perform("medicine_cabinet_pick",AfterTheKnock.C.Obj("source","medicine_cabinet","index",index));
            }
            else if(part=="tray")
            {
                result=Model.Perform("medicine_cabinet_place",AfterTheKnock.C.Obj("source","medicine_cabinet","index",held));
                if(!result.Ok&&held>=0&&Bool(state,"read_"+held))Model.Perform("medicine_cabinet_return",AfterTheKnock.C.Obj("source","medicine_cabinet"));
            }
            else result=Model.Perform("medicine_cabinet_return",AfterTheKnock.C.Obj("source","medicine_cabinet"));
            activeMedicineCabinet.Apply(Model.MedicineCabinetSnapshot());RefreshMedicineHint();if(result.Ok)MedicineSound("tray");else MedicineError(result.Message);
        }
        void UpdateMedicineCabinet()
        {
            if(activeMedicineCabinet==null||Model==null||TesterPresentationPause.IsPaused(this))return;
            var state=Model.MedicineCabinetSnapshot();activeMedicineCabinet.Apply(state);
            int held=Int(state,"held",-1);
            if(held>=0&&!Bool(state,"read_"+held)&&activeMedicineCabinet.IsSettled)
            {
                float angle=activeMedicineCabinet.BottleAngle(held);
                if(angle>=.44f&&angle<=.56f)
                {
                    Model.Perform("medicine_cabinet_observe",AfterTheKnock.C.Obj("source","medicine_cabinet","index",held,"angle",Math.Round((double)angle,6)));
                    activeMedicineCabinet.Apply(Model.MedicineCabinetSnapshot());
                }
            }
            RefreshMedicineHint();
        }
        void RefreshMedicineHint()
        {
            if(medicineHint==null)return;var state=Model.MedicineCabinetSnapshot();int held=Int(state,"held",-1),selected=Int(state,"selected",-1),target=Int(state,"target_index",0);
            medicineHint.text=Bool(state,"ready")?(storyMedicineContext?"Нина: «Этот препарат проверен. Теперь можно обработать рану Марка». До подтверждения лекарства не расходуются.":"Препарат проверен, шкафчик закрыт. Можно перейти к выбору лечения."):held>=0?!Bool(state,"read_"+held)?"Поверните флакон этикеткой к себе. Чтобы отложить осмотр, щёлкните по подсвеченному месту на полке.":held==target?"Пломба цела, отметка действующая. Щёлкните по подсвеченному лотку «К выдаче» или верните флакон на подсвеченную полку.":"Этот флакон выдавать нельзя. Щёлкните по подсвеченному месту на полке, чтобы вернуть.":selected==target?Float(state,"door")>.05f?"Препарат на лотке. Закройте дверцу, затем опустите защёлку.":"Опустите защёлку шкафчика.":Float(state,"door")>=.95f?"Щёлкните по флакону и проверьте этикетку на обороте.":Float(state,"latch")<.95f?"Поднимите защёлку и откройте дверцу.":"Потяните дверцу влево, до упора.";
            medicineProgress.text="Этикетка: "+(held>=0?(Bool(state,"read_"+held)?"прочитана":"не осмотрена"):"возьмите флакон")+"\nЛекарств в запасе: "+StockAmount(Map(Get(Model.State,"resources")),"medicine");
            medicineContinue.interactable=Bool(state,"ready")&&activeMedicineCabinet.IsSettled&&(!storyMedicineContext||StoryItemCanConfirm("medicine"));
            if(storyMedicineContext){medicineContinue.GetComponentInChildren<Text>().text=StoryItemConfirmLabel("medicine");var option=StoryItemOption("medicine");if(Bool(state,"ready")&&option!=null&&!Bool(option,"available"))medicineHint.text=Str(option,"problem");}
            if(medicineError.Length>0&&TesterPresentationPause.Time(this)<medicineErrorUntil)medicineHint.text=medicineError;
        }
        void MedicineError(string message){medicineError=message;medicineErrorUntil=TesterPresentationPause.Time(this)+2.2f;if(medicineHint!=null)medicineHint.text=message;}
        void MedicineSound(string key){var clip=Resources.Load<AudioClip>("Audio/Toolbox/"+key);if(clip!=null&&sounds!=null)sounds.PlayOneShot(clip,.17f);}
        void ContinueMedicineCabinet(){if(!Bool(Model.MedicineCabinetSnapshot(),"ready")||!activeMedicineCabinet.IsSettled)return;if(storyMedicineContext){CommitStoryItem("medicine");return;}CloseModal();OpenRoomTask("treat","infirmary");}
        void CloseMedicineCabinet()
        {
            if(activeMedicineCabinet==null||closingMedicine)return;closingMedicine=true;
            try
            {
                if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<MedicineCabinetInput>())input.Cancel();
                Model.Perform("medicine_cabinet_return",AfterTheKnock.C.Obj("source","medicine_cabinet"));activeMedicineCabinet.CancelPreview();activeMedicineCabinet.Apply(Model.MedicineCabinetSnapshot(),true);activeMedicineCabinet.InspectionLight.enabled=false;activeMedicineCabinet.gameObject.SetActive(false);activeMedicineCabinet=null;medicineHint=medicineProgress=null;medicineContinue=null;
            }
            finally{closingMedicine=false;storyMedicineContext=false;}
        }
    }
}
