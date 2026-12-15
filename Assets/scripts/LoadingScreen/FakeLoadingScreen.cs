using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FakeLoadingScreen : MonoBehaviour
{
    public Slider loadingBar;
    public TMP_Text title;
    public TMP_Text percentage;
    public Button startButton;
    public float loadingTime = 4f;
    public string nextScene = "";

    void Start()
    {
        startButton.gameObject.SetActive(false);
        startButton.onClick.AddListener(StartGame);
        StartCoroutine(Load());
    }

    IEnumerator Load()
    {
        for (float t = 0f; t < loadingTime; t += Time.deltaTime)
        {
            float p = t / loadingTime;
            loadingBar.value = p;
            percentage.text = Mathf.FloorToInt(p * 100) + "%";
            yield return null;
        }
        loadingBar.value = 1f;
        percentage.text = "100%";
        title.text = "READY!";
        startButton.gameObject.SetActive(true);
    }

    void StartGame()
    {
        Debug.Log("Start Game geklikt!");
        if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
    }
}
