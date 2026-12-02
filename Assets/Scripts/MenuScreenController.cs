using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuScreenController : MonoBehaviour
{
    [SerializeField] private GameObject optionsScreen;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip buttonPress;
    [SerializeField] private GameObject instructionsScreen;

    private void Start()
    {
        optionsScreen.SetActive(false);
        instructionsScreen.SetActive(false);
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
        if (!instructionsScreen.activeInHierarchy)
        {
            sfxSource.clip = buttonPress;
            sfxSource.Play();
            optionsScreen.SetActive(true);
        }
    }

    public void OnOptionsClose()
    {
        if (!instructionsScreen.activeInHierarchy)
        {
            sfxSource.clip = buttonPress;
            sfxSource.Play();
            optionsScreen.SetActive(false);
        }
    }

    public void OnInstructionsOpen()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        instructionsScreen.SetActive(true);
    }

    public void OnInstructionsClose()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        instructionsScreen.SetActive(false);
    }

    public void OnLevelOne()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        SceneManager.LoadScene(2);
    }

    public void OnToTitle()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        SceneManager.LoadScene(0);
    }
}
