#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class RoomActivitySmoke
    {
        static void Need(bool value,string reason){if(!value)throw new InvalidOperationException("ROOM_ACTIVITY_FAIL: "+reason);}
        static void Invoke(ShelterView view,string method,params object[] args)
        {var target=typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic);Need(target!=null,"UI method exists: "+method);target.Invoke(view,args);}
        static Transform Modal(ShelterView view)=>((GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view)).transform;
        static Button Choice(Transform root,string text)=>root.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Choice: "+text);
        static string Copy(Transform root)=>string.Join("\n",root.GetComponentsInChildren<Text>(true).Select(t=>t.text));
        static void Click(ShelterView view,string label)
        {var stage=view.GetComponentInChildren<RoomStage>();var target=stage==null?null:stage.ObjectTarget(label);Need(target!=null&&target.Activate!=null,"physical object exists: "+label);target.Click();}
        public static void Run()
        {
            GameObject root=null;bool success=false;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Room activities acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                D.Map(D.Get(view.Model.State,"flags"))["opening_profile"]=true;D.Map(D.Get(view.Model.State,"flags"))["opening_complete"]=true;
                foreach(string key in new[]{"cooking","rest","medicine","rations","supplies","watch"})MechanicGuideSystem.Read(view.Model.State,key);
                view.OpenRoom("kitchen");Click(view,"Печь");var stove=Modal(view);
                Need(Copy(stove).Contains("Готовка")&&Choice(stove,"Выбрать повара")!=null,"stove offers cooking instead of general residents");
                Need(!Copy(stove).Contains("План вылазки"),"stove has no expedition plan");Choice(stove,"Выбрать повара").onClick.Invoke();
                Need(Copy(Modal(view)).Contains("еда")&&!Copy(Modal(view)).Contains("Ремонт генератора"),"cook chooser explains food and shows only cooking");
                view.OpenRoom("infirmary");Click(view,"Кушетка");Need(Copy(Modal(view)).Contains("Кто будет отдыхать?")&&!Copy(Modal(view)).Contains("Общие пайки"),"couch offers rest without unrelated rations");
                view.OpenRoom("bedroom");Click(view,"Кровать");Need(Choice(Modal(view),"Спать 8 часов")!=null&&!Copy(Modal(view)).Contains("Выбрать дежурного"),"bed offers only player's sleep");
                Click(view,"Дежурство");Need(Choice(Modal(view),"Я останусь у двери")!=null&&Choice(Modal(view),"Поручить смену жильцу")!=null,"watch notebook offers player and resident watch");
                view.OpenRoom("storage");Click(view,"Запасы");Need(Copy(Modal(view)).Contains("Припасы")&&Choice(Modal(view),"Подготовить вылазку")!=null,"storage offers inventory and expedition preparation");
                Need(!Copy(Modal(view)).Contains("Полный паёк"),"storage does not serve rations");
                view.OpenRoom("kitchen");view.OpenNpc("vera");Invoke(view,"StopTyping");var questions=Choice(Modal(view),"Вопросы");
                Need(questions!=null&&!questions.interactable,"current question tab is visibly selected and cannot replay dialogue");
                var question=Modal(view).GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name.StartsWith("Conversation question: ",StringComparison.Ordinal));
                Need(question!=null&&question.interactable,"there is a concrete clickable question");string before=D.S(D.Map(D.Get(view.Model.EntitySnapshot("vera"),"current_dialogue")),"text");question.onClick.Invoke();
                Need(D.S(D.Map(D.Get(view.Model.EntitySnapshot("vera"),"current_dialogue")),"text")!=before,"actual question changes Vera's answer");
                Debug.Log("ROOM_ACTIVITY_RUNTIME_OK: physical stove/couch/bed/storage clicks, scoped tasks, selected tab and real Vera answer");success=true;
            }
            catch(Exception ex){Debug.LogException(ex);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
