using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator TesterCaptureRoomInspectionCameras()
        {
            foreach(string id in new[]{"medicine_cabinet","alarm_clock","ration_crate"})
            {
                testerCaptureContext="latest/catalog-camera/"+id;
                testerCategory="latest";OpenTesterMenu();yield return null;
                Canvas.ForceUpdateCanvases();
                var catalog=modalUI;
                var button=catalog.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="Choice: "+testerLatestScenarios[id]);
                if(!TesterCaptureCheck(button!=null&&CaptureClick(button.gameObject),"Actual catalog pointer launches "+id))yield break;
                testerCaptureScenarios++;
                yield return null;
                if(!TesterCapturePanel(id))yield break;
                // Explicit Camera.Render() bypasses enabled, so check normal frame rendering first.
                if(!TesterCaptureCheck(World.Eye.enabled&&World.Eye.gameObject.activeInHierarchy,"Normal frame inspection camera is enabled: "+id))yield break;
                TesterCaptureCheck(catalog==null||!catalog.activeInHierarchy,"Catalog is hidden during "+id);
                TesterCaptureCheck(roomUI!=null&&!roomUI.activeSelf&&roomStage!=null&&!roomStage.Eye.enabled,"Room image and camera are hidden during "+id);
                yield return TesterCaptureFrame("latest_catalog_camera_"+id);
                CloseModal();yield return null;
                TesterCaptureCheck(roomUI!=null&&roomUI.activeSelf&&roomStage.Eye.enabled&&!World.Eye.enabled,"Closing inspection restores normal room rendering: "+id);
            }
            testerCaptureCounts["catalog_room_cameras"]=3;
        }
    }
}
