using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock.EditorTools
{
    public static class TesterBookSmoke
    {
        static int checks;
        static void Need(bool value,string reason){checks++;if(!value)throw new InvalidOperationException("TESTER_BOOK_SMOKE_FAIL: "+reason);}
        static object Call(ShelterView view,string method,params object[] arguments)
            =>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==arguments.Length).Invoke(view,arguments);
        static T Field<T>(ShelterView view,string field)
            =>(T)typeof(ShelterView).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static bool Page(RoomPrayerBook book,bool right)
        {
            // Editor executeMethod has no rendered UI frame/GraphicRaycaster registration.
            // Exercise the actual page target; native QA covers real UI pointer routing.
            (right?book.RightPage:book.LeftPage).Click();
            return true;
        }
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester book isolated smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                view.LaunchTesterScenario("latest","prayer_book");
                Need(view.TesterCurrentPanel=="prayer_book"&&view.RoomOverlayActive,"latest/prayer_book opens actual bedroom reading without playthrough");
                var stage=Field<RoomStage>(view,"roomStage");var modal=Field<GameObject>(view,"modalUI");var book=stage!=null?stage.PrayerBook:null;
                Need(stage!=null&&stage.RoomId=="bedroom"&&book!=null,"reading belongs to the real bedroom RoomStage and its existing physical book");
                Need(view.Model.TimeCycleEnabled&&view.Model.Phase()=="Вечер"&&D.I(view.Model.State,"minute")==1080,"fixture prepares the actual evening story state");
                Need(book.IsOpen&&!book.IsTurning&&book.PageIndex==0&&book.PageCount==3,"editor fixture starts on the first untouched prayer with all three pages");
                Need(book.Book!=null&&book.RightPage!=null&&book.LeftPage!=null&&book.RightPage!=book.LeftPage,"real book and two independent page targets exist");
                Need(modal.GetComponentsInChildren<PrayerBookInput>().Length==1&&!modal.GetComponentsInChildren<RoomObjectInput>().Any(),"reading routes clicks only through PrayerBookInput rather than furniture behind the book");
                Need(book.RightPage.GetComponent<Collider>().enabled&&book.LeftPage.GetComponent<Collider>().enabled&&!book.Book.GetComponent<Collider>().enabled,"held page colliders are active while the closed-book collider is blocked");
                Need(book.RightPage.transform.parent.GetComponentInChildren<TextMesh>().text.Contains("ВЕЧЕРНЯЯ МОЛИТВА"),"actual first prayer is readable on the physical right page");
                foreach(var text in book.GetComponentsInChildren<TextMesh>(true))Need(text.GetComponent<Renderer>().sharedMaterial.shader.name=="AfterTheKnock/Clock Cutout","physical book ink keeps the current depth-tested renderer");
                string profile=Convert.ToString(typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model));
                Need(profile.Contains("editor-smoke-profiles")&&profile.Contains("tester-profile"),"book smoke cannot write into a player's ordinary saves");
                int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;
                Need(Page(book,true)&&book.PageIndex==1&&view.Model.Phase()=="Вечер","actual right-page target advances one prayer without finishing");
                Need(Page(book,false)&&book.PageIndex==0,"actual left-page target returns to the first prayer");
                Need(Page(book,false)&&book.PageIndex==0,"left click at the first prayer cannot go before the beginning");
                for(int page=1;page<book.PageCount;page++)Need(Page(book,true)&&book.PageIndex==page&&book.IsOpen,"each actual page target advances exactly one physical page: "+page);
                Need(D.I(view.Model.State,"minute")==minute&&view.Model.Energy==energy&&view.Model.Phase()=="Вечер","individual pages leave game time and energy intact");
                var callback=typeof(RoomPrayerBook).GetField("complete",BindingFlags.Instance|BindingFlags.NonPublic);Need(callback!=null,"completion callback is available to count actual story commits");
                var original=(Action)callback.GetValue(book);int completions=0;callback.SetValue(book,new Action(()=>{completions++;original?.Invoke();}));
                Need(Page(book,true)&&completions==1&&!book.IsOpen&&view.Model.Phase()=="Ночь","final conscious right-page click invokes the original read_book callback once");
                string finished=Json.Stringify(view.Model.State);for(int click=0;click<3;click++)book.RightPage.Click();
                Need(completions==1&&Json.Stringify(view.Model.State)==finished,"repeated page activation after finishing cannot repeat read_book");
                Debug.Log("TESTER_BOOK_SMOKE_OK: "+checks+" checks; actual latest fixture, physical page targets, previous/next prayer, isolated profile, exactly-once story completion");
                UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
