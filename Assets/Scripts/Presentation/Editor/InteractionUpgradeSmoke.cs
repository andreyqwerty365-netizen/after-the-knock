#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class InteractionUpgradeSmoke
    {
        public static void RunCharacterArt()
        {
            try
            {
                var assembly=typeof(ShelterView).Assembly;
                var helper=assembly.GetType("AfterTheKnock.CharacterArtwork");
                Require(helper!=null,"Missing CharacterArtwork helper for archive character scenes");
                var doorMethod=helper.GetMethod("DoorPath",BindingFlags.Public|BindingFlags.Static);
                var roomMethod=helper.GetMethod("RoomPath",BindingFlags.Public|BindingFlags.Static);
                Require(doorMethod!=null&&roomMethod!=null,"Archive characters require separate public DoorPath and RoomPath mappings");
                foreach(string id in new[]{"vera","lev","nina","mark","stranger"})
                {
                    string door=CharacterDoorPath(doorMethod,id);
                    Require(door=="Art/Characters/Door/"+id,"Door scene must use its own new archive character resource: "+id);CharacterTexture(door,id+" door");
                    Require(doorMethod.GetParameters().Length==2,"Door expression mapping must accept its mood separately");
                    string doorAlert=Convert.ToString(doorMethod.Invoke(null,new object[]{id,"alert"}));
                    Require(doorAlert=="Art/Characters/Door/"+id+"_alert","Door reply must use the actual alert scene without fallback: "+id);CharacterTexture(doorAlert,id+" door alert");
                    foreach(string mood in new[]{"neutral","alert"})
                    {
                        string path=Convert.ToString(roomMethod.Invoke(null,new object[]{id,mood}));
                        string expected="Art/Characters/Room/"+id+(mood=="alert"?"_alert":"");
                        Require(path==expected,"Room character must use the correct new expression: "+id+" "+mood);CharacterTexture(path,id+" "+mood);
                    }
                }
                string oldDirectory=Path.Combine(Application.dataPath,"Resources/Art/Portraits");
                Require(!Directory.Exists(oldDirectory)||Directory.GetFiles(oldDirectory,"*.png",SearchOption.AllDirectories).Length==0,"Old Art/Portraits PNGs must be removed, not remain packaged beside archive characters");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Archive character integration smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");view.BeginGame();
                view.Model.State["visitor"]="lev";view.SelectObject("door");
                string doorPath=CharacterDoorPath(doorMethod,"lev");
                Require(Convert.ToString(Property(view,"ExteriorArtworkPath"))==doorPath,"Actual visitor door scene must render the archive composition");
                CheckExterior(go,doorPath,"archive visitor");
                Require(!go.GetComponentsInChildren<Image>().Any(x=>x.name=="Visitor portrait"),"Door scene already includes the person and must not overlay a duplicate old portrait");
                var image=go.GetComponentsInChildren<Image>().Single(x=>x.name=="Exterior artwork");
                Require(image.material!=null&&image.material.shader!=null&&image.material.shader.name=="AfterTheKnock/UI Peephole","Actual door scene image must use the peephole shader");
                var lensType=assembly.GetType("AfterTheKnock.PeepholeLens");Require(lensType!=null,"Missing PeepholeLens image effect");
                var lens=go.GetComponentsInChildren<MonoBehaviour>().SingleOrDefault(x=>x.GetType()==lensType);
                Require(lens!=null&&Convert.ToBoolean(Property(lens,"IsActive")),"Real displayed door image must have an active PeepholeLens");
                Require(Convert.ToSingle(Property(lens,"DistortionStrength"))>0&&Convert.ToSingle(Property(lens,"EdgeBlur"))>0,"Peephole requires visible distortion and edge blur, not only a named component");
                view.ReturnToCorridor();view.OpenNpc("vera");
                var portrait=go.GetComponentsInChildren<MonoBehaviour>().SingleOrDefault(x=>x.GetType().Name=="PortraitMotion");
                Require(portrait!=null&&Convert.ToString(Property(portrait,"ArtworkPath"))=="Art/Characters/Room/vera","Resident conversation must render the new cutout character");
                Require(portrait.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>("Art/Characters/Room/vera"),"Actual resident image must match the new archive texture");
                UnityEngine.Object.DestroyImmediate(go);Debug.Log("CHARACTER_ART_SMOKE_OK: five archive mappings, 1024x1536 scenes/cutouts, old PNG removal, actual composed door without duplicate portrait and active peephole image shader");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void CharacterTexture(string path,string label)
        {var texture=Resources.Load<Texture2D>(path);Require(texture!=null&&texture.width==1024&&texture.height==1536,"Archive character resource must be actual 1024x1536 artwork: "+label);}
        static string CharacterDoorPath(MethodInfo method,string id)
        {return Convert.ToString(method.Invoke(null,method.GetParameters().Length==1?new object[]{id}:new object[]{id,"neutral"}));}
        public static void RunFeatures()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Exterior interaction upgrade smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");view.BeginGame();
                view.SelectObject("window");
                Require(Convert.ToBoolean(Property(view,"ExteriorViewActive")),"Inspecting a window must open an actual exterior scene");
                string windowArt=Convert.ToString(Property(view,"ExteriorArtworkPath"));CheckExterior(go,windowArt,"window");
                Require(!view.MovementEnabled,"Exterior scene must release pointer and suspend corridor walking");
                view.ReturnToCorridor();Require(!Convert.ToBoolean(Property(view,"ExteriorViewActive"))&&view.MovementEnabled,"Returning from exterior must restore the corridor");
                view.SelectObject("neighbor");Require(Convert.ToBoolean(Property(view,"ExteriorViewActive")),"Second window must show neighboring house");
                string neighborArt=Convert.ToString(Property(view,"ExteriorArtworkPath"));CheckExterior(go,neighborArt,"neighbor");Require(neighborArt!=windowArt,"Neighbor view must display another location, not reuse the yard image");
                view.ReturnToCorridor();
                var arrival=D.List(D.Get(view.Model.Content,"events")).Select(D.Map).First(x=>D.S(x,"type")=="visitor");
                int until=(D.I(arrival,"day")-1)*1440+D.I(arrival,"minute")-(D.I(view.Model.State,"day")-1)*1440-D.I(view.Model.State,"minute");
                for(int attempts=0;until>0&&attempts<8;attempts++)
                {
                    Require(view.Model.Perform("wait",new System.Collections.Generic.Dictionary<string,object>{{"minutes",Math.Min(360,until)}}).Ok,"Wait for the real scheduled visitor must succeed");
                    ResolvePending(view.Model);
                    until=(D.I(arrival,"day")-1)*1440+D.I(arrival,"minute")-(D.I(view.Model.State,"day")-1)*1440-D.I(view.Model.State,"minute");
                }
                ResolvePending(view.Model);
                Require(D.S(view.Model.State,"visitor")==D.S(arrival,"npc"),"Visitor must arrive through real content schedule");
                view.SelectObject("door");CheckExterior(go,Convert.ToString(Property(view,"ExteriorArtworkPath")),"door");
                Require(Convert.ToString(Property(view,"ExteriorVisitorId"))==D.S(arrival,"npc"),"Door scene must show the actual visitor");
                var answers=new System.Collections.Generic.HashSet<string>();
                foreach(string question in new[]{"route","weather","companion"})
                {
                    var options=Questions(view.Model);Require(options.Length==3&&options.Any(x=>D.S(x,"id")==question&&!D.B(x,"asked")),"Three explicit questions must be offered, with unused question available: "+question);
                    Require(Convert.ToInt32(Property(view,"DoorQuestionButtonCount"))==3,"Door must render three actual question buttons");
                    var button=go.GetComponentsInChildren<Button>().SingleOrDefault(x=>x.name=="Door question: "+question);
                    Require(button!=null&&button.interactable,"Question must be a real usable button: "+question);button.onClick.Invoke();
                    Require(Questions(view.Model).Any(x=>D.S(x,"id")==question&&D.B(x,"asked")),"Click must ask its own explicit question: "+question);
                    var used=go.GetComponentsInChildren<Button>().SingleOrDefault(x=>x.name=="Door question: "+question);
                    Require(used!=null&&!used.interactable,"Asked question remains visibly disabled instead of disappearing: "+question);
                    var snapshot=D.Map(Invoke(view.Model,"ExteriorSnapshot","door"));string answer=D.S(snapshot,"last_answer");
                    Require(answer.Length>0&&answers.Add(answer),"Different questions must produce distinct real answers: "+question);
                    Require(go.GetComponentsInChildren<Text>().Any(x=>x.text.Contains(answer)),"Visitor answer must actually appear in the scene: "+question);
                }
                string savePath=Path.GetFullPath(Path.Combine(Application.dataPath,"../.runtime/qa/interaction-smoke.save.json"));
                Require(view.Model.SaveGame(savePath),"Visitor questions must save");view.Model.NewGame();Require(view.Model.LoadGame(savePath),"Visitor questions must reload");view.SelectObject("door");
                Require(Questions(view.Model).Length==3&&Questions(view.Model).All(x=>D.B(x,"asked")),"Load restores all three asked states");
                Require(go.GetComponentsInChildren<Button>().Count(x=>x.name.StartsWith("Door question: ")&&!x.interactable)==3,"Reloaded asked questions remain disabled in actual UI");
                var restored=D.Map(Invoke(view.Model,"ExteriorSnapshot","door"));Require(go.GetComponentsInChildren<Text>().Any(x=>x.text.Contains(D.S(restored,"last_answer"))&&D.S(restored,"last_answer").Length>0),"Reload restores visible last visitor answer");
                view.ReturnToCorridor();view.OpenNpc("vera");
                Require(Convert.ToString(Property(view,"ActivePortraitMood"))=="neutral","Resident portrait begins in neutral pose");
                view.Act("talk",new System.Collections.Generic.Dictionary<string,object>{{"npc","vera"}});
                Require(Convert.ToString(Property(view,"ActivePortraitMood"))=="alert","Successful dialogue must change the resident portrait expression");
                Require(Convert.ToBoolean(Property(view,"ActivePortraitMotion")),"Portrait must have active motion component; actual displacement is checked in Player capture");
                var motion=go.GetComponentsInChildren<MonoBehaviour>().SingleOrDefault(x=>x.GetType().Name=="PortraitMotion");Require(motion!=null,"Actual animated portrait component must exist");
                string portraitPath=Convert.ToString(Property(motion,"ArtworkPath"));var portraitTexture=Resources.Load<Texture2D>(portraitPath);
                Require(portraitTexture!=null&&portraitPath=="Art/Characters/Room/vera_alert"&&motion.GetComponent<Image>().sprite.texture==portraitTexture,"Dialogue expression must render the existing alert portrait asset, not silently fall back to neutral");
                view.Act("talk",new System.Collections.Generic.Dictionary<string,object>{{"npc","vera"}});Require(Convert.ToString(Property(view,"ActivePortraitMood"))=="neutral","Next dialogue must restore the neutral portrait expression");
                var crisis=D.List(D.Get(view.Model.Content,"events")).Select(D.Map).Single(x=>D.S(x,"id")=="generator_failure");view.Model.State["pending_event"]=D.Clone(crisis);Invoke(view,"Refresh");
                string eventPath=Convert.ToString(Property(view,"EventIllustrationPath"));var eventTexture=Resources.Load<Texture2D>(eventPath);var eventImage=go.GetComponentsInChildren<Image>().SingleOrDefault(x=>x.name=="Event artwork");
                Require(eventTexture!=null&&eventImage!=null&&eventImage.sprite!=null&&eventImage.sprite.texture==eventTexture,"Pending crisis must display its actual event illustration");
                UnityEngine.Object.DestroyImmediate(go);Debug.Log("INTERACTION_FEATURE_SMOKE_OK: fullscreen exteriors, neighbor, three real visitor buttons/answers, save-load, actual neutral/alert portrait textures, motion component and crisis illustration");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static System.Collections.Generic.Dictionary<string,object>[] Questions(object model)
        {return ((IEnumerable)Invoke(model,"QuestionOptions")).Cast<object>().Select(D.Map).ToArray();}
        static void ResolvePending(GameModel model)
        {
            for(int attempt=0;D.Map(D.Get(model.State,"pending_event")).Count>0&&attempt<8;attempt++)
            {
                var choices=D.List(D.Get(D.Map(D.Get(model.State,"pending_event")),"choices"));bool resolved=false;
                for(int index=0;index<choices.Count;index++)if(model.Perform("choice",new System.Collections.Generic.Dictionary<string,object>{{"index",index}}).Ok){resolved=true;break;}
                Require(resolved,"Scheduled situation must have an affordable choice before visitor interaction");
            }
            Require(D.Map(D.Get(model.State,"pending_event")).Count==0,"Scheduled situation drain must terminate");
        }
        static void CheckExterior(GameObject go,string path,string id)
        {
            Require(!string.IsNullOrWhiteSpace(path),"Exterior scene must provide a real artwork path: "+id);
            var image=go.GetComponentsInChildren<Image>().SingleOrDefault(x=>x.name=="Exterior artwork");var texture=Resources.Load<Texture2D>(path);
            Require(image!=null&&image.sprite!=null&&texture!=null&&image.sprite.texture==texture&&texture.width>=1024,"Exterior scene must actually render its packaged illustration: "+id);
            Require(image.rectTransform.anchorMin==Vector2.zero&&image.rectTransform.anchorMax==Vector2.one,"Exterior artwork must fill the screen: "+id);
        }
        static object Property(object source,string name)
        {
            var property=source.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public);
            Require(property!=null,"Missing interaction behavior: "+name);return property.GetValue(source,null);
        }
        public static void RunWorldArt()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("World art upgrade smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");
                var window=view.World.GetComponentsInChildren<Renderer>().SingleOrDefault(x=>x.name=="Окно surface");
                Require(window!=null,"Physical window must have a visible face");
                Require(window.sharedMaterial!=null&&window.sharedMaterial.shader!=null&&window.sharedMaterial.shader.name.IndexOf("Unlit",StringComparison.OrdinalIgnoreCase)>=0,"Physical window illustration must use an Unlit shader so dark corridor lighting cannot turn it into a black rectangle");
                Require(window.sharedMaterial.mainTexture!=null&&window.sharedMaterial.mainTexture.width>=1024,"Physical window must retain its detailed exterior texture");
                var face=window.GetComponent<MeshFilter>();Require(face!=null&&face.sharedMesh.normals.Length>0&&Vector3.Dot(face.transform.TransformDirection(face.sharedMesh.normals[0]),Vector3.right)>.98f,"Left window face normal must point into the corridor");
                var dial=view.World.GetComponentsInChildren<Renderer>().SingleOrDefault(x=>x.name=="Detailed clock dial");
                Require(dial!=null&&dial.sharedMaterial!=null&&dial.sharedMaterial.name.IndexOf("Clock dial",StringComparison.OrdinalIgnoreCase)>=0,"Clock must display a detailed dial mesh rather than the old untextured primitive");
                Require(dial.sharedMaterial.mainTexture!=null&&dial.sharedMaterial.mainTexture.width>=1024,"Clock dial must use a readable high-resolution illustration");
                var clockMaterial=dial.sharedMaterial;
                Require(clockMaterial.shader!=null&&clockMaterial.shader.isSupported&&clockMaterial.shader.name=="AfterTheKnock/Clock Cutout","Clock dial must use a packaged dedicated Clock Cutout shader, not a runtime Standard alpha-test variant that disappears from Player");
                Require(!ShaderUtil.ShaderHasError(clockMaterial.shader),"Dedicated clock shader must compile without errors, not display a fallback white quad");
                Require(clockMaterial.HasProperty("_Cutoff")&&clockMaterial.GetFloat("_Cutoff")>0&&clockMaterial.GetFloat("_Cutoff")<=1&&clockMaterial.renderQueue>=2450&&clockMaterial.renderQueue<2500,"Clock cutout must actually discard transparent corners with an active cutoff and alpha-test queue");
                UnityEngine.Object.DestroyImmediate(go);Debug.Log("INTERACTION_WORLD_ART_SMOKE_OK: unlit high-resolution window faces corridor and detailed clock dial uses real texture");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Interaction upgrade smoke");var view=go.AddComponent<ShelterView>();go.SendMessage("Start");
                var menuTitle=go.GetComponentsInChildren<Text>(true).SingleOrDefault(x=>x.text=="ПОСЛЕ\nСТУКА");
                Require(menuTitle!=null&&menuTitle.gameObject.activeInHierarchy,"Main menu title must initially be visible");
                Invoke(view,"ShowIntro");
                Require(!menuTitle.gameObject.activeInHierarchy,"Starting the prologue must hide the actual main menu, not leave its title behind the text");
                view.BeginGame();Require(view.MovementEnabled,"Entering the house must restore walking");
                view.SelectObject("clock");
                var hud=go.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(x=>x.name=="Corridor HUD");
                Require(hud!=null&&!hud.gameObject.activeInHierarchy,"Inspecting an object must hide the actual corridor HUD, not dim controls and supplies behind the dialog");
                view.ReturnToCorridor();Require(hud.gameObject.activeInHierarchy&&view.MovementEnabled,"Returning from inspection must restore HUD and walking");
                view.OpenJournal();Require(!hud.gameObject.activeInHierarchy,"Knowledge dialog must not leak corridor HUD");
                view.ReturnToCorridor();view.OpenPeople();Require(!hud.gameObject.activeInHierarchy,"People dialog must not leak corridor HUD");
                view.ReturnToCorridor();Require(hud.gameObject.activeInHierarchy,"Leaving people restores corridor HUD");
                UnityEngine.Object.DestroyImmediate(go);Debug.Log("INTERACTION_UPGRADE_SMOKE_OK: prologue replaces menu, inspection/knowledge/people hide corridor HUD and return restores controls");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static object Invoke(object source,string name,params object[] args)
        {
            var method=source.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            Require(method!=null,"Missing interaction behavior: "+name);return method.Invoke(source,args);
        }
        static void Require(bool condition,string message){if(!condition)throw new Exception("INTERACTION_UPGRADE_SMOKE_FAIL: "+message);}
    }
}
#endif
