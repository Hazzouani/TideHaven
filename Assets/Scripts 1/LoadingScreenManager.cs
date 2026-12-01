
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class LoadingScreenManager : MonoBehaviour
{
    public Slider loadingBar;
    public TMP_Text loadingPercentage;

   public void LoadScene(string sceneName)
{
    Debug.Log("Loading button clicked! Scene: " + sceneName);

    StartCoroutine(LoadSceneAsync(sceneName));
}

    IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);

            loadingBar.value = progress * 100;
            loadingPercentage.text = Mathf.RoundToInt(progress * 100) + "%";

            yield return null;
        }
    }
}
