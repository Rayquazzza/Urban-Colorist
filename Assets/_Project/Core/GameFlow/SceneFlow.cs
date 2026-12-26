using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneFlow : MonoBehaviour
{
    [SerializeField] private string _bootstrapScene = "Bootstrap";
    [SerializeField] private string _titleScreen = "TitleScreen";

    private void Start()
    {
        if (SceneManager.GetActiveScene().name == _bootstrapScene) SceneManager.LoadScene(_titleScreen);
    }
}
