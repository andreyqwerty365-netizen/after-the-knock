using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    /// <summary>Native UI mesh, so the metal tool stays sharp as the player rotates it.</summary>
    public sealed class GeneratorWrenchGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var steel=new Color(.56f,.61f,.64f);var bright=new Color(.78f,.82f,.83f);var shade=new Color(.25f,.31f,.34f);
            Polygon(mesh,steel,new Vector2(-72,-11),new Vector2(94,-9),new Vector2(106,-5),new Vector2(110,0),new Vector2(106,5),new Vector2(94,9),new Vector2(-72,11));
            Polygon(mesh,steel,new Vector2(-74,6),new Vector2(-60,7),new Vector2(-60,20),new Vector2(-78,32),new Vector2(-104,28),new Vector2(-118,13),new Vector2(-99,13),new Vector2(-87,22),new Vector2(-78,18));
            Polygon(mesh,steel,new Vector2(-74,-6),new Vector2(-78,-18),new Vector2(-87,-22),new Vector2(-99,-13),new Vector2(-118,-13),new Vector2(-104,-28),new Vector2(-78,-32),new Vector2(-60,-20),new Vector2(-60,-7));
            Polygon(mesh,steel,new Vector2(-80,-18),new Vector2(-60,-18),new Vector2(-60,18),new Vector2(-80,18));
            Polygon(mesh,bright,new Vector2(-56,6),new Vector2(94,5),new Vector2(100,7),new Vector2(-55,9));
            Polygon(mesh,shade,new Vector2(-51,-4),new Vector2(90,-4),new Vector2(94,-2),new Vector2(-51,-1));
            Polygon(mesh,bright,new Vector2(-103,25),new Vector2(-78,29),new Vector2(-64,19),new Vector2(-65,22),new Vector2(-78,32),new Vector2(-104,28));
        }
        void Polygon(VertexHelper mesh,Color tint,params Vector2[] points)
        {
            int first=mesh.currentVertCount;var scale=new Vector2(rectTransform.rect.width/245f,rectTransform.rect.height/75f);var center=rectTransform.rect.center;
            foreach(var p in points)mesh.AddVert(new Vector3(center.x+p.x*scale.x,center.y+p.y*scale.y,0),tint,Vector2.zero);
            for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(first,first+i,first+i+1);
        }
    }
}
