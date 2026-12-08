using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows 실행 파일(exe) 빌드
// - 에디터 메뉴: Tools > Build Windows EXE
// - 명령줄(에디터를 닫은 상태): Unity.exe -batchmode -quit -projectPath <프로젝트> -executeMethod BuildWindows.Build
// 결과: 프로젝트 폴더/Builds/Windows/jihyoBBharam.exe (같은 폴더의 다른 파일들도 함께 있어야 실행됨)
public static class BuildWindows
{
    private const string outputFolder = "Builds/Windows";

    [MenuItem("Tools/Build Windows EXE")]
    public static void Build()
    {
        // 빌드 설정(File > Build Profiles)에 켜져 있는 씬을 순서대로 (첫 씬 = 시작 화면)
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (0 == scenes.Length)
        {
            Debug.LogError("[BuildWindows] 빌드할 씬이 없습니다. Build Profiles에서 씬을 추가해 주세요.");
            return;
        }

        string exePath = Path.Combine(outputFolder, PlayerSettings.productName + ".exe");
        Directory.CreateDirectory(outputFolder);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (BuildResult.Succeeded == summary.result)
        {
            Debug.Log($"[BuildWindows] 빌드 성공: {Path.GetFullPath(exePath)} ({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}초)");

            // 에디터에서 실행했으면 결과 폴더를 열어줌
            if (!Application.isBatchMode)
                EditorUtility.RevealInFinder(exePath);
        }
        else
        {
            Debug.LogError($"[BuildWindows] 빌드 실패: {summary.result} (에러 {summary.totalErrors}개) - Console 창의 빨간 에러를 확인해 주세요.");

            // 명령줄 빌드면 실패를 종료 코드로 알림
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
