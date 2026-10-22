#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class PrayerBookSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("PRAYER_BOOK_FAIL: "+message);}
        static string Text(RoomObjectTarget page){return page.GetComponentInChildren<TextMesh>().text;}
        static void Pick(RoomStage stage,RoomObjectTarget page)
        {
            Physics.SyncTransforms();var center=page.GetComponent<Renderer>().bounds.center;
            Need(Physics.Raycast(new Ray(stage.Eye.transform.position,center-stage.Eye.transform.position),out var hit,3,1<<RoomStage.StageLayer),"Visible page receives a ray");
            Need(hit.collider.GetComponentInParent<RoomObjectTarget>()==page,"Ray selects visible "+page.Label);
            Need(Vector3.Distance(page.Bounds.center,center)<.001f,"Page target bounds follow the held book");
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Prayer book isolated acceptance");
                var surface=new GameObject("Prayer book room surface",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();surface.transform.SetParent(root.transform,false);
                var stage=RoomStage.Create(root.transform,"bedroom",surface);stage.RegisterObject("Кровать");stage.ConfigureManualCycle(()=>{},()=>{});
                var book=stage.GetComponentInChildren<RoomPrayerBook>();int completed=0;stage.OpenPrayerBook(()=>completed++);
                foreach(var text in book.GetComponentsInChildren<TextMesh>(true))
                {
                    var ink=text.GetComponent<Renderer>().sharedMaterial;
                    Need(ink.shader.name=="AfterTheKnock/Clock Cutout"&&ink.renderQueue<=2500,"Prayer ink must respect opaque leaf depth instead of showing through paper");
                    Need(ink.mainTexture==text.font.material.mainTexture,"Depth-tested prayer ink uses the current font atlas");
                }
                Need(Text(book.RightPage).Contains("ВЕЧЕРНЯЯ МОЛИТВА"),"Opening displays first prayer");
                Pick(stage,book.RightPage);Pick(stage,book.LeftPage);
                var input=surface.gameObject.AddComponent<PrayerBookInput>();input.Stage=stage;surface.rectTransform.sizeDelta=new Vector2(640,400);
                var uv=stage.Eye.WorldToViewportPoint(book.RightPage.GetComponent<Renderer>().bounds.center);var rect=surface.rectTransform;
                var pointer=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0)));
                Need(input.Pick(pointer)==book.RightPage,"Dedicated book input selects actual page geometry");
                Need(input.Pick(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector3(rect.rect.xMin+1,rect.rect.yMin+1,0))))==null,"Book input cannot select room furniture behind the pages");
                book.LeftPage.Click();Need(completed==0&&Text(book.RightPage).Contains("ВЕЧЕРНЯЯ МОЛИТВА"),"Back at first page is harmless");
                book.RightPage.Click();
                Need(completed==1&&!book.IsOpen&&book.PageIndex==book.PageCount-1,"One right-page click automatically turns all remaining prayers and completes reading");
                book.RightPage.Click();book.RightPage.Click();book.RightPage.Click();book.LeftPage.Click();
                Need(completed==1,"Completion callback fires exactly once after the automatic reading sequence");
                stage.OpenPrayerBook(()=>completed++);stage.ClosePrayerBook();book.RightPage.Click();
                Need(completed==1,"Closing book does not complete reading");
                Need(book.Book.HoverEnabled&&!book.RightPage.GetComponent<Collider>().enabled&&!book.LeftPage.GetComponent<Collider>().enabled,"Closed book restores pickup and removes page hit targets");
                Need(!book.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("Turning prayer leaf")).SelectMany(t=>t.GetComponentsInChildren<Collider>(true)).Any(c=>c.enabled),"Moving leaf does not obstruct the stationary page targets");
                Debug.Log("PRAYER_BOOK_SMOKE_OK: one right-page click turns remaining prayers and completes exactly once, physical targets, close/reset; no profile writes");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
