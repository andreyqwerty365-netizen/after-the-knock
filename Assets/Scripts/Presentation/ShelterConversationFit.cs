using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        Font conversationBookFont;
        bool conversationInitiallyRead,conversationFitHasRun;
        float conversationFitWidth=-1,conversationFitBudget=-1,conversationFitCapacity=-1;int conversationFitFont=-1;
        readonly Dictionary<Renderer,bool> conversationRoomRenderers=new Dictionary<Renderer,bool>();
        Color ConversationPaper=>C("d0c5af");
        static bool IsWoodConversationKind(string kind)=>kind=="npc"||kind=="night_resident"||kind=="guide_welcome";
        bool WoodConversationSurface=>IsWoodConversationKind(modalKind);
        Font ConversationBook=>conversationBookFont??(conversationBookFont=Resources.Load<Font>("Fonts/PTSerif")??displayFont);

        void ResetConversationFit(bool alreadyRead)
        {conversationInitiallyRead=alreadyRead;conversationFitHasRun=false;conversationFitWidth=conversationFitBudget=conversationFitCapacity=-1;conversationFitFont=-1;}

        internal void RefreshConversationTextFit()
        {
            if(!WoodConversationSurface||!DialogueSpeechActive||typingLine==null||dialoguePages==null||modalUI==null)return;
            var panel=modalUI.GetComponentInChildren<ConversationPanelLayout>();if(panel==null)return;
            Canvas.ForceUpdateCanvases();panel.Refresh(true);
            float width=typingLine.rectTransform.rect.width;if(width<40)return;
            float nextHeight=dialogueNext!=null&&dialogueNext.gameObject.activeSelf?LayoutUtility.GetPreferredHeight(dialogueNext.GetComponent<RectTransform>())+6:0;
            if(conversationFitHasRun&&Mathf.Abs(width-conversationFitWidth)<.5f&&Mathf.Abs(panel.AvailableContentHeight-conversationFitCapacity)<.5f&&conversationFitFont==typingLine.fontSize)
            {
                foreach(var pager in modalBody.GetComponentsInChildren<ConversationResponsePager>())pager.Refresh(panel);
                panel.Refresh(true);return;
            }
            float budget=Mathf.Max(30,panel.GetContentBudget(typingLine.rectTransform)+nextHeight-8);
            if(Mathf.Abs(width-conversationFitWidth)<.5f&&Mathf.Abs(budget-conversationFitBudget)<.5f&&conversationFitFont==typingLine.fontSize)return;
            conversationFitWidth=width;conversationFitBudget=budget;conversationFitCapacity=panel.AvailableContentHeight;conversationFitFont=typingLine.fontSize;
            var settings=typingLine.GetGenerationSettings(new Vector2(width,0));settings.resizeTextForBestFit=false;
            Func<string,float> height=text=>typingLine.cachedTextGeneratorForLayout.GetPreferredHeight(text.Trim(),settings)/typingLine.pixelsPerUnit;
            string currentBlock=dialoguePages[dialoguePage];
            bool whole=height(currentBlock)<=budget;
            float pageBudget=Mathf.Max(30,budget-(whole?0:50*GamePreferences.TextScale));
            var fitted=FittedDialoguePages.Split(currentBlock,text=>height(text)<=pageBudget);
            conversationFitHasRun=true;
            if(fitted.Count>1)
            {
                bool animate=typingActive;
                if(typingCoroutine!=null)StopCoroutine(typingCoroutine);typingCoroutine=null;typingActive=false;
                // Fit only this unread semantic block. Earlier speaker blocks
                // are never reconstructed when the panel size changes.
                dialoguePages.RemoveAt(dialoguePage);dialoguePages.InsertRange(dialoguePage,fitted);StartDialoguePage(animate);
            }
            else ReserveDialogueBlock(typingLine);
            foreach(var pager in modalBody.GetComponentsInChildren<ConversationResponsePager>())pager.Refresh(panel);
            panel.Refresh(true);
        }

        void HideConversationRoomFigures()
        {
            if(roomStage==null)return;
            foreach(var resident in roomStage.GetComponentsInChildren<RoomResident>(true))
                foreach(var renderer in resident.GetComponentsInChildren<Renderer>(true))
                {if(!conversationRoomRenderers.ContainsKey(renderer))conversationRoomRenderers[renderer]=renderer.enabled;renderer.enabled=false;}
        }
        void RestoreConversationRoomFigures()
        {foreach(var pair in conversationRoomRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;conversationRoomRenderers.Clear();}
    }

    [DefaultExecutionOrder(90)]
    public sealed class ConversationTextFitDriver:MonoBehaviour
    {
        ShelterView owner;
        public void Configure(ShelterView view){owner=view;}
        void LateUpdate(){if(owner!=null)owner.RefreshConversationTextFit();}
    }
}
