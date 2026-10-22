using System;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        AlarmClockFace roomAlarmFace;
        public void ConfigureAlarmClock(Action open)
        {
            if(RoomId!="bedroom"||roomAlarmFace!=null)return;
            var source=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Poly Haven / alarm_clock_01");
            if(source==null)throw new InvalidOperationException("Existing bedside alarm clock is missing");
            var prefab=Resources.Load<GameObject>("Environment/AlarmClock/clock");if(prefab==null)throw new InvalidOperationException("Run AlarmClockAssetImport.Build before using the bedroom clock");
            var prop=Instantiate(prefab,source.parent).transform;prop.name="Interactive existing bedside alarm clock";prop.localPosition=source.localPosition;prop.localRotation=Quaternion.identity;prop.localScale=Vector3.one/AlarmClockFace.ReadManifest().scale;
            foreach(var node in prop.GetComponentsInChildren<Transform>(true))node.gameObject.layer=StageLayer;
            source.gameObject.SetActive(false);roomAlarmFace=AlarmClockFace.Install(prop);
            var target=prop.gameObject.AddComponent<RoomObjectTarget>();target.Label="Будильник";target.Activate=open;target.Contour=ObjectContour.Install(prop,.002f);
            var renderers=prop.GetComponentsInChildren<MeshRenderer>().Where(r=>!r.name.StartsWith("Object contour")).ToArray();target.Bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))target.Bounds.Encapsulate(renderer.bounds);
            objectTargets["Будильник"]=target;InvalidatePicking();
        }
        public void SetAlarmClockState(System.Collections.Generic.Dictionary<string,object> state)
        {
            if(roomAlarmFace==null)return;
            var snapshot=AlarmClockSystem.Snapshot(state);roomAlarmFace.Set(D.I(state,"minute"),(float)D.F(snapshot,"setting",.25));
        }
    }
}
