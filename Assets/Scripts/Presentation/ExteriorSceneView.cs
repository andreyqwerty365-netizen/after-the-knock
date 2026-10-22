using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class ExteriorSceneView : MonoBehaviour
    {
        public string ArtworkPath { get; private set; }
        public string ViewId { get; private set; }
        public string VisitorId { get; private set; }
        public float MotionAmount { get; private set; }
        public Image Artwork { get; private set; }
        readonly List<RectTransform> drops=new List<RectTransform>();
        readonly List<Image> droplets=new List<Image>();
        Color tint;string effect;RectTransform root;float beganAt;bool optical;
        public void Configure(Image artwork,string path,string viewId,string visitorId,bool night,string weather,string animation="")
        {
            Artwork=artwork;ArtworkPath=path;ViewId=viewId;VisitorId=visitorId;root=(RectTransform)transform;
            optical=viewId=="door";if(optical){artwork.color=Color.white;return;}
            tint=night?new Color(.32f,.55f,.49f):new Color(.87f,.91f,.85f);artwork.color=tint;
            effect=animation.Length>0?animation:weather=="acid_rain"?"rain":"wind";beganAt=TesterPresentationPause.Time(this);
            Cover();
            if(effect=="rain"||effect=="water")
            {
                int count=effect=="water"?7:28;
                for(int i=0;i<count;i++)
                {
                    var o=new GameObject(effect=="water"?"Water droplet":"Rain streak",typeof(RectTransform),typeof(Image));o.transform.SetParent(transform,false);
                    var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);
                    r.sizeDelta=effect=="water"?new Vector2(2.3f,9):new Vector2(1,18+i%5*4);r.localRotation=Quaternion.Euler(0,0,effect=="water"?0:12);
                    var image=o.GetComponent<Image>();image.color=effect=="water"?new Color(.61f,.72f,.67f,.20f):new Color(.65f,.79f,.69f,.13f);image.raycastTarget=false;
                    drops.Add(r);droplets.Add(image);
                }
            }
        }
        void Cover()
        {
            if(optical||Artwork==null||Artwork.sprite==null||root==null||root.rect.width<=0||root.rect.height<=0)return;
            float ratio=Artwork.sprite.rect.width/Artwork.sprite.rect.height,w=root.rect.width,h=root.rect.height;
            float imageWidth=Mathf.Max(w,h*ratio),imageHeight=Mathf.Max(h,w/ratio);
            Artwork.rectTransform.anchorMin=Vector2.zero;Artwork.rectTransform.anchorMax=Vector2.one;
            Artwork.rectTransform.offsetMin=new Vector2(-(imageWidth-w)*.5f-9,-(imageHeight-h)*.5f-7);
            Artwork.rectTransform.offsetMax=new Vector2((imageWidth-w)*.5f+9,(imageHeight-h)*.5f+7);
        }
        void OnRectTransformDimensionsChange(){Cover();}
        void Update()
        {
            if(Artwork==null||root==null)return;if(optical){var lens=Artwork.GetComponent<PeepholeLens>();MotionAmount=lens!=null?lens.MotionAmount:0;return;}
            float time=TesterPresentationPause.Time(this)-beganAt;
            float x=Mathf.Sin(time*.19f)*3.8f*GamePreferences.MotionScale,y=Mathf.Sin(time*.27f)*1.8f*GamePreferences.MotionScale;
            Artwork.rectTransform.anchoredPosition=new Vector2(x,y);MotionAmount=Mathf.Abs(x)+Mathf.Abs(y);
            float flicker=effect=="generator"?.025f*Mathf.Sin(time*12)*Mathf.Sin(time*2.1f):effect=="smoke"?.012f*Mathf.Sin(time*1.7f):.004f*Mathf.Sin(time*.8f);
            Artwork.color=new Color(tint.r+flicker,tint.g+flicker,tint.b+flicker,1);
            float w=root.rect.width,h=root.rect.height;
            for(int i=0;i<drops.Count;i++)
            {
                float fall=Mathf.Repeat(time*(effect=="water"?.25f:.61f)+i*.173f,1);
                float xx=effect=="water"?-.21f*w+i*4:((i*.618f)%1-.5f)*w;
                drops[i].anchoredPosition=new Vector2(xx-(effect=="water"?0:fall*60),h*(.52f-fall));
                var c=droplets[i].color;c.a=(effect=="water"?.25f:.13f)*Mathf.Sin(fall*Mathf.PI);droplets[i].color=c;
            }
        }
    }
}
