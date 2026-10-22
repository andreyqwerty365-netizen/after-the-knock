#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public sealed class HorrorAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if(!assetPath.StartsWith("Assets/Resources/Audio/HorrorImported/"))return;
        var importer=(AudioImporter)assetImporter;importer.forceToMono=true;importer.loadInBackground=false;
        var settings=importer.defaultSampleSettings;settings.preloadAudioData=true;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.85f;settings.sampleRateSetting=AudioSampleRateSetting.OptimizeSampleRate;importer.defaultSampleSettings=settings;
    }
}
#endif
