using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelCompleteController : MonoBehaviour
{
    public static string lastCompletedLevel;

    [SerializeField] private string hubScene = "LibraryHubv7";
    [SerializeField] private string titleScene = "Title";

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void CompleteLevel()
    {
        lastCompletedLevel = SceneManager.GetActiveScene().name;

        Time.timeScale = 1f;
        SceneManager.LoadScene("LevelComplete");
    }

    public void PlayAgain()
    {
        if (!string.IsNullOrEmpty(lastCompletedLevel))
        {
            SceneManager.LoadScene(lastCompletedLevel);
        }
        else
        {
            Debug.LogWarning("No completed level was recorded.");
        }
    }

    public void BackToHub()
    {
        SceneManager.LoadScene(hubScene);
    }

    public void BackToTitle()
    {
        SceneManager.LoadScene(titleScene);
    }
}