using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock.EditorTools
{
    public sealed class ArtecMetalTextureImport : AssetPostprocessor
    {
        const string Prefix="Assets/Resources/Art/PumpMetal/green_metal_rust/";
        public override int GetPostprocessOrder(){return 110;}
        void OnPreprocessTexture()
        {if(assetPath.StartsWith(Prefix,StringComparison.Ordinal))Configure((TextureImporter)assetImporter);}
        static void Configure(TextureImporter importer)
        {
            importer.textureType=importer.assetPath.EndsWith("/nor_gl.jpg",StringComparison.Ordinal)?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=importer.assetPath.EndsWith("/Diffuse.jpg",StringComparison.Ordinal);
            importer.maxTextureSize=4096;importer.anisoLevel=16;importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.crunchedCompression=false;
            importer.isReadable=false;importer.alphaIsTransparency=false;importer.alphaSource=TextureImporterAlphaSource.None;
            importer.npotScale=TextureImporterNPOTScale.None;
        }
        public static void Prepare()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(string path in Directory.GetFiles(Prefix,"*.jpg"))
            {
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Missing 4K metal importer: "+path);
                Configure(importer);importer.SaveAndReimport();
            }
            Debug.Log("ARTEC_METAL_TEXTURES_OK: original4K, sRGB diffuse, linear roughness/AO and OpenGL normal, mipmaps/repeat");
        }
    }
}
