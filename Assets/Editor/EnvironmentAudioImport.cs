#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public sealed class EnvironmentAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if(!assetPath.StartsWith("Assets/Resources/Audio/Mixkit/")&&!assetPath.StartsWith("Assets/Resources/Audio/UserEnvironment/"))return;
        var importer=(AudioImporter)assetImporter;importer.forceToMono=false;importer.loadInBackground=false;
        var settings=importer.defaultSampleSettings;settings.preloadAudioData=true;
        settings.loadType=AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.8f;
        settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;importer.defaultSampleSettings=settings;
    }
}
#endif
