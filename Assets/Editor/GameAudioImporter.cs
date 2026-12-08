using UnityEditor;
using UnityEngine;

public class GameAudioImporter : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/GameAudio/")) return;
        AudioImporter importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        bool music = assetPath.EndsWith(".mp3");
        settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = .8f;
        settings.preloadAudioData = !music;
        importer.defaultSampleSettings = settings;
        importer.loadInBackground = music;
    }
}
