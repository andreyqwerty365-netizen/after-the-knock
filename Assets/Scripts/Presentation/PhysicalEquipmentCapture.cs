using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        PhysicalEquipmentInput PhysicalInput(string name)
        {return modalUI==null?null:modalUI.GetComponentsInChildren<PhysicalEquipmentInput>().FirstOrDefault(i=>i.name==name);}
        PointerEventData PhysicalPointer(PhysicalEquipmentInput input)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.SendMessage("LateUpdate");
            return new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(input.HitShape.bounds.center),button=PointerEventData.InputButton.Left};
        }
        bool PhysicalPress(string name)
        {
            var input=PhysicalInput(name);if(input==null)return false;var pointer=PhysicalPointer(input);
            if(!input.IsRaycastLocationValid(pointer.position,null))return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(input!=null)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return true;
        }
        bool PhysicalBreakerPull()
        {
            var input=PhysicalInput("Physical breaker drag input");if(input==null)return false;var pointer=PhysicalPointer(input);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            pointer.position+=Vector2.down*Mathf.Max(40,Screen.height*.085f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
            if(input!=null){ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);}return Bool(Model.InteractionSnapshot(),"isolated");
        }
        IEnumerator PhysicalFetchWrench()
        {
            CloseModal();World.FocusPointForCapture("basement_tools");Physics.SyncTransforms();
            bool hitKey=Physics.Raycast(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)),out var hit,2.7f);
            var point=hitKey?hit.collider.GetComponentInParent<ShelterPoint>():null;
            if(!CaptureCheck(point!=null&&point.Id=="basement_tools","the actual first-person ray selects the visible toolbox"))yield break;
            yield return PhysicalOpenToolbox();
            if(!CaptureCheck(Bool(Map(Get(Model.State,"flags")),"generator_wrench_owned"),"physical table interaction picks up the wrench"))yield break;
            World.FocusPointForCapture("generator");OpenItemInteraction("generator");yield return null;
        }
        IEnumerator PhysicalWrenchStroke(bool clockwise)
        {
            var input=PhysicalInput("Wrench rotation input");if(input==null)yield break;var pointer=PhysicalPointer(input);Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position);
            pointer.position=center;Vector2 origin=pointer.position;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            for(int degrees=15;degrees<=45&&input!=null;degrees+=15){pointer.position=origin+Vector2.right*(clockwise?1:-1)*PhysicalEquipmentInput.RotationPixels*degrees/360;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);yield return null;}
            if(input!=null){ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);}yield return null;
        }
        bool PhysicalRadioTune(float target)
        {
            var input=PhysicalInput("House radio physical dial input");if(input==null)return false;var pointer=PhysicalPointer(input);Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position);
            pointer.position=center;if(!input.IsRaycastLocationValid(pointer.position,null))return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            float total=(target-Float(Model.InteractionSnapshot(),"tuning"))*HouseRadioSpindle.DialTravel;int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(total)/20));
            for(int i=1;i<=steps;i++){pointer.position=center+Vector2.right*total/360*PhysicalEquipmentInput.RotationPixels*i/steps;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return Mathf.Abs(Float(Model.InteractionSnapshot(),"tuning")-target)<.003f;
        }
        IEnumerator PhysicalNeighborSignal()
        {
            var input=PhysicalInput("Physical neighbor signal input");if(input==null)yield break;
            foreach(float seconds in new[]{2f,1f,2f}){
                var pointer=PhysicalPointer(input);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                yield return new WaitForSecondsRealtime(seconds);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);yield return new WaitForSecondsRealtime(.25f);
            }
            if(!CaptureCheck(Str(Model.InteractionSnapshot(),"status")=="ready","actual switch holds 2 1 2 seconds"))yield break;FinishItem();yield return null;
        }
        IEnumerator PhysicalRadioTracking()
        {for(int i=0;i<100&&Str(Model.InteractionSnapshot(),"status")!="ready";i++){if(!CaptureCheck(PhysicalRadioTune(Float(Model.InteractionSnapshot(),"frequency")),"pointer tracks the actual radio spindle"))yield break;yield return new WaitForSecondsRealtime(.1f);}}
    }
}

