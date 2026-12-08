
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelCompletionPickup : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string completionScene = "LevelComplete";

    [Header("Floating Settings")]
    [SerializeField] private float floatHeight = 0.3f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float rotationSpeed = 45f;

    private Vector3 startingPosition;
    private bool collected = false;

    private void Start()
    {
        startingPosition = transform.position;
    }

    private void Update()
    {
        // Float up and down.
        float newY = startingPosition.y +
            Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        transform.position = new Vector3(
            startingPosition.x,
            newY,
            startingPosition.z
        );

        // Rotate around the world Y axis.
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.World
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        if (other.CompareTag("Player") ||
            other.transform.root.CompareTag("Player"))
        {
            collected = true;

            Debug.Log("Completion book collected!");

            Time.timeScale = 1f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SceneManager.LoadScene(completionScene);
        }
    }
}
