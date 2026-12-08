using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreenManager : MonoBehaviour
{
    public Slider loadingBar;
    public TMP_Text loadingPercentage;
    public float loadingTime = 4f;

    private bool isLoading = false;

    public void LoadScene(string sceneName)
    {
        if (isLoading) return; // voorkomt dubbel klikken

        Debug.Log("Loading button clicked! Scene: " + sceneName);
        StartCoroutine(FakeLoading(sceneName));
    }

    IEnumerator FakeLoading(string sceneName)
    {
        isLoading = true;
        float timer = 0f;

        while (timer < loadingTime)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / loadingTime);

            loadingBar.value = Mathf.Lerp(loadingBar.minValue, loadingBar.maxValue, progress);
            loadingPercentage.text = Mathf.FloorToInt(progress * 100) + "%";

            yield return null;
        }

        isLoading = false;

        // Leeg gelaten? Dan blijft het alleen een fake loading screen
        if (!string.IsNullOrEmpty(sceneName))
            SceneManager.LoadScene(sceneName);
    }
}