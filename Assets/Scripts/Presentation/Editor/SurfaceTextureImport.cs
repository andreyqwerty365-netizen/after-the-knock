#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
namespace AfterTheKnock
{
    public sealed class SurfaceTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture(){if(assetPath.StartsWith("Assets/Resources/Art/Surfaces/",StringComparison.Ordinal))Apply((TextureImporter)assetImporter);}
        static void Apply(TextureImporter texture)
        {
            bool normal=texture.assetPath.EndsWith("/nor_gl.jpg",StringComparison.Ordinal);
            texture.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            texture.sRGBTexture=texture.assetPath.EndsWith("/Diffuse.jpg",StringComparison.Ordinal);
            texture.wrapMode=UnityEngine.TextureWrapMode.Repeat;texture.filterMode=UnityEngine.FilterMode.Trilinear;
            texture.anisoLevel=8;texture.mipmapEnabled=true;texture.isReadable=false;texture.maxTextureSize=2048;
            texture.textureCompression=TextureImporterCompression.CompressedHQ;texture.crunchedCompression=false;
        }
        public static void ConfigureAll()
        {
            foreach(string path in Directory.GetFiles("Assets/Resources/Art/Surfaces","*.jpg",SearchOption.AllDirectories))
            {var assetPath=path.Replace('\\','/');var texture=AssetImporter.GetAtPath(assetPath) as TextureImporter;if(texture==null)continue;bool normal=assetPath.EndsWith("/nor_gl.jpg",StringComparison.Ordinal);bool srgb=assetPath.EndsWith("/Diffuse.jpg",StringComparison.Ordinal);if(texture.textureType==(normal?TextureImporterType.NormalMap:TextureImporterType.Default)&&texture.sRGBTexture==srgb&&texture.maxTextureSize==2048&&texture.anisoLevel==8&&texture.wrapMode==UnityEngine.TextureWrapMode.Repeat)continue;Apply(texture);texture.SaveAndReimport();}
        }
    }
}
#endif
