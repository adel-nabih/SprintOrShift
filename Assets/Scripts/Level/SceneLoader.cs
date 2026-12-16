using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - Scene Management.
///
/// Every scene change in the game goes through here, so they all get the same
/// fade to black and nothing else needs to know scene names or build indexes.
/// The loader creates itself the first time it is used and survives scene loads
/// (DontDestroyOnLoad), so no scene needs one placed in it.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";
    public const string FirstLevelScene = "Level1";

    const float FadeTime = 0.45f;

    static SceneLoader instance;

    CanvasGroup fader;
    bool loading;

    static SceneLoader Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SceneLoader");
                instance = go.AddComponent<SceneLoader>();
                DontDestroyOnLoad(go);
                instance.BuildFader();
            }
            return instance;
        }
    }

    public static bool IsLoading => instance != null && instance.loading;

    public static void Load(string sceneName) => Instance.StartLoad(sceneName);
    public static void ReloadCurrent() => Load(SceneManager.GetActiveScene().name);
    public static void LoadMainMenu() => Load(MainMenuScene);

    void StartLoad(string sceneName)
    {
        if (loading) return;
        StartCoroutine(LoadRoutine(sceneName));
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;
        fader.blocksRaycasts = true;
        yield return Fade(0f, 1f);

        Time.timeScale = 1f; // never carry a paused game into the next scene
        Time.fixedDeltaTime = 0.02f;
        yield return SceneManager.LoadSceneAsync(sceneName);

        yield return Fade(1f, 0f);
        fader.blocksRaycasts = false;
        loading = false;
    }

    IEnumerator Fade(float from, float to)
    {
        // Unscaled time, so the fade still runs while the game is paused.
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            fader.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }
        fader.alpha = to;
    }

    /// <summary>A full-screen black image on top of every other canvas.</summary>
    void BuildFader()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        gameObject.AddComponent<GraphicRaycaster>();

        var image = new GameObject("Fade", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(transform, false);
        image.color = Color.black;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        fader = image.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 0f;
        fader.blocksRaycasts = false;
    }
}
