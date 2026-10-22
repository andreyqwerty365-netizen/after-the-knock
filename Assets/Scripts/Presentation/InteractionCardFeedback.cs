using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class InteractionCardFeedback:MonoBehaviour,IPointerDownHandler,IPointerUpHandler
    {
        Image surface,edge,knot;Button button;ShelterTextHover hover;Color background,border;bool emphasized,pressed,dialogueTextOnly;
        float progress;bool animating;
        public void Configure(Image card,Image accent,Button choice,ShelterTextHover textHover,Color fill,Color line,Image marker=null,bool dialogueTextOnly=false)
        {surface=card;edge=accent;button=choice;hover=textHover;background=fill;border=line;knot=marker;this.dialogueTextOnly=dialogueTextOnly||marker!=null;Apply(0);}
        public void Emphasize(bool value)
        {emphasized=value;if(!Application.isPlaying||GamePreferences.MotionScale<=0){progress=value?1:0;animating=false;Apply(progress);}else animating=true;}
        void Update()
        {
            if(button==null)return;
            if(animating){progress=Mathf.MoveTowards(progress,emphasized?1:0,Time.unscaledDeltaTime/.1f);if(Mathf.Abs(progress-(emphasized?1:0))<.001f)animating=false;}
            Apply(progress);
        }
        void Apply(float value)
        {
            if(surface==null||hover==null)return;bool enabled=button==null||button.interactable;
            if(dialogueTextOnly)
            {
                surface.color=Color.clear;if(edge!=null)edge.color=Color.clear;
                if(knot!=null)knot.color=new Color(border.r,border.g,border.b,enabled?value:0);
                if(hover.Label!=null)hover.Label.color=enabled?hover.BaseColor:new Color(hover.BaseColor.r,hover.BaseColor.g,hover.BaseColor.b,.45f);
                if(hover.Line!=null)hover.Line.color=Color.clear;return;
            }
            float strength=enabled?value:0;surface.color=Color.Lerp(background,new Color(border.r,border.g,border.b,pressed?.2f:.115f),strength);
            if(edge!=null)edge.color=new Color(border.r,border.g,border.b,enabled?Mathf.Lerp(knot!=null?.45f:.28f,.9f,strength):.12f);
            if(knot!=null)knot.color=new Color(border.r,border.g,border.b,enabled?Mathf.Lerp(.8f,1,strength):.2f);
            if(hover.Label!=null)hover.Label.color=enabled?Color.Lerp(hover.BaseColor,hover.HoverColor,strength):new Color(hover.BaseColor.r,hover.BaseColor.g,hover.BaseColor.b,.45f);
            if(hover.Line!=null){var color=border;color.a=enabled?.48f*strength:0;hover.Line.color=color;}
        }
        public void OnPointerDown(PointerEventData data){pressed=true;Apply(progress);}
        public void OnPointerUp(PointerEventData data){pressed=false;Apply(progress);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;pressed=false;emphasized=false;progress=0;animating=false;Apply(0);}
    }
}
