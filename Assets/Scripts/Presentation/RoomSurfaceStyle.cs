using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Residential finishes retain each room's furniture, character and purpose.</summary>
    public sealed class RoomSurfaceStyle:MonoBehaviour
    {
        readonly List<Material> owned=new List<Material>();
        public static void Install(GameObject model,string room)
        {
            var style=model.AddComponent<RoomSurfaceStyle>();
            bool domestic=room=="bedroom"||room=="infirmary"||room=="kitchen";
            var plaster=style.Make(domestic?"paint":"plaster",domestic?new Color(.88f,.86f,.81f):new Color(.77f,.78f,.74f),.55f);
            var floor=style.Make(domestic?"woodfloor":"wood",domestic?new Color(.90f,.85f,.76f):new Color(.73f,.74f,.69f),domestic?.48f:.45f);
            var paper=room=="bedroom"?style.Make("wallpaper",new Color(.80f,.86f,.89f),.46f):plaster;
            var lower=room=="infirmary"?style.Make("paint",new Color(.66f,.74f,.69f),.55f):plaster;
            var trim=domestic?style.Make("joinery",new Color(.61f,.49f,.37f),.65f):plaster;
            var ceiling=room=="kitchen"?style.Make("wood",new Color(.94f,.84f,.67f),.48f):plaster;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                string name=renderer.name.Replace('_',' ').ToLowerInvariant();Material finish=null;
                if(name.StartsWith("floor "))finish=floor;
                else if(name.Contains("lower wall")||name.StartsWith("clinic ivory dado"))finish=lower;
                else if(name.StartsWith("room sidewall")||name.StartsWith("back wall with real aperture")||name=="kitchen left wall"||name=="kitchen plaster back"||name=="kitchen side with real aperture"||name.StartsWith("reflection only bedroom front wall"))finish=paper;
                else if(name=="bedroom plaster ceiling"||name=="infirmary white ceiling"||name=="kitchen lime ceiling"||name=="chamber ceiling recessed field")finish=ceiling;
                else if(room=="bedroom"&&name.StartsWith("chamber ceiling "))finish=plaster;
                else if(room=="bedroom"&&name.StartsWith("bedroom carved wainscot"))finish=trim;
                if(finish!=null){var materials=renderer.sharedMaterials;for(int i=0;i<materials.Length;i++)materials[i]=finish;renderer.sharedMaterials=materials;}
            }
        }
        Material Make(string key,Color tint,float density){var material=ShelterSurfaceMaterials.Create(key,tint,density);owned.Add(material);return material;}
        void OnDestroy(){foreach(var material in owned)if(material!=null)RoomStage.Dispose(material);}
    }
}
