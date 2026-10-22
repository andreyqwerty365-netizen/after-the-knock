#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class BasementConcreteTextureImport : AssetPostprocessor
    {
        const string Prefix="Assets/Resources/Art/BunkerSurfaces/concrete_wall_009/";
        // Run after the generic ArtImporter, which otherwise treats these as
        // 2K UI images and overwrites normal-map/color-space/mipmap settings.
        public override int GetPostprocessOrder(){return 100;}
        void OnPreprocessTexture()
        {
            if(assetPath.StartsWith(Prefix,StringComparison.Ordinal))Configure((TextureImporter)assetImporter);
        }

        static void Configure(TextureImporter importer)
        {
            importer.textureType=importer.assetPath.EndsWith("/nor_gl.jpg",StringComparison.Ordinal)
                ?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=importer.assetPath.EndsWith("/Diffuse.jpg",StringComparison.Ordinal);
            importer.maxTextureSize=4096;
            importer.anisoLevel=16;
            importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Repeat;
            importer.filterMode=FilterMode.Trilinear;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.crunchedCompression=false;
            importer.isReadable=false;
            importer.alphaIsTransparency=false;
            importer.npotScale=TextureImporterNPOTScale.None;
        }

        public static void Prepare()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(string path in Directory.GetFiles(Prefix,"*.jpg"))
            {
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Missing cast concrete importer: "+path);
                Configure(importer);
                importer.SaveAndReimport();
            }
            Debug.Log("BASEMENT_CONCRETE_IMPORT_OK: original 4K maps, linear roughness/AO, OpenGL normal map");
        }
    }
}
#endif
