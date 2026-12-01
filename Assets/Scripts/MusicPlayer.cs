using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip levelMusic;

    void Start()
    {
        // Simply plays the music
        // I would've kept this in AudioController, but I'll put it here, in case we want to do anything more complicated
        // (e.g. multiple songs in a level triggered by something such as finishing the level)
        bgmSource.clip = levelMusic;
        bgmSource.Play();
    }
}
