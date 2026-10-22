using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock.EditorTools
{
    public static class TesterRoomInspectionSmoke
    {
        static int checks;
        static void Need(bool value,string reason){checks++;if(!value)throw new InvalidOperationException("TESTER_ROOM_INSPECTION_SMOKE_FAIL: "+reason);}
        static object Call(ShelterView view,string method)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==0).Invoke(view,null);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester room inspection camera smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                foreach(string id in new[]{"medicine_cabinet","alarm_clock","ration_crate"})
                {
                    view.OpenTesterMenu();
                    var catalog=Field<GameObject>(view,"modalUI");
                    var labels=Field<System.Collections.Generic.Dictionary<string,string>>(view,"testerLatestScenarios");
                    var button=catalog.GetComponentsInChildren<Button>().Single(b=>b.name=="Choice: "+labels[id]);
                    Need(button.interactable,"catalog button is available: "+id);button.onClick.Invoke();
                    Need(view.TesterCurrentPanel==id,"actual catalog callback opens "+id);
                    Need(catalog==null||!catalog.activeInHierarchy,"catalog no longer covers "+id);
                    var room=Field<GameObject>(view,"roomUI");var stage=Field<RoomStage>(view,"roomStage");
                    Need(room!=null&&!room.activeSelf&&stage!=null&&!stage.Eye.enabled,"room image and room camera are hidden during "+id);
                    // Camera.Render() renders even disabled cameras, so never call it before this assertion.
                    Need(view.World.Eye.enabled&&view.World.Eye.gameObject.activeInHierarchy,"normal player frames render the inspection camera: "+id);
                    Call(view,"CloseModal");
                    Need(room.activeSelf&&stage.Eye.enabled&&!view.World.Eye.enabled,"closing inspection restores the room camera: "+id);
                }
                Debug.Log("TESTER_ROOM_INSPECTION_SMOKE_OK: "+checks+" checks");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}

