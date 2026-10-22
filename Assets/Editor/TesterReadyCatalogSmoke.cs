using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock.EditorTools
{
    public static class TesterReadyCatalogSmoke
    {
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Ready tester catalog acceptance");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();
                typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                string missing="";
                foreach(string id in new[]{"fuel_transfer","ration_crate","alarm_clock","medicine_cabinet"})
                {
                    view.LaunchTesterScenario("latest",id);
                    if(view.TesterCurrentPanel!=id){missing+=id+" ";Debug.Log("TESTER_READY_CATALOG_MISSING: "+id+" opened "+view.TesterCurrentPanel);}
                }
                if(missing.Length>0)throw new InvalidOperationException("TESTER_READY_CATALOG_FAIL: "+missing);
                Debug.Log("TESTER_READY_CATALOG_OK: 4 actual direct panels");UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
