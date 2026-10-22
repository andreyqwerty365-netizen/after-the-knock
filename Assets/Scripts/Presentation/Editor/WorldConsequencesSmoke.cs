#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Verify observable household facts and saved choices in the actual furnished cameras.</summary>
    public static class WorldConsequencesSmoke
    {
        static void Need(bool condition,string reason)
        {if(!condition)throw new InvalidOperationException("WORLD_CONSEQUENCES_FAIL: "+reason);}
        static Dictionary<string,object> Map(Dictionary<string,object> state,string key)=>D.Map(D.Get(state,key));
        static Transform Node(RoomStage room,string name)
        {var result=room.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name==name);Need(result!=null,"scene object exists: "+name);return result;}
        static Color32[] Capture(RoomStage room)
        {
            var previous=RenderTexture.active;Texture2D image=null;
            try
            {
                room.Eye.Render();RenderTexture.active=room.Texture;
                image=new Texture2D(room.Texture.width,room.Texture.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();return image.GetPixels32();
            }
            finally{RenderTexture.active=previous;if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
        }
        static int Difference(Color32[] before,Color32[] after)
        {
            Need(before.Length==after.Length,"camera capture dimensions remain stable");int changed=0;
            for(int i=0;i<before.Length;i++)if(Math.Abs(before[i].r-after[i].r)+Math.Abs(before[i].g-after[i].g)+Math.Abs(before[i].b-after[i].b)>24)changed++;
            return changed;
        }
        static void Visible(RoomStage room,Transform detail,int minimumPixels)
        {
            var point=room.Eye.WorldToViewportPoint(detail.position);Need(point.z>0&&point.x>0&&point.x<1&&point.y>0&&point.y<1,"household detail lies in view: "+detail.name+" viewport="+point+" camera="+room.Eye.transform.localPosition+" image="+room.Texture.width+"x"+room.Texture.height);
            var present=Capture(room);detail.gameObject.SetActive(false);var absent=Capture(room);detail.gameObject.SetActive(true);
            int changed=Difference(present,absent);
            if(changed<=minimumPixels)
            {
                string path=Path.Combine(Directory.GetCurrentDirectory(),".runtime","world-detail-failure.png");var frame=new Texture2D(room.Texture.width,room.Texture.height,TextureFormat.RGB24,false);frame.SetPixels32(present);frame.Apply();File.WriteAllBytes(path,frame.EncodeToPNG());UnityEngine.Object.DestroyImmediate(frame);
                foreach(var renderer in detail.GetComponentsInChildren<Renderer>())Debug.Log("WORLD_DETAIL_RENDERER: "+renderer.name+" enabled="+renderer.enabled+" bounds="+renderer.bounds+" material="+renderer.sharedMaterial.name);
            }
            Need(changed>minimumPixels,"household detail changes actual rendered pixels: "+detail.name+" changed="+changed+" viewport="+point+" image="+room.Texture.width+"x"+room.Texture.height);
        }
        static string MorningNode(string choice)
        {
            if(choice=="admit")return "Morning consequence / additional place at table";
            if(choice=="refuse")return "Morning consequence / flask left after refusal";
            if(choice=="help")return "Morning consequence / empty ration wrapping";
            return "Morning consequence / isolation water tray";
        }
        public static void Run()
        {
            var preferences=GamePreferences.Capture();GameObject root=null;bool success=false;
            try
            {
                GamePreferences.ResetImage();GamePreferences.Set("camera_grain",0);GamePreferences.Set("camera_vignette",0);GamePreferences.Set("image_shake",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("World consequence acceptance");var image=new GameObject("Room render",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();image.transform.SetParent(root.transform,false);
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime","world-consequences-smoke",Guid.NewGuid().ToString("N"),"profile"));model.NewGame();
                var state=model.State;state["day"]=1;state["minute"]=480;Map(state,"flags")["generator_started"]=true;state["generator"]=80;
                foreach(string id in new[]{"kitchen","storage","infirmary"})
                {
                    var room=RoomStage.Create(root.transform,id,image);room.SetState(state);Vector3 main=room.Eye.transform.localPosition;
                    Need(room.GetComponentsInChildren<MeshRenderer>().Length>30,"actual furnished room loaded: "+id);
                    var before=Capture(room);Need(before.Count(pixel=>pixel.r+pixel.g+pixel.b>24)>before.Length*.02f,"main view contains visible geometry: "+id);
                    room.SwitchView();Need(Vector3.Distance(room.Eye.transform.localPosition,main)>.5f,"authored second view reaches the camera: "+id);
                    var second=Capture(room);Need(Difference(before,second)>before.Length*.01f,"second view renders a different composition: "+id);
                    room.SwitchView();Need(Vector3.Distance(room.Eye.transform.localPosition,main)<.001f,"view cycle returns to main composition: "+id);
                    UnityEngine.Object.DestroyImmediate(room.gameObject);
                }

                var kitchen=RoomStage.Create(root.transform,"kitchen",image);kitchen.SetState(state);kitchen.SwitchView();var domestic=kitchen.GetComponent<ShelterWorldConsequences>();
                Need(Node(kitchen,"Poly Haven / tea_set_01").GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"real tea set stays in the scene");
                Need(Node(kitchen,"Poly Haven / wall_clock").GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"real wall clock stays in the scene");
                Need(domestic.BlueCup!=null&&domestic.PatchedTowel!=null&&domestic.ClockHands!=null,"all three HomeDetailOptions have physical counterparts");
                Visible(kitchen,domestic.BlueCup,20);Visible(kitchen,domestic.PatchedTowel,30);Visible(kitchen,domestic.ClockHands,5);
                var hour=Node(kitchen,"Stopped hour hand / 08:17").GetComponent<LineRenderer>();var minute=Node(kitchen,"Stopped minute hand / 08:17").GetComponent<LineRenderer>();
                float hourAngle=Mathf.Repeat(Mathf.Atan2(hour.GetPosition(1).x,hour.GetPosition(1).y)*Mathf.Rad2Deg,360),minuteAngle=Mathf.Repeat(Mathf.Atan2(minute.GetPosition(1).x,minute.GetPosition(1).y)*Mathf.Rad2Deg,360);
                Need(Mathf.Abs(hourAngle-248.5f)<.1f&&Mathf.Abs(minuteAngle-102f)<.1f,"physical clock reads the promised 08:17");
                Need(Node(kitchen,"Folded woven kitchen towel").GetComponent<MeshFilter>().sharedMesh.normals.All(n=>n.sqrMagnitude>.5f),"woven cloth keeps usable lighting normals");

                var storage=RoomStage.Create(root.transform,"storage",image);storage.transform.localPosition=new Vector3(2000,0,2000);storage.SetState(state);storage.SwitchView();
                foreach(string choice in new[]{"admit","refuse","help","isolate"})
                {
                    Map(Map(state,"campaign_state"),"outcomes")["lev"]=choice;Map(state,"campaign_state")["outcome_day_lev"]=1;state["day"]=2;state["minute"]=419;
                    kitchen.SetState(state);storage.SetState(state);Need(domestic.MorningDecision=="","night does not preview the next morning's consequence");
                    state["minute"]=480;kitchen.SetState(state);storage.SetState(state);Need(domestic.MorningDecision==choice,"saved first visitor choice selects the morning consequence: "+choice);
                    var room=choice=="isolate"?storage:kitchen;Visible(room,Node(room,MorningNode(choice)),20);
                    string serialized=Json.Stringify(state);kitchen.SetState(state);storage.SetState(state);Need(Json.Stringify(state)==serialized,"presentation never spends resources or edits saved choices");
                    var restored=D.Map(Json.Parse(serialized));kitchen.SetState(restored);storage.SetState(restored);Need(Node(room,MorningNode(choice)).gameObject.activeSelf,"serialized choice restores its scene consequence: "+choice);
                    state["day"]=3;state["minute"]=0;kitchen.SetState(state);storage.SetState(state);Need(Node(room,MorningNode(choice)).gameObject.activeSelf,"observed consequence persists into later nights");
                }
                state["day"]=2;state["minute"]=480;var changes=Map(Map(state,"modernization"),"world_changes");changes["storage_sealed"]=true;storage.SetState(state);
                Need(Node(storage,"Saved evidence / intact supply seal").gameObject.activeSelf&&!Node(storage,"Saved evidence / cut supply seal").gameObject.activeSelf,"saved intact seal appears in storage");
                changes["storage_seal_broken"]=true;storage.SetState(state);Need(!Node(storage,"Saved evidence / intact supply seal").gameObject.activeSelf&&Node(storage,"Saved evidence / cut supply seal").gameObject.activeSelf,"saved broken seal changes the physical thread");
                Visible(storage,Node(storage,"Saved evidence / cut supply seal"),5);success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);}
            if(success)Debug.Log("WORLD_CONSEQUENCES_SMOKE_OK: three additional room views, real tea set and clock, visible cracked cup/patched towel/08:17, four saved morning consequences, intact/cut supply seal, read-only presentation");
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
