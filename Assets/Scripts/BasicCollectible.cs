using System;
using TMPro;
using UnityEngine;

public class BasicCollectible : MonoBehaviour
{

    [SerializeField] private Vector3 rotationSpeed = new Vector3(0f, 0f, 80f);

    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip collectSound;

    
    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            if(gameObject != null)
            {
                sfxSource.clip = collectSound;
                sfxSource.Play();
            }
            Destroy(gameObject);
        }
    }
}
