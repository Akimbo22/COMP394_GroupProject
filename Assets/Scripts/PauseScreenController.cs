using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseScreenController : MonoBehaviour
{
    [SerializeField] private GameObject pauseScreenUI;

    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip buttonPress;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        pauseScreenUI.SetActive(false);
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    // Update is called once per frame
    void Update()
    {
        if(Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
        {
            PauseScreen();
        }
    }

    private void PauseScreen()
    {
        if(pauseScreenUI.activeInHierarchy)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            sfxSource.clip = buttonPress;
            sfxSource.Play();
            pauseScreenUI.SetActive(false);
            Time.timeScale = 1.0f;
        }
        else if(!pauseScreenUI.activeInHierarchy)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            sfxSource.clip = buttonPress;
            sfxSource.Play();
            pauseScreenUI.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    public void OnContinueClick()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        pauseScreenUI.SetActive(false);
        Time.timeScale = 1.0f;
    }

    public void OnQuitClick()
    {
        sfxSource.clip = buttonPress;
        sfxSource.Play();
        SceneManager.LoadScene("Title");
    }
}
