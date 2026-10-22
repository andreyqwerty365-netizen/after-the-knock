using UnityEditor;

namespace AfterTheKnock.EditorTools
{
    public sealed class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/Art/"))return;
            if(assetPath.StartsWith("Assets/Resources/Art/Corridor/"))return;
            var importer=(TextureImporter)assetImporter;
            bool surface=assetPath.Contains("/Textures/");
            importer.textureType=TextureImporterType.Default;
            importer.maxTextureSize=2048;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.sRGBTexture=true;
            importer.alphaIsTransparency=!surface;
            importer.mipmapEnabled=surface;
            importer.filterMode=UnityEngine.FilterMode.Trilinear;
            importer.wrapMode=assetPath.EndsWith("wallpaper.png")||assetPath.EndsWith("woodfloor.png")?UnityEngine.TextureWrapMode.Repeat:UnityEngine.TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.anisoLevel=surface?8:1;
        }
    }
}
