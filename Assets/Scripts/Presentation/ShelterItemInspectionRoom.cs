namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool itemRoomHidden,itemRoomEyeEnabled;
        void HideRoomForItemInspection()
        {
            if(roomUI==null||!roomUI.activeSelf)return;
            itemRoomHidden=true;roomUI.SetActive(false);
            itemRoomEyeEnabled=roomStage!=null&&roomStage.Eye.enabled;
            if(roomStage!=null)roomStage.Eye.enabled=false;
        }
        void RestoreRoomAfterItemInspection()
        {
            if(!itemRoomHidden)return;
            itemRoomHidden=false;
            if(roomUI!=null)roomUI.SetActive(true);
            if(roomStage!=null)roomStage.Eye.enabled=itemRoomEyeEnabled;
        }
    }
}
