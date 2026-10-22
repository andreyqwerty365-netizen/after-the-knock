using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string conversationIdentity="";bool conversationHeadingMade;Font conversationScriptFont;RectTransform conversationFooterActions;
        static Color ConversationAccent=>C("e0c64b");
        Color InteractionCaptionColor=>Color.Lerp(sage,paper,.65f);
        bool ConversationSurface=>WoodConversationSurface||typingLine!=null&&dialogueSpeaker!="radio"&&dialogueSpeaker!="";
        bool ConversationAnswer(Transform parent,string label)
        {
            if(!ConversationSurface||label=="Далее")return false;
            for(var current=parent;current!=null&&current!=modalUI?.transform;current=current.parent)if(current.name.IndexOf("footer",System.StringComparison.OrdinalIgnoreCase)>=0)return false;
            return true;
        }
        RectTransform InteractionSection(Transform parent,string label)
        {
            if(WoodConversationSurface)
            {
                var conversation=Node("Interaction section: "+label,parent);Vertical(conversation,4);conversation.GetComponent<VerticalLayoutGroup>().padding=new RectOffset(0,0,8,0);
                var rule=Image("Conversation response divider",conversation);rule.color=new Color(warm.r,warm.g,warm.b,.35f);var ruleLayout=rule.gameObject.AddComponent<LayoutElement>();ruleLayout.minHeight=ruleLayout.preferredHeight=1;
                return conversation;
            }
            var section=Node("Interaction section: "+label,parent);Vertical(section,10);
            var layout=section.GetComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(14,14,12,14);
            if(!ConversationSurface){var surface=section.gameObject.AddComponent<Image>();surface.sprite=InteractionRoundedSprite();surface.type=UnityEngine.UI.Image.Type.Sliced;surface.color=new Color(paper.r,paper.g,paper.b,.025f);surface.raycastTarget=false;}
            if(!string.IsNullOrWhiteSpace(label))
            {
                var caption=Small(section,label.ToUpperInvariant(),12,warm,utilityFont);caption.name="Interaction section label";
                var divider=Image("Interaction section divider",section);divider.color=new Color(warm.r,warm.g,warm.b,.3f);
                var height=divider.gameObject.AddComponent<LayoutElement>();height.minHeight=height.preferredHeight=1;
            }
            return section;
        }
        RectTransform InteractionChoices(Transform parent)
        {
            var choices=Node("Interaction choices",parent);choices.gameObject.AddComponent<AdaptiveInteractionChoices>().Conversation=ConversationSurface;return choices;
        }
        RectTransform InteractionFooter(Transform parent)
        {
            if(WoodConversationSurface&&conversationFooterActions!=null)return parent as RectTransform;
            var footer=Node("Interaction footer",parent);Vertical(footer,9);
            var divider=Image("Interaction footer divider",footer);divider.color=new Color(warm.r,warm.g,warm.b,.34f);
            var line=divider.gameObject.AddComponent<LayoutElement>();line.minHeight=line.preferredHeight=1;
            var actions=Node("Interaction footer actions",footer);Vertical(actions,6);return actions;
        }
        Transform ConversationChoiceParent(Transform parent,string label)
        {
            if(!WoodConversationSurface||conversationFooterActions==null)return parent;
            bool close=label=="Закончить разговор"||modalKind=="night_resident"&&label=="Вернуться"||modalKind=="guide_welcome"&&label=="Проверить двигатель";
            if(!close)return parent;
            for(int index=conversationFooterActions.childCount-1;index>=0;index--)
            {
                var child=conversationFooterActions.GetChild(index);
                var owner=child.GetComponent<ConversationFooterOwner>();bool stale=owner!=null&&(owner.Responses==null||!owner.Responses.activeSelf);
                bool sameSlot=child.name=="Choice: Закончить разговор";
                if(stale||sameSlot)Kill(child.gameObject);
            }
            return conversationFooterActions;
        }
        void FixedConversationFooter(RectTransform root,RectTransform viewport)
        {
            var footer=Node("Conversation fixed footer",root);var divider=Image("Conversation footer divider",footer);divider.color=new Color(warm.r,warm.g,warm.b,.32f);
            divider.rectTransform.anchorMin=new Vector2(0,1);divider.rectTransform.anchorMax=Vector2.one;divider.rectTransform.offsetMin=new Vector2(0,-1);divider.rectTransform.offsetMax=Vector2.zero;
            conversationFooterActions=Node("Conversation footer actions",footer);Fill(conversationFooterActions,0,4,0,0);Horizontal(conversationFooterActions,0);
            var layout=conversationFooterActions.GetComponent<HorizontalLayoutGroup>();layout.childAlignment=TextAnchor.MiddleCenter;layout.childForceExpandWidth=true;
            root.gameObject.AddComponent<ConversationPanelLayout>().Configure(root,viewport,footer,690);
        }
        void FrameReadingArea(RectTransform root,RectTransform viewport)
        {
            if(WoodConversationSurface)
            {
                var wood=Node("Reading panel surface",root);Fill(wood);wood.SetAsFirstSibling();wood.gameObject.AddComponent<DialogueWoodPanelGraphic>().Configure(Resources.Load<Texture2D>("Art/Interface/DialogueWood/fine_grained_wood_col_1k"),false);
                var frame=Node("Dialogue carved wood frame",wood);Fill(frame);frame.gameObject.AddComponent<DialogueWoodPanelGraphic>().Configure(Resources.Load<Texture2D>("Art/Interface/DialogueWood/bark_willow_02_diff_1k"),true);
                var wear=Node("Dialogue wood wear",wood);Fill(wear);var scratches=wear.gameObject.AddComponent<DialogueWoodWearGraphic>();scratches.raycastTarget=false;
                Fill(viewport,32,24,32,24);FixedConversationFooter(root,viewport);return;
            }
            bool conversation=WoodConversationSurface;var surface=Image("Reading panel surface",root,InteractionRoundedSprite(conversation));surface.type=UnityEngine.UI.Image.Type.Sliced;Fill(surface.rectTransform);surface.transform.SetAsFirstSibling();surface.color=conversation?new Color(.045f,.052f,.049f,.92f):new Color(coal.r,coal.g,coal.b,.965f);
            // A filled-sprite Outline paints four opaque copies behind the panel. Keep the border hollow.
            var border=Image("Reading panel rounded border",surface.transform,InteractionRoundedSprite(conversation,true));border.type=UnityEngine.UI.Image.Type.Sliced;Fill(border.rectTransform);var borderColor=conversation?ConversationAccent:warm;border.color=new Color(borderColor.r,borderColor.g,borderColor.b,.48f);
            var rail=Image("Reading panel brass edge",surface.transform);rail.rectTransform.anchorMin=new Vector2(0,0);rail.rectTransform.anchorMax=new Vector2(0,1);rail.rectTransform.offsetMin=new Vector2(0,18);rail.rectTransform.offsetMax=new Vector2(2,-18);rail.color=new Color(warm.r,warm.g,warm.b,.5f);
            Fill(viewport,26,24,28,24);
            var scrollbar=root.Find("Reading scrollbar") as RectTransform;if(scrollbar!=null){scrollbar.offsetMin=new Vector2(-15,26);scrollbar.offsetMax=new Vector2(-8,-26);}
            var hint=root.Find("Continue reading hint") as RectTransform;if(hint!=null){hint.offsetMin=new Vector2(26,-25);hint.offsetMax=new Vector2(-8,-3);}
            if(WoodConversationSurface)FixedConversationFooter(root,viewport);
        }
        void ReserveDialogueBlock(Text line)
        {
            if(WoodConversationSurface){var reply=line.GetComponent<ConversationReplyLayout>()??line.gameObject.AddComponent<ConversationReplyLayout>();reply.Configure(line,dialoguePages);return;}
            var layout=line.GetComponent<DialoguePageLayout>()??line.gameObject.AddComponent<DialoguePageLayout>();layout.Configure(line,dialoguePages,WoodConversationSurface);
            if(line.transform.Find("Dialogue thread")==null)
            {
                var thread=Image("Dialogue thread",line.transform);thread.rectTransform.anchorMin=new Vector2(0,0);thread.rectTransform.anchorMax=new Vector2(0,1);thread.rectTransform.offsetMin=new Vector2(-14,8);thread.rectTransform.offsetMax=new Vector2(-13,-8);var accent=WoodConversationSurface?ConversationAccent:warm;thread.color=new Color(accent.r,accent.g,accent.b,.45f);
            }
        }
        Text ConversationHeading(Transform parent,string value,Color color)
        {
            conversationHeadingMade=true;
            if(conversationScriptFont==null)conversationScriptFont=Resources.Load<Font>("Fonts/Caveat");
            var name=Text(value,parent,26,color,conversationScriptFont??displayFont);name.name="Conversation handwritten name";name.alignment=TextAnchor.MiddleLeft;var layout=name.gameObject.AddComponent<LayoutElement>();layout.minHeight=36;layout.flexibleWidth=1;return name;
        }
        Sprite InteractionKnotSprite()
        {
            const string key="conversation-knot";if(artCache.TryGetValue(key,out var sprite))return sprite;const int n=20;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float distance=Mathf.Abs(x+.5f-10)+Mathf.Abs(y+.5f-10);texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(7.5f-distance)));}
            texture.Apply();return artCache[key]=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f));
        }
        Sprite InteractionRoundedSprite(bool panel=false,bool border=false)
        {
            string key=(panel?"conversation-rounded-panel":"interaction-rounded-surface")+(border?"-border":"");if(artCache.TryGetValue(key,out var sprite))return sprite;
            const int n=96;float radius=panel?28:10;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(radius-(x+.5f),x+.5f-(n-radius)),dy=Mathf.Max(radius-(y+.5f),y+.5f-(n-radius));
                float distance=Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy))-radius;
                float alpha=Mathf.Clamp01(.5f-distance);if(border)alpha*=Mathf.Clamp01(distance+1.5f);
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();return artCache[key]=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
        }
    }
}
