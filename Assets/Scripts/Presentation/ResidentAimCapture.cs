using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureResidentAim(string directory)
        {
            var steps=CaptureResidentAimSteps(directory);
            while(true)
            {
                bool more=false;object current=null;Exception failure=null;
                try{more=steps.MoveNext();if(more)current=steps.Current;}catch(Exception e){failure=e;}
                if(failure!=null){Debug.LogError("RESIDENT_AIM_PLAYER_FAIL: "+failure);Application.Quit(1);yield break;}
                if(!more)yield break;yield return current;
            }
        }
        IEnumerator CaptureResidentAimSteps(string directory)
        {
            Directory.CreateDirectory(directory);BeginGame();OpenRoom("bedroom");
            yield return new WaitForSecondsRealtime(.35f);
            var pointer=GetComponentsInChildren<RoomObjectInput>().Single();var stage=pointer.Stage;
            Debug.Log("RESIDENT_AIM_FIXTURE: residents="+string.Join(",",stage.GetComponentsInChildren<RoomResident>().Select(r=>r.Id))+" ui="+string.Join(",",GetComponentsInChildren<ResidentRoomHover>().Select(r=>r.residentId)));
            var notebook=stage.ObjectTarget("Дежурство");var resident=stage.GetComponentsInChildren<RoomResident>().First(r=>r.Id=="vera");
            var residentUI=GetComponentsInChildren<ResidentRoomHover>().First(r=>r.stage==stage&&r.residentId==resident.Id);
            var button=residentUI.GetComponent<Button>();var originalClick=button.onClick;var originalAction=notebook.Activate;
            int objectClicks=0,dialogueClicks=0,views=0,edgePixels=0,referenceHits=0,itemSamples=0,personSamples=0,uiSkipped=0;string firstUI="";bool failed=false;
            var probes=new Dictionary<Collider,MeshRenderer>();
            notebook.Activate=()=>objectClicks++;button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(()=>dialogueClicks++);
            try
            {
                foreach(var renderer in stage.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!renderer.enabled||renderer.gameObject.layer!=RoomStage.StageLayer||renderer.name.StartsWith("Object contour"))continue;var mesh=renderer.GetComponent<MeshFilter>();if(mesh==null||mesh.sharedMesh==null)continue;
                    var probe=new GameObject("Resident QA reference"){layer=2};probe.transform.SetParent(renderer.transform,false);
                    var collider=probe.AddComponent<MeshCollider>();if(renderer.GetComponentInParent<RoomResident>()!=null)collider.cookingOptions=MeshColliderCookingOptions.None;collider.sharedMesh=mesh.sharedMesh;probes[collider]=renderer;
                }
                for(int view=0;view<2;view++)
                {
                    if(view>0)stage.SwitchView();yield return null;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();views++;
                    foreach(var bounds in new[]{notebook.Bounds,resident.GetComponentsInChildren<MeshRenderer>().First(r=>r.enabled&&!r.name.StartsWith("Object contour")).bounds})
                    {
                        Vector2 min=Vector2.one,max=Vector2.zero;
                        for(int c=0;c<8;c++){var p=stage.Eye.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1)));min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
                        min=Vector2.Max(min,Vector2.zero);max=Vector2.Min(max,Vector2.one);
                        for(int y=0;y<23;y++)for(int x=0;x<23;x++)
                        {
                            var uv=new Vector2(Mathf.Lerp(min.x,max.x,(x+.5f)/23),Mathf.Lerp(min.y,max.y,(y+.5f)/23));var ray=stage.Eye.ViewportPointToRay(uv);
                            var rect=pointer.GetComponent<RectTransform>();var pixel=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0)));
                            if(!stage.PointerRay(pixel,null,out ray))continue;
                            if(!Physics.Raycast(ray,out var reference,stage.Eye.farClipPlane,1<<2,QueryTriggerInteraction.Ignore)||!probes.TryGetValue(reference.collider,out var visible))continue;
                            referenceHits++;
                            bool item=visible.GetComponentInParent<RoomObjectTarget>()==notebook,person=visible.GetComponentInParent<RoomResident>()==resident;
                            if(item)itemSamples++;if(person)personSamples++;
                            if(!item&&!person)continue;
                            var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pixel,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                            if(hits.Count==0||hits[0].gameObject!=pointer.gameObject&&hits[0].gameObject!=residentUI.gameObject){uiSkipped++;if(firstUI.Length==0)firstUI=hits.Count==0?"no UI hits":"top="+hits[0].gameObject.name;continue;} // Authored reading panels occupy their own UI region.
                            if(pointer.Pick(pixel)!=(item?notebook:null)||stage.CanInteract(resident.Id,pixel)!=person||hits[0].gameObject!=(item?pointer.gameObject:residentUI.gameObject))
                            {
                                bool edge=false;
                                foreach(var offset in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
                                    if(stage.PointerRay(pixel+offset*.5f,null,out var adjacent)&&Physics.Raycast(adjacent,out var neighbor,stage.Eye.farClipPlane,1<<2,QueryTriggerInteraction.Ignore)&&probes.TryGetValue(neighbor.collider,out var neighborRenderer)&&(neighborRenderer.GetComponentInParent<RoomResident>()==resident)!=person){edge=true;break;}
                                if(edge){edgePixels++;continue;}
                                Debug.LogError("RESIDENT_AIM_PLAYER_FAIL: visible="+visible.name+" item="+item+" UI="+hits[0].gameObject.name+" pixel="+pixel);failed=true;break;
                            }
                            int before=item?objectClicks:dialogueClicks;ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
                            if((item?objectClicks:dialogueClicks)!=before+1){Debug.LogError("RESIDENT_AIM_PLAYER_FAIL: real pointer click was intercepted");failed=true;break;}
                        }
                        if(failed)break;
                    }
                    CaptureBasementFrame(Path.Combine(directory,"bedroom-view-"+view+".png"));if(failed)break;
                }
            }
            finally
            {
                notebook.Activate=originalAction;button.onClick=originalClick;foreach(var probe in probes.Keys)if(probe!=null)Destroy(probe.gameObject);
            }
            if(failed||objectClicks<20||dialogueClicks<20){Debug.LogError("RESIDENT_AIM_PLAYER_FAIL: objectClicks="+objectClicks+" dialogueClicks="+dialogueClicks+" probes="+probes.Count+" references="+referenceHits+" items="+itemSamples+" people="+personSamples+" uiSkipped="+uiSkipped+" "+firstUI);Application.Quit(1);yield break;}
            File.WriteAllText(Path.Combine(directory,"result.json"),"{\"ok\":true,\"objectClicks\":"+objectClicks+",\"dialogueClicks\":"+dialogueClicks+",\"views\":"+views+",\"isolatedProfile\":true}");
            Debug.Log("RESIDENT_AIM_PLAYER_OK: visible notebook clicks="+objectClicks+", opaque character dialogue clicks="+dialogueClicks+", views="+views+", mixed silhouette edge pixels="+edgePixels);Application.Quit(0);
        }
    }
}
