using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        readonly Dictionary<string,RoomObjectTarget> objectTargets=new Dictionary<string,RoomObjectTarget>();
        Vector3 roomEyePosition;Quaternion roomEyeRotation;float roomEyeFov;bool focused;Coroutine focusMotion;
        static string ObjectPrefix(string label)
        {
            if(label=="Поручения")return "House duty board / pinned sheet";
            switch(label){case "Печь":return "Enamel cooker";case "Пайки":return "Kitchen carved dining table";case "Кровать":case "Кушетка":return "Soft mattress";case "Зеркало":return "One dressing mirror";case "Лекарства":return "Infirmary glass medicine";case "Записи":return "binder notebook";case "Запасы":return "Pantry wood shelf";case "Следы":return "Storage dropped notebook";case "Канистры":return "Horizontal oil cask";case "Инструменты":return "Pantry hand tools";case "Дежурство":return "Bedside shift notebook";default:return "";}
        }
        void RegisterPhysicalObject(string label,Vector3 localPoint)
        {
            Vector3 point=transform.TransformPoint(localPoint);string prefix=ObjectPrefix(label);Renderer best=null;float nearest=float.MaxValue;
            foreach(var r in GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled||r.name.StartsWith("Object contour")||r.gameObject.layer!=StageLayer)continue;
                string name=r.name.Replace('_',' ');
                if(prefix.Length>0&&!name.StartsWith(prefix,StringComparison.Ordinal))continue;
                if(prefix.Length==0&&(name.IndexOf("wall",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("floor",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("ceiling",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("cornice",StringComparison.OrdinalIgnoreCase)>=0||r.bounds.size.sqrMagnitude>12))continue;
                float distance=(r.bounds.ClosestPoint(point)-point).sqrMagnitude;if(distance<nearest){nearest=distance;best=r;}
            }
            if(best==null)return;
            // Attach input only to the visible mesh; room artwork handles pointer picking.
            var target=best.GetComponent<RoomObjectTarget>()??best.gameObject.AddComponent<RoomObjectTarget>();target.Label=label;target.Bounds=best.bounds;target.Contour=ObjectContour.Install(best.transform);objectTargets[label]=target;
            if(best.GetComponent<Collider>()==null){var collider=best.gameObject.AddComponent<BoxCollider>();var mesh=best.GetComponent<MeshFilter>();if(mesh!=null&&mesh.sharedMesh!=null){collider.center=mesh.sharedMesh.bounds.center;collider.size=mesh.sharedMesh.bounds.size;}}else best.GetComponent<Collider>().enabled=true;
            if(prefix.Length>0&&label!="Кровать"&&label!="Кушетка")
                foreach(var renderer in GetComponentsInChildren<MeshRenderer>())
                {
                    if(renderer==best||!renderer.enabled||renderer.gameObject.layer!=StageLayer||renderer.name.StartsWith("Object contour"))continue;
                    if(!renderer.name.Replace('_',' ').StartsWith(prefix,StringComparison.Ordinal)&&!renderer.transform.IsChildOf(best.transform))continue;
                    var part=renderer.GetComponent<RoomObjectPart>();if(part==null)part=renderer.gameObject.AddComponent<RoomObjectPart>();part.Target=target;
                    target.Parts.Add(ObjectContour.Install(renderer.transform));target.Bounds.Encapsulate(renderer.bounds);
                }
            if(label=="Пайки")
            {
                // Tableware may intercept the pointer before it reaches the tabletop.
                // Every prop resting on that surface belongs to the table interaction.
                var area=best.bounds;
                foreach(var r in GetComponentsInChildren<MeshRenderer>())
                {
                    if(r==best||!r.enabled||r.name.StartsWith("Object contour")||r.gameObject.layer!=StageLayer||r.GetComponent<RoomObjectTarget>()!=null)continue;
                    var p=r.bounds.center;
                    if(p.x<area.min.x||p.x>area.max.x||p.z<area.min.z||p.z>area.max.z||r.bounds.min.y<area.max.y-.025f||r.bounds.max.y>area.max.y+.65f)continue;
                    var part=r.GetComponent<RoomObjectPart>()??r.gameObject.AddComponent<RoomObjectPart>();part.Target=target;
                    if(r.GetComponent<Collider>()==null){var mesh=r.GetComponent<MeshFilter>();if(mesh!=null&&mesh.sharedMesh!=null){var box=r.gameObject.AddComponent<BoxCollider>();box.center=mesh.sharedMesh.bounds.center;box.size=mesh.sharedMesh.bounds.size;}}
                }
            }
            if(label=="Кровать"||label=="Кушетка")
            {
                var mattresses=new List<MeshRenderer>();foreach(var renderer in GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.name.StartsWith("Soft mattress"))mattresses.Add(renderer);
                foreach(var r in GetComponentsInChildren<MeshRenderer>())
                {
                    string name=r.name;if(!r.enabled||r.gameObject.layer!=StageLayer||r==best||name.StartsWith("Object contour"))continue;
                    bool bedPart=name.StartsWith("Bed ")||name.StartsWith("Bedpost")||name.StartsWith("Rumpled blanket")||name.StartsWith("Linen pillow")||name.StartsWith("Soft mattress")||name.IndexOf("headboard",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("footboard",StringComparison.OrdinalIgnoreCase)>=0;
                    if(!bedPart)continue;
                    MeshRenderer closest=null;float distance=float.MaxValue;
                    foreach(var mattress in mattresses){var offset=r.bounds.center-mattress.bounds.center;offset.y=0;float candidate=offset.sqrMagnitude;if(candidate<distance){distance=candidate;closest=mattress;}}
                    if(closest!=best)continue;
                    var part=r.gameObject.AddComponent<RoomObjectPart>();part.Target=target;target.Parts.Add(ObjectContour.Install(r.transform));target.Bounds.Encapsulate(r.bounds);
                    if(r.GetComponent<Collider>()==null){var mesh=r.GetComponent<MeshFilter>();if(mesh!=null&&mesh.sharedMesh!=null){var box=r.gameObject.AddComponent<BoxCollider>();box.center=mesh.sharedMesh.bounds.center;box.size=mesh.sharedMesh.bounds.size;}}
                }
            }
        }
        public void BindObject(string label,Action action){if(objectTargets.TryGetValue(label,out var target))target.Activate=action;}
        public RoomObjectTarget ObjectTarget(string label){return objectTargets.TryGetValue(label,out var target)?target:null;}
        public void RegisterHousekeeping(Action action)
        {
            // The wet floor itself is the work location. No cleanup action belongs on the bed.
            if(dampTrace==null)return;
            var target=dampTrace.GetComponent<RoomObjectTarget>()??dampTrace.AddComponent<RoomObjectTarget>();target.Label="Уборка";target.Bounds=dampTrace.GetComponent<Renderer>().bounds;target.Activate=action;target.Contour=ObjectContour.Install(dampTrace.transform);objectTargets[target.Label]=target;
            if(dampTrace.GetComponent<Collider>()==null)dampTrace.AddComponent<BoxCollider>();
        }
        public void FocusObject(string label)
        {
            if(!objectTargets.TryGetValue(label,out var target))return;
            if(!focused){roomEyePosition=Eye.transform.localPosition;roomEyeRotation=Eye.transform.localRotation;roomEyeFov=Eye.fieldOfView;focused=true;}
            if(focusMotion!=null)StopCoroutine(focusMotion);
            if(label=="Печь")
            {
                // The generic orbit may go behind cupboards or below the countertop.
                // Cooking has one authored, upright view from the free room aisle.
                target.SetHover(false);Vector3 aim=target.Bounds.center;aim.y=target.Bounds.max.y-.20f;
                Vector3 cameraPosition=aim+transform.TransformDirection(new Vector3(.9f,.75f,1.2f));
                // Camera right differs from the room's world X axis. Frame the cooker
                // on the free left side, ahead of the resident's position at the stove.
                Vector3 rightSide=Quaternion.LookRotation(aim-cameraPosition,Vector3.up)*Vector3.right;
                Quaternion cameraRotation=Quaternion.LookRotation(aim+rightSide*.60f-Vector3.up*.20f-cameraPosition,Vector3.up);
                if(Application.isPlaying)focusMotion=StartCoroutine(TesterPresentationPause.Run(this,FocusTravel(cameraPosition,cameraRotation,54)));else{Eye.transform.position=cameraPosition;Eye.transform.rotation=cameraRotation;Eye.fieldOfView=54;}
                return;
            }
            target.SetHover(false);Vector3 center=target.Bounds.center;Vector3 direction=(Eye.transform.position-center).normalized;direction.y=Mathf.Clamp(direction.y,.08f,.3f);direction.Normalize();float distance=Mathf.Clamp(target.Bounds.size.magnitude*1.35f,2.2f,3.4f);
            Vector3 position=center+direction*distance;Physics.SyncTransforms();
            foreach(float angle in new[]{0f,30f,-30f,60f,-60f,90f,-90f,120f,-120f,150f,-150f})
            {
                var candidate=center+Quaternion.Euler(0,angle,0)*direction*distance;var ray=new Ray(candidate,(center-candidate).normalized);
                if(Physics.Raycast(ray,out var hit,distance+.1f,1<<StageLayer,QueryTriggerInteraction.Ignore))
                {var part=hit.collider.GetComponentInParent<RoomObjectPart>();if(hit.collider.GetComponentInParent<RoomObjectTarget>()!=target&&(part==null||part.Target!=target))continue;}
                position=candidate;break;
            }
            Vector3 right=Vector3.Cross(Vector3.up,(center-position).normalized);Quaternion rotation=Quaternion.LookRotation(center+right*distance*.18f-position);
            if(Application.isPlaying)focusMotion=StartCoroutine(TesterPresentationPause.Run(this,FocusTravel(position,rotation)));else{Eye.transform.position=position;Eye.transform.rotation=rotation;Eye.fieldOfView=38;}
        }
        IEnumerator FocusTravel(Vector3 position,Quaternion rotation,float targetFov=38)
        {
            Vector3 from=Eye.transform.position;Quaternion turn=Eye.transform.rotation;float fov=Eye.fieldOfView,t=0;
            while(t<.3f){t+=Time.unscaledDeltaTime;float p=Mathf.SmoothStep(0,1,t/.3f);Eye.transform.position=Vector3.Lerp(from,position,p);Eye.transform.rotation=Quaternion.Slerp(turn,rotation,p);Eye.fieldOfView=Mathf.Lerp(fov,targetFov,p);yield return null;}focusMotion=null;
        }
        public void RestoreObjectFocus(){if(!focused)return;if(focusMotion!=null){StopCoroutine(focusMotion);focusMotion=null;}Eye.transform.localPosition=roomEyePosition;Eye.transform.localRotation=roomEyeRotation;Eye.fieldOfView=roomEyeFov;focused=false;}
    }
}
