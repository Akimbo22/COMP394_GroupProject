using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuScreenController : MonoBehaviour
{
    [SerializeField] private GameObject optionsScreen;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip buttonPress;

    private void Start()
    {
        optionsScreen.SetActive(false);
    }

    public void OnStartClick()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        SceneManager.LoadScene(1);
    }

    public void OnExitClick()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        // When clicking exit, if you are in the Unity Editor, it shuts down the test, if you are in a built game, it shuts off the game
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }

    public void OnOptionsOpen()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        optionsScreen.SetActive(true);
    }

    public void OnOptionsClose()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        optionsScreen.SetActive(false);
    }
}
