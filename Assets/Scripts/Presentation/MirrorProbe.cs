using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed class MirrorProbe:MonoBehaviour
    {
        Camera eye;PlanarRoomMirror mirror;RawImage display;Quaternion original;Light lamp;float released=-1,sweepStarted=-1;float delay=1.35f;
        public bool Tested {get;private set;}
        public bool Settled => Tested&&released<0;
        public float Elapsed => Tested?Mathf.Clamp(TesterPresentationPause.Time(this)-sweepStarted,0,Mathf.Max(.75f,delay)):0;
        public void Configure(Camera source,PlanarRoomMirror reflection,RawImage image,float reflectionDelay=1.35f)
        {
            delay=reflectionDelay;
            eye=source;mirror=reflection;display=image;original=eye.transform.rotation;
            var o=new GameObject("Mirror inspection hand lamp");o.transform.SetParent(eye.transform,false);o.transform.localPosition=new Vector3(-.28f,-.22f,.15f);
            lamp=o.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1,.72f,.38f);lamp.intensity=0;lamp.range=3.2f;lamp.cullingMask=eye.cullingMask;lamp.shadows=LightShadows.Soft;
            mirror.Refresh();display.texture=mirror.Texture;
        }
        public void Test()
        {
            if(released>=0)return;
            mirror.Refresh();mirror.Frozen=delay>0;Tested=true;sweepStarted=TesterPresentationPause.Time(this);released=sweepStarted+Mathf.Max(.75f,delay);
            lamp.intensity=2.2f;lamp.transform.localPosition=new Vector3(-.34f,-.2f,.24f);
        }
        public void RestoreProgress(float elapsed)
        {
            if(eye==null||mirror==null||lamp==null)return;
            float duration=Mathf.Max(.75f,delay);elapsed=Mathf.Clamp(elapsed,0,duration);
            mirror.Frozen=false;mirror.Refresh();Tested=true;sweepStarted=TesterPresentationPause.Time(this)-elapsed;released=elapsed>=duration?-1:sweepStarted+duration;
            lamp.intensity=2.2f;float sweep=Mathf.SmoothStep(0,1,elapsed/.65f);lamp.transform.localPosition=new Vector3(Mathf.Lerp(-.34f,.34f,sweep),-.2f,.24f);eye.transform.rotation=original*Quaternion.Euler(0,6*sweep,0);
            mirror.Frozen=released>=0&&delay>0;display.texture=mirror.Texture;
        }
        void Update()
        {
            if(mirror==null)return;
            if(released>=0){float sweep=Mathf.SmoothStep(0,1,(TesterPresentationPause.Time(this)-sweepStarted)/.65f);lamp.transform.localPosition=new Vector3(Mathf.Lerp(-.34f,.34f,sweep),-.2f,.24f);eye.transform.rotation=original*Quaternion.Euler(0,6*sweep,0);}
            if(released>=0&&TesterPresentationPause.Time(this)>=released){mirror.Frozen=false;released=-1;}
            if(released<0&&Input.mousePosition.x<Screen.width*.58f)
                eye.transform.rotation=Quaternion.Slerp(eye.transform.rotation,original*Quaternion.Euler(0,(Input.mousePosition.x/(Screen.width*.58f)-.5f)*10,0),Time.unscaledDeltaTime*4);
            display.texture=mirror.Texture;
        }
        void OnDestroy(){if(mirror!=null)mirror.Frozen=false;if(eye!=null)eye.transform.rotation=original;if(lamp!=null)RoomStage.Dispose(lamp.gameObject);}
    }
}
