// Wickwood - records a gameplay video: Wickwood > Video > Record Gameplay Video
// Clears the saved adventure on this computer, opens MainMenu, presses Play, records the Game view with Unity Recorder
// (1920x1080, 30 fps, MP4 with sound) while WWAutopilot plays from New Adventure to the Lantern Tree, then stops.
// The video is saved in the project folder: Recordings/Wickwood_Gameplay.mp4
// Keep the Unity window in front while it records (Unity slows down when it is in the background).
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.Recorder.Encoder;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wickwood.EditorTools
{
    [InitializeOnLoad]
    public static class WWRecordPlaythrough
    {
        const string Flag = "WW_RecordGameplay";
        public const string OutputBase = "Recordings/Wickwood_Gameplay";
        static RecorderController controller;

        static WWRecordPlaythrough()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Wickwood/Video/Record Gameplay Video")]
        public static void Record()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Wickwood] Stop Play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            WWSave.NewGame();                                     // a fresh adventure, so the video shows everything from the start
            EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/MainMenu.unity");
            SessionState.SetBool(Flag, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Wickwood/Video/Stop Recording")]
        public static void Stop()
        {
            if (controller != null && controller.IsRecording()) controller.StopRecording();
            controller = null;
            EditorApplication.update -= Watch;
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
                var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
                movie.name = "Wickwood Gameplay"; movie.Enabled = true;
                movie.EncoderSettings = new CoreEncoderSettings { EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High, Codec = CoreEncoderSettings.OutputCodec.MP4 };
                movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
                movie.AudioInputSettings.PreserveAudio = true;
                movie.OutputFile = OutputBase;
                settings.AddRecorderSettings(movie);
                settings.SetRecordModeToManual();
                settings.FrameRate = 30f;
                settings.FrameRatePlayback = FrameRatePlayback.Constant;   // smooth 30 fps whatever the computer is doing
                settings.CapFrameRate = true;
                controller = new RecorderController(settings);
                controller.PrepareRecording();
                controller.StartRecording();
                WWAutopilot.Launch();
                EditorApplication.update += Watch;
                Debug.Log("[Wickwood] Recording the gameplay video... keep Unity in front. It stops by itself at the Lantern Tree.");
            }
            if (s == PlayModeStateChange.ExitingPlayMode && controller != null) { if (controller.IsRecording()) controller.StopRecording(); controller = null; EditorApplication.update -= Watch; }
        }

        static void Watch()
        {
            if (!EditorApplication.isPlaying || !WWAutopilot.Finished) return;
            EditorApplication.update -= Watch;
            if (controller != null && controller.IsRecording()) controller.StopRecording();
            controller = null;
            EditorApplication.isPlaying = false;
            Debug.Log("[Wickwood] Gameplay video saved: " + System.IO.Path.GetFullPath(OutputBase + ".mp4"));
        }
    }
}
