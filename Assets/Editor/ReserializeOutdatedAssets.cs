using UnityEditor;
using UnityEngine;

// 옛 Unity 버전 형식으로 저장된 에셋("below the supported minimum" 경고)을
// 현재 버전 형식으로 다시 저장한다. 에디터에서 최초 1회 자동 실행되며,
// Tools > Reserialize Outdated Assets 메뉴로 다시 실행할 수 있다.
[InitializeOnLoad]
public static class ReserializeOutdatedAssets
{
    private static readonly string[] targetPaths =
    {
        "Assets/Prefabs/Archer.prefab",
        "Assets/Prefabs/Skeleton.prefab",
        "Assets/Prefabs/Player.prefab",
        "Assets/Scenes/MainScene.unity",
        "Assets/Scenes/RobbyScene.unity",
        "Assets/Scenes/VillageScene.unity",
        "Assets/TextMesh Pro/Fonts/LiberationSans.ttf",
        "Assets/TextMesh Pro/Sprites/EmojiOne.png",
    };

    private const string doneKey = "jihyoBBharam.ReserializeOutdatedAssets.v1";

    static ReserializeOutdatedAssets()
    {
        if (EditorPrefs.GetBool(doneKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Run();
            EditorPrefs.SetBool(doneKey, true);
        };
    }

    [MenuItem("Tools/Reserialize Outdated Assets")]
    public static void Run()
    {
        AssetDatabase.ForceReserializeAssets(targetPaths, ForceReserializeAssetsOptions.ReserializeAssetsAndMetadata);
        AssetDatabase.SaveAssets();
        Debug.Log($"[ReserializeOutdatedAssets] {targetPaths.Length}개 에셋을 현재 버전 형식으로 다시 저장했습니다.");
    }
}
