using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        readonly List<object> auditFrameMeasurements=new List<object>();
        IEnumerator AuditFrames(string scene)
        {
            for(int i=0;i<45;i++)yield return null;
            var samples=new List<double>();
            for(int i=0;i<180;i++)
            {
                // Hidden Windows players skip swapchain rendering. Do real GPU work
                // before sampling, and label this mode instead of reporting idle FPS.
                if(menuBackdrop!=null&&menuBackdrop.Eye.enabled)menuBackdrop.Eye.Render();ModernizationRenderTimed();
                yield return null;samples.Add(Time.unscaledDeltaTime*1000d);
            }
            samples.Sort();double median=samples[samples.Count/2],p95=samples[(int)(samples.Count*.95)];
            auditFrameMeasurements.Add(new Dictionary<string,object>{{"scene",scene},{"samples",samples.Count},{"frame_interval_ms_p50",median},{"frame_interval_ms_p95",p95},{"mode","offscreen_render_update_readback"},{"swapchain_fps_verified",false}});
            Debug.Log("AUDIT_FRAME_TIMING: "+scene+" p50="+median.ToString("F2")+"ms p95="+p95.ToString("F2")+"ms mode=offscreen");
        }
        bool AuditHotspotsFit()
        {
            Canvas.ForceUpdateCanvases();
            if(!CaptureCheck(!roomUI.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Hotspot: ")),"floating room labels remain removed"))return false;
            foreach(var rect in roomUI.GetComponentsInChildren<Button>().Where(b=>b.name=="Other room angle button"||b.name=="Guide reopen").Select(b=>b.GetComponent<RectTransform>()))
            {
                var corners=new Vector3[4];rect.GetWorldCorners(corners);
                if(!CaptureCheck(corners.All(c=>c.x>=0&&c.x<=Screen.width&&c.y>=0&&c.y<=Screen.height),"room action is inside screen: "+currentRoomId+" / "+rect.name))return false;
            }
            return true;
        }
        IEnumerator CaptureAuditFixes(string dir)
        {
            Directory.CreateDirectory(dir);GamePreferences.ResetImage();GamePreferences.ResetControls();GamePreferences.Set("sound_subtitles",1);GamePreferences.Set("image_shake",0);
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            ReturnToMenu();var menuPosition=menuBackdrop.Eye.transform.localPosition;var menuRotation=menuBackdrop.Eye.transform.localRotation;
            yield return new WaitForSecondsRealtime(.35f);
            if(!CaptureCheck(Vector3.Distance(menuPosition,menuBackdrop.Eye.transform.localPosition)<.00001f&&Quaternion.Angle(menuRotation,menuBackdrop.Eye.transform.localRotation)<.00001f,"zero shake stops automatic menu camera motion"))yield break;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;yield return AuditFrames("main_menu");
            BeginGame();Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=new Dictionary<string,object>{{"enabled",false}};
            World.PlacePlayer(new Vector3(0,.06f,-4),0);World.MovePlayer(Vector2.up,.2f);
            if(!CaptureCheck(Mathf.Abs(World.Eye.transform.localPosition.y-1.64f)<.00001f,"zero shake stops walking bob"))yield break;
            RenderExterior("window");yield return new WaitForSecondsRealtime(.35f);
            if(!CaptureCheck(exteriorScene.MotionAmount==0,"zero shake stops window artwork drift"))yield break;
            ReturnToCorridor();Model.State["visitor"]="lev";RenderExterior("door");yield return new WaitForSecondsRealtime(.35f);
            var lens=exteriorScene.Artwork.GetComponent<PeepholeLens>();
            if(!CaptureCheck(lens!=null&&lens.MotionAmount==0,"zero shake stops peephole motion"))yield break;
            ReturnToCorridor();Model.NewGame();yield return AuditFrames("corridor");
            var effect=World.Eye.GetComponent<HorrorCameraEffect>();World.Eye.Render();
            if(!CaptureCheck(effect.LastBlitCount==4&&effect.TemporaryBufferCount==2,"sharp default uses four optical passes and two temporary buffers"))yield break;
            GamePreferences.Set("camera_grade",0);World.Eye.Render();
            if(!CaptureCheck(effect.LastBlitCount==1&&effect.TemporaryBufferCount==0,"disabled blur and grade avoid auxiliary passes"))yield break;
            GamePreferences.Set("camera_blur",.4f);GamePreferences.Set("camera_grade",.45f);World.Eye.Render();
            if(!CaptureCheck(effect.LastBlitCount==7&&effect.TemporaryBufferCount==3,"enabled blur and bloom retain their complete passes"))yield break;
            GamePreferences.ResetImage();GamePreferences.Set("image_shake",0);
            foreach(var resolution in new[]{new Vector2Int(1920,1080),new Vector2Int(1024,768)})
            {
                Screen.SetResolution(resolution.x,resolution.y,FullScreenMode.Windowed);GamePreferences.Set("text_scale",resolution.x==1024?1.4f:1);yield return new WaitForSecondsRealtime(.4f);
                foreach(string room in new[]{"kitchen","bedroom","infirmary","storage"})
                {
                    OpenRoom(room);yield return new WaitForSecondsRealtime(.4f);
                    if(!CaptureCheck(!World.Eye.enabled,"hidden corridor camera stops in "+room)||!AuditHotspotsFit())yield break;
                    foreach(var action in roomUI.GetComponentsInChildren<Button>().Where(b=>b.name=="Other room angle button"||b.name=="Guide reopen"))
                    {
                        var corners=new Vector3[4];action.GetComponent<RectTransform>().GetWorldCorners(corners);
                        if(!CaptureCheck(corners.All(c=>c.x>=0&&c.x<=Screen.width&&c.y>=0&&c.y<=Screen.height),"room action remains visible: "+room+" / "+action.name))yield break;
                    }
                    SoundSubtitle("[Слышен звук в комнате.]");if(!CaptureCheck(soundCaption.gameObject.activeInHierarchy,"room sound captions are visible"))yield break;
                    roomStage.SwitchView();yield return null;if(!AuditHotspotsFit())yield break;
                    CaptureBasementFrame(Path.Combine(dir,room+"-"+resolution.x+".png"));
                    if(room=="bedroom"&&resolution.x==1920)yield return AuditFrames("bedroom");
                    ReturnToCorridor();if(!CaptureCheck(World.Eye.enabled,"return resumes the corridor camera"))yield break;
                }
            }
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);GamePreferences.Set("text_scale",1);yield return new WaitForSecondsRealtime(.4f);
            OpenRoom("infirmary");OpenRoomChecks("infirmary","infirmary");yield return null;
            if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Проверить перевязочный стол")?.gameObject),"infirmary inspection reachable through actual room control"))yield break;
            ItemInput("hold",Payload("seconds",2d));ItemInput("hold",Payload("seconds",2d));int before=AfterTheKnock.C.Now(Model.State);FinishItem();
            if(!CaptureCheck(AfterTheKnock.C.Now(Model.State)==before+8&&List(Get(Model.State,"journal")).Select(Map).Any(e=>Str(e,"id").StartsWith("evidence_infirmary_")),"infirmary inspection records its own clue exactly once"))yield break;
            ReturnToCorridor();SelectObject("map");yield return null;
            if(!CaptureCheck(modalBody.parent.GetComponent<Image>().color.a>.9f,"map text has its own opaque reading surface"))yield break;
            SoundSubtitle("[Слышен звук за картой.]");yield return null;
            if(!CaptureCheck(soundCaption.gameObject.activeInHierarchy&&soundCaptionRoot.GetSiblingIndex()==canvasRoot.childCount-1,"sound captions render above the map modal"))yield break;
            CaptureBasementFrame(Path.Combine(dir,"map-readable.png"));ReturnToCorridor();
            var hallMirror=World.GetComponentInChildren<PlanarRoomMirror>();World.FocusPointForCapture("generator");
            int reflectionCount=hallMirror.RenderCount;yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(hallMirror.RenderCount==reflectionCount,"offscreen hallway reflection does not render"))yield break;
            yield return AuditFrames("basement");
            var report=new Dictionary<string,object>{{"scope","Standalone frame intervals on this computer. Hidden Windows players skip presentation: that mode explicitly renders the real scene/UI cameras, includes Update, temporary target setup and GPU readback, and reports offscreen timings. These measurements do not certify swapchain FPS, multiple devices or long sessions."},{"stable_60_fps_verified",false},{"date_utc",DateTime.UtcNow.ToString("o")},{"gpu",SystemInfo.graphicsDeviceName},{"cpu",SystemInfo.processorType},{"memory_mb",SystemInfo.systemMemorySize},{"resolution",Screen.width+"x"+Screen.height},{"vsync",0},{"frame_cap",-1},{"scenes",auditFrameMeasurements}};
            File.WriteAllText(Path.Combine(dir,"performance-frame-timings.json"),Json.Stringify(report));RestoreCapturePreferences();Debug.Log("AUDIT_FIXES_PLAYER_OK: motion preferences, visible subtitles, room actions at two resolutions, actual infirmary UI, map contrast, camera/optics/mirror costs, scoped frame timings");Application.Quit(0);
        }
    }
}
