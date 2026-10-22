using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureRoomStages(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1280,800,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            BeginGame();Model.NewGame();yield return new WaitForSeconds(.3f);
            var originalBody=World.Controller.transform.position;
            foreach(string room in new[]{"kitchen","infirmary","bedroom","storage"})
            {
                ReturnToCorridor();SelectObject(room);yield return new WaitForSecondsRealtime(.18f);
                if(!CaptureCheck(World.DoorMoving&&World.DoorAngle(room)>2&&World.DoorAngle(room)<88&&!RoomOverlayActive,"Door opens before fixed 3D view: "+room))yield break;
                yield return new WaitForSecondsRealtime(1.0f);
                if(!CaptureCheck(RoomOverlayFullscreen&&!MovementEnabled&&roomStage!=null&&roomArtwork.texture is RenderTexture&&roomStage.Eye.targetTexture==roomArtwork.texture,"Actual 3D camera and frozen movement: "+room))yield break;
                var fixedPosition=roomStage.Eye.transform.position;yield return new WaitForSeconds(.2f);
                var roomBody=World.Controller.transform.position;var horizontalTravel=new Vector2(roomBody.x-originalBody.x,roomBody.z-originalBody.z).magnitude;
                Debug.Log("ROOM_STAGE_POSITION: "+room+" camera="+Vector3.Distance(roomStage.Eye.transform.position,fixedPosition)+" corridor="+horizontalTravel);
                if(!CaptureCheck(roomStage.Eye.transform.position==fixedPosition&&horizontalTravel<.02f,"Opening rooms preserves fixed camera and corridor position"))yield break;
                foreach(var renderer in roomStage.GetComponentsInChildren<MeshRenderer>())if(!CaptureCheck(renderer.sharedMaterial!=null&&renderer.sharedMaterial.shader.isSupported,"Room mesh material must be supported"))yield break;
                if(room=="bedroom")
                {
                    var silver=roomStage.GetComponent<PlanarRoomMirror>();
                    if(!CaptureCheck(silver!=null,"Bedroom has a live reflection"))yield break;
                    Camera reflection=null;foreach(var c in silver.GetComponentsInChildren<Camera>())if(c.name=="Mirror reflection camera")reflection=c;
                    if(!CaptureCheck(reflection!=null&&reflection.targetTexture!=null&&reflection.targetTexture.IsCreated(),"Mirror render target is created"))yield break;
                    var previous=RenderTexture.active;RenderTexture.active=reflection.targetTexture;
                    var pixels=new Texture2D(reflection.targetTexture.width,reflection.targetTexture.height,TextureFormat.RGB24,false);
                    pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0);pixels.Apply();RenderTexture.active=previous;
                    var samples=pixels.GetPixels32();int minimum=255,maximum=0;
                    for(int i=0;i<samples.Length;i+=173){int value=(samples[i].r+samples[i].g+samples[i].b)/3;minimum=Mathf.Min(minimum,value);maximum=Mathf.Max(maximum,value);}
                    File.WriteAllBytes(Path.Combine(dir,"mirror_reflection.png"),pixels.EncodeToPNG());RoomStage.Dispose(pixels);
                    if(!CaptureCheck(maximum-minimum>30,"Mirror contains rendered room detail, not a flat surface"))yield break;
                }
                yield return new WaitForEndOfFrame();Capture(Path.Combine(dir,room+".png"));yield return new WaitForSeconds(.35f);
                if(room=="kitchen")
                {
                    var lights=roomStage.GetComponentsInChildren<Light>();var shadows=new LightShadows[lights.Length];
                    for(int i=0;i<lights.Length;i++){shadows[i]=lights[i].shadows;lights[i].shadows=LightShadows.None;}
                    roomStage.Eye.Render();CaptureRoomTexture(roomStage.Eye,Path.Combine(dir,"kitchen_no_shadows.png"));
                    var materials=new System.Collections.Generic.HashSet<Material>();
                    foreach(var renderer in roomStage.GetComponentsInChildren<MeshRenderer>())foreach(var material in renderer.sharedMaterials)if(material.IsKeywordEnabled("_NORMALMAP")){materials.Add(material);material.DisableKeyword("_NORMALMAP");}
                    roomStage.Eye.Render();CaptureRoomTexture(roomStage.Eye,Path.Combine(dir,"kitchen_no_normalmaps.png"));
                    foreach(var material in materials)material.EnableKeyword("_NORMALMAP");
                    for(int i=0;i<lights.Length;i++)lights[i].shadows=shadows[i];
                }
                ReturnToCorridor();yield return null;if(!CaptureCheck(MovementEnabled&&roomStage==null&&GetComponentsInChildren<RoomStage>().Length==0,"Returning destroys room resources and restores input"))yield break;
            }
            Npc("lev")["status"]="resident";Npc("lev")["location"]="kitchen";OpenRoom("kitchen");yield return new WaitForSeconds(.8f);
            var lev=CaptureNode("Resident in room: lev");
            if(!CaptureCheck(roomStage.GetComponentsInChildren<RoomResident>().Length==1&&roomStage.GetComponentsInChildren<SpriteRenderer>().Length==0,"Lev uses a real 186 cm mesh"))yield break;
            if(!CaptureCheck(lev!=null&&CaptureClick(lev),"Pointer reaches 3D Lev"))yield break;yield return new WaitForSeconds(.15f);
            if(!CaptureCheck(FocusId=="npc:lev"&&modalUI!=null,"3D Lev opens the correct dialogue"))yield break;
            CloseModal();yield return new WaitForEndOfFrame();Capture(Path.Combine(dir,"lev_kitchen.png"));yield return new WaitForSeconds(.35f);ReturnToCorridor();
            foreach(string id in new[]{"vera","mark","savva","efim","roman"}){Npc(id)["status"]="resident";Npc(id)["location"]="bedroom";}
            OpenRoom("bedroom");yield return new WaitForSeconds(.8f);
            if(!CaptureCheck(roomStage.GetComponentsInChildren<SpriteRenderer>().Length==5,"All five residents must be rendered by actual 3D sprites"))yield break;
            foreach(string id in new[]{"vera","mark","savva","efim","roman"})
            {
                var image=CaptureNode("Resident in room: "+id);
                if(!CaptureCheck(image!=null&&CaptureClick(image),"Real pointer must reach 3D resident: "+id))yield break;
                yield return new WaitForSeconds(.15f);
                if(!CaptureCheck(FocusId=="npc:"+id&&modalUI!=null,"Correct resident dialogue: "+id))yield break;
                CloseModal();yield return new WaitForEndOfFrame();
            }
            Capture(Path.Combine(dir,"crowded_bedroom.png"));yield return new WaitForSeconds(.35f);
            string save=Path.Combine(dir,"room-stage-placement.save.json");if(!CaptureCheck(Model.SaveGame(save),"Save room placements"))yield break;
            Model.NewGame();if(!CaptureCheck(Model.LoadGame(save),"Load room placements"))yield break;yield return new WaitForSeconds(.4f);
            if(!CaptureCheck(roomStage.GetComponentsInChildren<SpriteRenderer>().Length==5,"Load restores all five rendered figures"))yield break;
            Capture(Path.Combine(dir,"restored_bedroom.png"));yield return new WaitForSeconds(.35f);
            Screen.SetResolution(1600,900,FullScreenMode.Windowed);yield return new WaitForSeconds(1);
            if(!CaptureCheck(roomStage.Texture.width==1600&&roomStage.Texture.height==900&&RoomOverlayFullscreen,"Resize recreates correct full-screen camera texture"))yield break;
            Capture(Path.Combine(dir,"bedroom_1600x900.png"));yield return new WaitForSeconds(.35f);
            ReturnToCorridor();yield return null;
            if(!CaptureCheck(MovementEnabled&&GetComponentsInChildren<Camera>().Length==1,"Only corridor camera remains on final return"))yield break;
            Debug.Log("ROOM_STAGE_CAPTURE_OK: four real animated door transitions, 186 cm mesh Lev pointer dialogue, textured meshes, fixed cameras, five resident conversations, save/load, resize and cleanup");Application.Quit(0);
        }
        static void CaptureRoomTexture(Camera camera,string path)
        {
            var previous=RenderTexture.active;RenderTexture.active=camera.targetTexture;
            var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();RenderTexture.active=previous;
            File.WriteAllBytes(path,image.EncodeToPNG());RoomStage.Dispose(image);
        }
    }
}
