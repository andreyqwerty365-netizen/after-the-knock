#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class MeshyPrayerBookSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("MESHY_PRAYER_BOOK_FAIL: "+message);}
        static Transform Part(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        static void Pick(RoomStage stage,RoomObjectTarget target)
        {
            Physics.SyncTransforms();var center=target.GetComponent<Renderer>().bounds.center;
            Need(Physics.Raycast(new Ray(stage.Eye.transform.position,center-stage.Eye.transform.position),out var hit,3,1<<RoomStage.StageLayer),"camera ray reaches "+target.Label);
            var actual=hit.collider.GetComponentInParent<RoomObjectTarget>();
            if(actual==null)actual=hit.collider.GetComponentInParent<RoomObjectPart>()?.Target;
            Need(actual==target,"actual geometry selects "+target.Label);
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                AudioListener.volume=0;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var source=Resources.Load<GameObject>("Environment/MeshyInteractiveV2/PrayerBook");
                Need(source!=null,"approved Meshy prayer book prefab exists");
                foreach(var name in new[]{"BackCover_Spine","FrontCover_Hinge","PaperBlock","LeftPage","RightPage","TurningLeaf"})Part(source.transform,name);
                root=new GameObject("Meshy prayer book isolated acceptance");
                var surface=new GameObject("Prayer room surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();surface.transform.SetParent(root.transform,false);
                var stage=RoomStage.Create(root.transform,"bedroom",surface);stage.RegisterObject("Кровать");int picked=0;stage.ConfigureManualCycle(()=>picked++,()=>{});
                var book=stage.PrayerBook;
                var native=Part(book.transform,"BackCover_Spine");
                Need(native.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh!=null&&f.sharedMesh.triangles.Length>1500),"native Meshy binding retains detailed geometry");
                foreach(var name in new[]{"BackCover_Spine","FrontCover_Hinge","PaperBlock"})
                {
                    var part=Part(book.transform,name);var mesh=part.GetComponent<MeshFilter>();
                    Need(mesh!=null&&mesh.sharedMesh!=null,"imported native mesh "+name);
                    Need(mesh.sharedMesh==Part(source.transform,name).GetComponent<MeshFilter>().sharedMesh,"runtime uses imported source mesh "+name);
                    Need(part.GetComponent<Renderer>().sharedMaterials.Any(m=>m.mainTexture!=null),"Meshy PBR texture remains on "+name);
                }
                book.Book.Click();Need(picked==1,"closed book activates existing pickup action");
                var home=book.transform.position;int completed=0;int settled=-1;
                stage.OpenPrayerBook(()=>completed++,1,i=>settled=i);
                Need(book.IsOpen&&book.PageIndex==1&&settled==1,"restored second page opens and records settled page");
                Need(book.RightPage.GetComponentInChildren<TextMesh>().text.Contains("О ТЕХ, КТО РЯДОМ"),"right physical page retains its own resumed prayer text");
                Need(Vector3.Distance(book.transform.position,home)>.2f,"book lifts to camera");
                Need(Quaternion.Angle(Part(book.transform,"FrontCover_Hinge").localRotation,Quaternion.Euler(0,0,180))<.1f,"independent native cover rotates open");
                Pick(stage,book.RightPage);Pick(stage,book.LeftPage);
                book.LeftPage.Click();Need(book.PageIndex==0&&completed==0,"left page returns to first prayer");
                foreach(var text in book.GetComponentsInChildren<TextMesh>(true))Need(text.GetComponent<Renderer>().sharedMaterial.shader.name=="AfterTheKnock/Clock Cutout","readable text remains depth tested");
                book.RightPage.Click();Need(completed==1&&book.PageIndex==2&&!book.IsOpen,"right page preserves existing read-to-end completion");
                book.RightPage.Click();Need(completed==1,"completion fires once");
                stage.ClosePrayerBook();Need(Vector3.Distance(book.transform.position,home)<.001f&&book.Book.HoverEnabled,"close restores bed pose and pickup");
                Need(!book.RightPage.GetComponent<Collider>().enabled&&!book.LeftPage.GetComponent<Collider>().enabled,"closed page colliders disabled");
                Need(!Part(book.transform,"TurningLeaf").GetComponentsInChildren<Collider>(true).Any(c=>c.enabled),"turning leaf cannot obstruct page hits");
                Debug.Log("MESHY_PRAYER_BOOK_SMOKE_OK: native textured geometry, pickup, camera lift, cover hinge, physical page rays, resumed page/back/read-to-end and reset; muted");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
