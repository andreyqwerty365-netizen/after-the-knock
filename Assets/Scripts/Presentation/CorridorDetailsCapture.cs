using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureCorridorDetails(string directory)
        {
            Directory.CreateDirectory(directory);Screen.SetResolution(1440,900,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1);BeginGame();DiagnosticTime(1,720);
            // Explicit camera rendering remains available when the automated Player window is hidden.
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=World.Eye;canvas.planeDistance=.3f;
            World.FocusPointForCapture("mirror");yield return new WaitForSecondsRealtime(.5f);
            var glass=World.transform.Find("Зеркало surface").GetComponent<Renderer>();
            var reflection=World.GetComponent<PlanarRoomMirror>();reflection?.Refresh();
            if(!CaptureCheck(glass.sharedMaterial.shader.isSupported&&reflection!=null&&reflection.RenderCount>0&&glass.sharedMaterial.GetTexture("_ReflectionTex")==reflection.Texture,"physical mirror renders the current corridor through its supported reflection shader"))yield break;
            CaptureDetailsFrame(Path.Combine(directory,"physical_mirror.png"));yield return new WaitForSecondsRealtime(.3f);
            SelectObject("map");yield return new WaitForSecondsRealtime(.4f);
            var map=modalUI.GetComponentsInChildren<Image>().SingleOrDefault(i=>i.name=="Expedition map artwork");
            if(!CaptureCheck(map!=null&&map.sprite.texture==Resources.Load<Texture2D>("Art/Textures/noticeboard"),"Actual map menu uses full wall artwork"))yield break;
            CaptureDetailsFrame(Path.Combine(directory,"map_menu.png"));yield return new WaitForSecondsRealtime(.3f);
            ReturnToCorridor();DiagnosticTime(1,1380);
            // Keep the route visible even with the generator and cellar bulb switched off.
            World.Lighting.SetAtmosphere(0,0);World.Basement.SetPower(false);
            World.PlacePlayer(new Vector3(0,.06f,.9f),0);
            yield return new WaitForSecondsRealtime(.6f);CaptureDetailsFrame(Path.Combine(directory,"stairs_approach_night.png"));yield return new WaitForSecondsRealtime(.3f);
            World.PlacePlayer(new Vector3(.1f,.06f,3.95f),90,8);
            yield return new WaitForSecondsRealtime(.5f);CaptureDetailsFrame(Path.Combine(directory,"stairs_turn_night.png"));yield return new WaitForSecondsRealtime(.3f);
            World.PlacePlayer(new Vector3(3.25f,.06f,4.35f),0,24);
            yield return new WaitForSecondsRealtime(.5f);CaptureDetailsFrame(Path.Combine(directory,"stairs_top_night.png"));yield return new WaitForSecondsRealtime(.3f);
            if(!ValidateCaptures(directory,new[]{"physical_mirror","map_menu","stairs_approach_night","stairs_turn_night","stairs_top_night"})){Application.Quit(1);yield break;}
            Debug.Log("CORRIDOR_DETAILS_CAPTURE_OK: real mirror and map, night stair approach, turn and first steps");Application.Quit(0);
        }
        void CaptureDetailsFrame(string path)
        {
            var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);target.Create();
            var previous=RenderTexture.active;var previousTarget=World.Eye.targetTexture;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                World.Eye.targetTexture=target;Canvas.ForceUpdateCanvases();World.Eye.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                float sum=0;int samples=0;
                for(int y=0;y<image.height;y+=16)for(int x=0;x<image.width;x+=16){sum+=image.GetPixel(x,y).grayscale;samples++;}
                if(!CaptureCheck(sum/samples>.005f,"Rendered frame must contain visible detail: "+Path.GetFileName(path)))return;
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally{World.Eye.targetTexture=previousTarget;RenderTexture.active=previous;target.Release();Destroy(target);Destroy(image);}
        }
    }
}
