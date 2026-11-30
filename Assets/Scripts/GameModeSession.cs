using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ghi nhớ chế độ chơi người chơi chọn ở menu (ARAM hoặc Hướng dẫn) khi đi qua scene chọn tướng.
///  - Menu chọn "Hướng dẫn": StartTutorial(...) -> SelectionSceneAuto -> Lock In -> TutorialScene.
///  - Menu chọn "ARAM": StartAram(...) -> SelectionSceneAuto -> Lock In -> LoadingScene -> ARAM.
/// ChampSelectManager.OnLockIn đọc Current để biết load scene nào.
/// Không cần gắn vào GameObject nào.
/// </summary>
public static class GameModeSession
{
    public enum Mode { ARAM, Tutorial }

    public static Mode Current { get; private set; } = Mode.ARAM;
    public static string SelectionScene { get; private set; } = "SelectionSceneAuto";
    public static string TutorialScene { get; private set; } = "TutorialScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Current = Mode.ARAM;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static void StartTutorial(string selectionScene, string tutorialScene)
    {
        if (!string.IsNullOrEmpty(selectionScene)) SelectionScene = selectionScene;
        if (!string.IsNullOrEmpty(tutorialScene)) TutorialScene = tutorialScene;
        Current = Mode.Tutorial;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SelectionScene);
    }

    public static void StartFirstTutorial(string tutorialScene)
    {
        if (!string.IsNullOrEmpty(tutorialScene)) TutorialScene = tutorialScene;
        Current = Mode.Tutorial;
        Time.timeScale = 1f;
        SceneManager.LoadScene(TutorialScene);
    }

    public static void StartAram(string selectionScene)
    {
        if (!string.IsNullOrEmpty(selectionScene)) SelectionScene = selectionScene;
        Current = Mode.ARAM;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SelectionScene);
    }

    // Đã vào TutorialScene => trả chế độ về ARAM cho lần chơi sau.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Current == Mode.Tutorial && scene.name == TutorialScene)
            Current = Mode.ARAM;
    }
}
