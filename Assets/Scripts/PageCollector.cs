using TMPro;
using UnityEngine;

public class PageCollector : MonoBehaviour
{
    [SerializeField] private string totalInLevel;
    [SerializeField] private TMP_Text pageTracker;
    [SerializeField] private int numCollected;

    private void Start()
    {
        numCollected = 0;
        pageTracker.text = $"{numCollected.ToString()}/{totalInLevel}";
    }


    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Page"))
        {
            numCollected++;
            pageTracker.text = $"{numCollected.ToString()}/{totalInLevel}";
        }
    }
}
