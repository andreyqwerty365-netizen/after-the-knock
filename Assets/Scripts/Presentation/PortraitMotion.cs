using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class PortraitMotion : MonoBehaviour
    {
        public string ActiveMood { get; private set; } = "neutral";
        public string ArtworkPath { get; private set; } = "";
        public float MotionAmount { get; private set; }
        public int ActiveHostPose { get; private set; } = 1;
        public bool IsHostDoor => doorScene && CharacterArtwork.IsHost(characterId);
        public bool IsAnimated => target != null && target.sprite != null;
        static readonly Dictionary<string,Sprite> sprites = new Dictionary<string,Sprite>();
        Image target; RectTransform rectangle; Vector2 origin; Vector3 scale;
        Color baseColor; float phase, appearedAt;bool doorScene,closeUp;string characterId="";Image hostTransitionCover;Coroutine hostPoseTransition;

        public void Configure(Image image,string id,string mood,Color tint,bool enlarged=false)
        {
            doorScene=false;closeUp=enlarged;characterId=id;target=image;rectangle=image.rectTransform;origin=rectangle.anchoredPosition;scale=rectangle.localScale;
            phase=StablePhase(id);appearedAt=TesterPresentationPause.Time(this);baseColor=tint;
            SetMood(id,mood);image.color=tint;
        }
        public void ConfigureDoor(Image image,string id,string mood,float threat=0f)
        {
            doorScene=true;characterId=id;target=image;rectangle=image.rectTransform;origin=rectangle.anchoredPosition;scale=rectangle.localScale;baseColor=Color.white;
            phase=StablePhase(id);appearedAt=TesterPresentationPause.Time(this);SetMood(id,mood);image.color=Color.white;
            if(CharacterArtwork.IsHost(id))SetHostThreat(threat,0f);
        }
        public void SetMood(string id,string mood)
        {
            characterId=id;
            ActiveMood=mood=="alert"?"alert":"neutral";
            string wanted=doorScene&&CharacterArtwork.IsHost(id)?CharacterArtwork.HostPosePath(ActiveHostPose):doorScene?CharacterArtwork.DoorPath(id,ActiveMood):CharacterArtwork.RoomPath(id,ActiveMood);
            var sprite=Load(wanted);
            if(sprite==null){wanted=doorScene?CharacterArtwork.DoorPath(id):CharacterArtwork.RoomPath(id);sprite=Load(wanted);}
            ArtworkPath=wanted;if(closeUp&&sprite!=null){string key=wanted+":conversation-closeup";if(!sprites.TryGetValue(key,out var crop)){var texture=sprite.texture;crop=Sprite.Create(texture,new Rect(texture.width*.20f,texture.height*.50f,texture.width*.60f,texture.height*.50f),new Vector2(.5f,.5f),100);sprites[key]=crop;}sprite=crop;}if(target!=null&&sprite!=null)target.sprite=sprite;
            appearedAt=TesterPresentationPause.Time(this);
        }
        public void SetTint(Color tint){baseColor=tint;}

        /// <summary>Switches the separate host visitor among its eight preserved door poses.</summary>
        public void SetHostPose(int pose,float fadeDuration=.38f)
        {
            if(!IsHostDoor||target==null)return;
            pose=Mathf.Clamp(pose,1,8);
            string path=CharacterArtwork.HostPosePath(pose);var sprite=Load(path);
            if(sprite==null)return;
            if(hostPoseTransition!=null){StopCoroutine(hostPoseTransition);hostPoseTransition=null;}
            if(hostTransitionCover!=null){Destroy(hostTransitionCover.gameObject);hostTransitionCover=null;}
            if(ActiveHostPose==pose&&target.sprite==sprite)return;
            Sprite previous=target.sprite;
            target.sprite=sprite;ActiveHostPose=pose;ArtworkPath=path;appearedAt=TesterPresentationPause.Time(this);
            if(!Application.isPlaying||fadeDuration<=0f||previous==null)return;
            hostTransitionCover=CreateHostPoseCover(previous);
            hostPoseTransition=StartCoroutine(TesterPresentationPause.Run(this,FadeHostPoseCover(hostTransitionCover,fadeDuration)));
        }

        /// <summary>Convenience mapping from current normalized dialogue threat to an arrival pose.</summary>
        public void SetHostThreat(float threat,float fadeDuration=.38f)
        {
            SetHostPose(CharacterArtwork.HostPoseForThreat(Mathf.Clamp01(threat)),fadeDuration);
        }

        Image CreateHostPoseCover(Sprite previous)
        {
            var go=new GameObject("Host pose crossfade",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.transform.SetParent(target.transform,false);var r=(RectTransform)go.transform;
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,.5f);r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.sprite=previous;image.material=target.material;image.color=Color.white;image.raycastTarget=false;image.maskable=target.maskable;
            return image;
        }

        System.Collections.IEnumerator FadeHostPoseCover(Image cover,float duration)
        {
            float elapsed=0;
            while(elapsed<duration&&cover!=null)
            {
                elapsed+=Time.unscaledDeltaTime;var color=Color.white;color.a=1f-Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));cover.color=color;yield return null;
            }
            if(cover!=null)Destroy(cover.gameObject);
            if(hostTransitionCover==cover)hostTransitionCover=null;hostPoseTransition=null;
        }
        static Sprite Load(string path)
        {
            if(sprites.TryGetValue(path,out var value))return value;
            var texture=Resources.Load<Texture2D>(path);if(texture==null)return null;
            return sprites[path]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
        }
        static float StablePhase(string id)
        { unchecked { int hash=17; foreach(char c in id??"") hash=hash*31+c; return (hash&255)*.031f; } }
        void Update()
        {
            if(target==null||rectangle==null)return;
            float elapsed=TesterPresentationPause.Time(this)-appearedAt;
            float breath=Mathf.Sin(TesterPresentationPause.Time(this)*1.55f+phase);
            float sway=Mathf.Sin(TesterPresentationPause.Time(this)*.62f+phase);
            float response=Mathf.Exp(-elapsed*4);
            var lens=doorScene?GetComponent<PeepholeLens>():null;
            if(doorScene){target.color=Color.white;MotionAmount=(lens!=null?lens.MotionAmount:0)+Mathf.Abs(sway)*.55f;return;}
            float amplitude=doorScene?.55f:1f;
            // Alert portraits hold a tense pose, then release it in a short, visible recoil.
            float alert=ActiveMood=="alert"?Mathf.Exp(-elapsed*2.5f):0f;
            rectangle.anchoredPosition=origin+new Vector2(sway*2.6f*amplitude,breath*1.6f*amplitude-response*(doorScene?1.8f:5f)-alert*4f);
            rectangle.localScale=Vector3.Scale(scale,new Vector3(1+breath*.0021f*amplitude,1+breath*.0032f*amplitude+alert*.008f,1));
            rectangle.localRotation=Quaternion.Euler(0,0,sway*.18f*amplitude+(ActiveMood=="alert"?-.25f:.15f));
            target.color=new Color(baseColor.r,baseColor.g,baseColor.b,baseColor.a*Mathf.Lerp(.55f,1,Mathf.Clamp01(elapsed/.26f)));
            MotionAmount=Mathf.Abs(sway*2.6f)+Mathf.Abs(breath*1.6f);
        }
    }
}
