using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool CapturePhysicalObject(string label)
        {
            Canvas.ForceUpdateCanvases();var target=roomStage.ObjectTarget(label);if(target==null)return false;
            var pointer=roomArtwork.GetComponent<RoomObjectInput>();var rect=roomArtwork.rectTransform;
            for(int x=-6;x<=6;x++)for(int y=-6;y<=6;y++)
            {
                var uv=roomStage.Eye.WorldToViewportPoint(target.Bounds.center+new Vector3(target.Bounds.extents.x*x/6f,target.Bounds.extents.y*y/6f,0));if(uv.z<=0)continue;
                var pixel=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector2(Mathf.LerpUnclamped(rect.rect.xMin,rect.rect.xMax,uv.x),Mathf.LerpUnclamped(rect.rect.yMin,rect.rect.yMax,uv.y))));
                if(pointer.Pick(pixel)!=target)continue;
                var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pixel,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                if(hits.Count==0||hits[0].gameObject!=roomArtwork.gameObject)continue;
                ExecuteEvents.Execute(roomArtwork.gameObject,data,ExecuteEvents.pointerMoveHandler);ExecuteEvents.Execute(roomArtwork.gameObject,data,ExecuteEvents.pointerClickHandler);return true;
            }
            Debug.Log("CLARITY_POINTER_FAIL: no visible input surface for "+label);return false;
        }
        IEnumerator CaptureMechanicClarity(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            Model.NewGame();Model.Content["events"]=new List<object>();var flags=Map(Get(Model.State,"flags"));flags["opening_prologue_finished"]=true;flags["opening_complete"]=true;BeginGame();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.5f);
            int before=Int(Model.State,"minute");
            if(!CaptureCheck(CapturePhysicalObject("Печь")&&modalKind=="guide","Clicking stove geometry opens first handbook chapter"))yield break;
            yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"first-interaction-book.png"));
            if(!CaptureCheck(CaptureClick(CaptureButton("Guide continue")?.gameObject),"Handbook continue is an actual readable UI button"))yield break;
            yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(modalKind=="cooking"&&roomStage.Eye.fieldOfView<40&&Int(Model.State,"minute")==before,"Stove focuses on cooking without advancing time"))yield break;
            CaptureBasementFrame(Path.Combine(dir,"stove-focus.png"));CloseModal();yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(CapturePhysicalObject("Печь")&&modalKind=="cooking","Second stove click opens cooking directly"))yield break;CloseModal();
            foreach(var pair in new[]{new[]{"bedroom","Кровать","rest"},new[]{"storage","Запасы","supplies"},new[]{"infirmary","Кушетка","rest"}})
            {
                OpenRoom(pair[0]);yield return new WaitForSecondsRealtime(.35f);if(!CaptureCheck(CapturePhysicalObject(pair[1]),"Visible object pointer: "+pair[0]+"/"+pair[1]))yield break;
                if(modalKind=="guide"){yield return new WaitForSecondsRealtime(.35f);if(!CaptureCheck(CaptureClick(CaptureButton("Guide continue")?.gameObject),"Continue chapter "+pair[2]))yield break;}
                yield return new WaitForSecondsRealtime(.35f);if(!CaptureCheck(modalKind==pair[2],"Activity matches physical object: "+pair[1]))yield break;
                CaptureBasementFrame(Path.Combine(dir,pair[0]+"-activity.png"));CloseModal();
            }
            OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.35f);
            // The dressing mirror can be reached from the alternate authored view.
            if(!CapturePhysicalObject("Зеркало")){roomStage.SwitchView();yield return new WaitForSecondsRealtime(.3f);if(!CaptureCheck(CapturePhysicalObject("Зеркало"),"Mirror geometry is reachable"))yield break;}
            if(!CaptureCheck(modalKind=="guide","Mirror teaches purpose before the first investigation"))yield break;yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"mirror-introduction.png"));
            CloseModal();OpenGlossary();yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"glossary.png"));CloseModal();
            Debug.Log("MECHANIC_CLARITY_RUNTIME_OK: geometry pointer, first/repeated book, camera focus, room activities and mirror teaching");RestoreCapturePreferences();Application.Quit(0);
        }
    }
}
