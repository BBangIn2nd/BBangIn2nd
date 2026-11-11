#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BbangBuild {
    [MenuItem("이상한 손님들/Windows 실행 파일 만들기")]
    public static void Windows() {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // Building must preserve the team's authored catalogues, sprites and scene assignments.
        if (AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset") == null)
            BbangProjectSetup.Setup();
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        Directory.CreateDirectory("Builds/StrangeGuests");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            locationPathName="Builds/StrangeGuests/이상한 손님들.exe",
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None
        });
        File.WriteAllText("Logs/BbangBuildResult.txt",$"{report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\nSize: {report.summary.totalSize}\nTime: {report.summary.totalTime}");
        Debug.Log("BBANG_BUILD_RESULT: "+report.summary.result);
        if(Application.isBatchMode) EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);
    }
}
#endif
