#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BbangDayUpdate {
    [MenuItem("이상한 손님들/낮 탐험 배치 연결")]
    public static void Apply() {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(BbangProjectSetup.DayScene);
        BbangDayVisualSetup.Configure();
        BbangExplorationSetup.Configure();
        BbangExplorationSetup.RefreshGeneratedLayout();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("BBANG_DAY_UPDATE_COMPLETE");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
#endif
