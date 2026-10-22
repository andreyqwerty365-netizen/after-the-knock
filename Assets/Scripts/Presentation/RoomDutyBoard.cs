using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        Material dutyBoardWood,dutyBoardPaper;
        void ReleaseDutyBoardMaterials(){if(dutyBoardWood!=null)Dispose(dutyBoardWood);if(dutyBoardPaper!=null)Dispose(dutyBoardPaper);}
        void InstallDutyBoard()
        {
            if(RoomId!="kitchen")return;
            var point=new Vector3(-1.78f,1.55f,.14f);
            D.Map(D.Get(layout,"hotspots"))["Поручения"]=new System.Collections.Generic.List<object>{(double)point.x,(double)point.y,(double)point.z};
            var backing=GameObject.CreatePrimitive(PrimitiveType.Cube);backing.name="House duty board / wood";backing.layer=StageLayer;backing.transform.SetParent(transform,false);backing.transform.localPosition=point;backing.transform.localScale=new Vector3(.59f,.77f,.035f);
            var wood=dutyBoardWood=new Material(Resources.Load<Material>("Materials/ShelterStandard"));wood.color=new Color(.23f,.17f,.10f);backing.GetComponent<Renderer>().material=wood;
            var sheet=GameObject.CreatePrimitive(PrimitiveType.Cube);sheet.name="House duty board / pinned sheet";sheet.layer=StageLayer;sheet.transform.SetParent(transform,false);sheet.transform.localPosition=point+new Vector3(0,-.01f,.024f);sheet.transform.localScale=new Vector3(.49f,.64f,.008f);
            var paper=dutyBoardPaper=new Material(wood);paper.color=new Color(.71f,.66f,.51f);sheet.GetComponent<Renderer>().material=paper;
            for(int i=0;i<4;i++)
            {
                var line=GameObject.CreatePrimitive(PrimitiveType.Cube);line.name="House duty board / pencil row "+i;line.layer=StageLayer;line.transform.SetParent(transform,false);line.transform.localPosition=point+new Vector3(-.012f,.18f-i*.12f,.030f);line.transform.localScale=new Vector3(.38f,.0025f,.003f);line.GetComponent<Renderer>().material=wood;Dispose(line.GetComponent<Collider>());
            }
        }
    }
}
