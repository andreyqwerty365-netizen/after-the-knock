#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class AuditRegressionSmoke
    {
        static int checks,failures;
        static void Need(bool condition,string text)
        {checks++;if(!condition){failures++;Debug.LogError("AUDIT_REGRESSION_FAIL: "+text);}}
        static object Call(object target,string name,params object[] args)
        {
            var method=target.GetType().GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length);
            return method.Invoke(target,args);
        }
        public static void Run()
        {
            checks=failures=0;var preferences=GamePreferences.Capture();GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                GamePreferences.ResetImage();GamePreferences.ResetControls();GamePreferences.Set("sound_subtitles",1);
                root=new GameObject("Audit regression presentation");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime","audit-fixes","editor-profile",Guid.NewGuid().ToString("N")));
                model.NewGame();model.Content["events"]=new List<object>();
                typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});view.BeginGame();
                D.Map(D.Get(model.State,"resources"))["fuel"]=.6d;D.Map(D.Get(model.State,"resources"))["materials"]=1.6d;
                string supply=(string)Call(view,"SupplySentence");
                Need(supply.Contains("0.6")&&supply.Contains("1.6"),"fractional supplies remain visible and are not rounded to whole units");
                D.Map(D.Get(model.State,"resources"))["fuel"]=.999d;D.Map(D.Get(model.State,"resources"))["materials"]=1.999d;
                supply=(string)Call(view,"SupplySentence");Need(supply.Contains("Топливо: 0.99")&&supply.Contains("Материалы: 1.99"),"stock display never rounds a shortage up to an affordable whole unit");
                foreach(string roomId in new[]{"kitchen","bedroom","infirmary","storage"})
                {
                    view.OpenRoom(roomId);Canvas.ForceUpdateCanvases();
                    Need(!root.GetComponentsInChildren<RectTransform>().Any(r=>r.name=="Room actions"||r.name=="Room lower shade"),"room leaves the bottom view unobstructed: "+roomId);
                    Need(!view.World.Eye.enabled,"corridor camera suspended while viewing "+roomId);
                    Call(view,"SoundSubtitle","[Аудит: слышен звук в комнате.]");
                    var caption=root.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Sound subtitles");
                    Need(caption.gameObject.activeInHierarchy&&caption.text.Contains("Аудит"),"sound captions visible in "+roomId);
                    var stage=root.GetComponentsInChildren<RoomStage>().Single();
                    for(int i=0;i<2;i++)
                    {
                        if(i>0)stage.SwitchView();Canvas.ForceUpdateCanvases();
                        Need(!root.GetComponentsInChildren<Button>().Any(r=>r.name.StartsWith("Hotspot: ")),"room uses physical meshes rather than floating labels: "+roomId+" / view "+i);
                        Need(stage.GetComponentsInChildren<RoomObjectTarget>().Count(t=>t.Activate!=null)>=(roomId=="kitchen"?2:3),"physical actions survive angle switching: "+roomId);
                    }
                    view.ReturnToCorridor();Need(view.World.Eye.enabled,"corridor camera resumes after "+roomId);
                }
                var scaler=root.GetComponentInChildren<CanvasScaler>();var scaleMode=scaler.uiScaleMode;float oldScale=scaler.scaleFactor;
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=Screen.width/1000f;scaler.enabled=false;scaler.enabled=true;
                GamePreferences.Set("text_scale",1.4f);view.OpenRoom("bedroom");Canvas.ForceUpdateCanvases();
                foreach(var action in root.GetComponentsInChildren<Button>().Where(b=>b.name=="Other room angle button"||b.name=="Guide reopen"))
                {
                    var corners=new Vector3[4];action.GetComponent<RectTransform>().GetWorldCorners(corners);
                    Need(corners.All(c=>c.x>=0&&c.x<=Screen.width&&c.y>=0&&c.y<=Screen.height),"narrow canvas keeps enlarged room actions on screen: "+action.name);
                }
                Need(!root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Шесть кроватей")),"enlarged room does not restore a permanent bottom description");
                var guide=root.GetComponentsInChildren<Button>().Single(b=>b.name=="Guide reopen").GetComponent<RectTransform>();var angle=root.GetComponentsInChildren<Button>().Single(b=>b.name=="Other room angle button").GetComponent<RectTransform>();
                var guideCorners=new Vector3[4];var angleCorners=new Vector3[4];guide.GetWorldCorners(guideCorners);angle.GetWorldCorners(angleCorners);Need(angleCorners[2].x<=guideCorners[0].x,"view switch remains beside the saved guide at enlarged text scale");
                view.ReturnToCorridor();GamePreferences.Set("text_scale",1);scaler.uiScaleMode=scaleMode;scaler.scaleFactor=oldScale;scaler.enabled=false;scaler.enabled=true;
                var copies=D.Map(D.Get(model.State,"entities"));
                for(int i=0;i<4;i++)
                {
                    string id="audit_copy_"+i;var copy=D.Clone(D.Map(D.Get(D.Map(D.Get(model.State,"npcs")),"lev")));
                    copy["entity_id"]=id;copy["character_id"]="lev";copy["origin"]="copy";copy["status"]="resident";copy["location"]="bedroom";copies[id]=copy;
                }
                RoomPlacementSystem.Normalize(model.State,model.Content);
                Call(view,"OpenPatrol","bedroom");
                Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: 5"),"patrol offers actual room population including copies");
                Call(view,"SoundSubtitle","[Аудит: слышен звук поверх меню.]");
                Need(root.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Sound subtitles").gameObject.activeInHierarchy,"sound captions remain visible over an ordinary modal");
                Call(view,"CloseModal");GamePreferences.Rebind("save",KeyCode.F8);GamePreferences.Rebind("plan",KeyCode.P);
                Call(view,"OpenSaveSlots",true);
                Need(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("F8 записывает")),"save help follows the rebound key");
                Call(view,"OpenDayPlan");Need(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("P — открыть")),"day-plan help follows the rebound key");
                Call(view,"CloseModal");Call(view,"OpenItemInteraction","infirmary");
                Need(model.InteractionSnapshot().Count>0&&D.S(model.InteractionSnapshot(),"kind")=="infirmary","infirmary has its own physical inspection operation");
                view.ReturnToCorridor();model.NewGame();model.State["day"]=2;model.State["minute"]=60;
                Need(!(bool)Call(view,"MorningCinematic",1),"morning narration does not play at midnight");Call(view,"CloseModal");D.Map(D.Get(model.State,"flags")).Remove("cinematic_day_2");
                model.State["minute"]=420;Need((bool)Call(view,"MorningCinematic",2),"morning narration can start at seven within the same day");Call(view,"CloseModal");
                Need(!(bool)Call(view,"MorningCinematic",2),"morning narration is shown once");
                model.NewGame();model.State["day"]=3;model.State["minute"]=1320;model.State["visitor"]="host";var encounterFlags=D.Map(D.Get(model.State,"flags"));encounterFlags["campaign_meeting"]=1;encounterFlags["campaign_encounter"]="audit_host_1";
                Call(view,"RenderExterior","door");typeof(ShelterView).GetField("visitorDecisionPage",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(view,true);Call(view,"RenderExterior","door");
                encounterFlags["campaign_meeting"]=2;encounterFlags["campaign_encounter"]="audit_host_2";Call(view,"RenderExterior","door");
                Need(root.GetComponentsInChildren<Button>(true).Any(b=>b.name.StartsWith("Door question: ")),"a new Host encounter starts with fresh question controls");
                model.NewGame();Call(view,"Refresh");Need(!(bool)typeof(ShelterView).GetField("visitorDecisionPage",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(view),"new game clears the previous visitor decision page");
            }
            catch(Exception error){failures++;Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);}
            if(failures==0)Debug.Log("AUDIT_REGRESSION_SMOKE_OK: "+checks+" checks");else Debug.LogError("AUDIT_REGRESSION_SMOKE_FAILED: "+failures+" / "+checks);
            EditorApplication.Exit(failures==0?0:1);
        }
    }
}
#endif
