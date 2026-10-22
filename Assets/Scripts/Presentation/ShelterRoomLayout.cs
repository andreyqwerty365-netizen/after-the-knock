using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        float roomControlsWidth=-1,roomControlsScale=-1;
        void ArrangeRoomControls()
        {
            if(roomUI==null)return;
            float width=canvasRoot.rect.width,scale=GamePreferences.TextScale;if(width==roomControlsWidth&&scale==roomControlsScale)return;
            roomControlsWidth=width;roomControlsScale=scale;
            var guide=roomUI.transform.Find("Guide reopen") as RectTransform;var angle=roomUI.transform.Find("Other room angle") as RectTransform;
            float guideWidth=195*scale,angleWidth=175*scale,height=45*scale;
            if(guide!=null){guide.sizeDelta=new Vector2(guideWidth,height);guide.anchoredPosition=new Vector2(-48,-40);}
            if(angle!=null){angle.sizeDelta=new Vector2(angleWidth,height);angle.anchoredPosition=new Vector2(-48-guideWidth-16,-40);}
        }
    }
}
