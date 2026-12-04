using UnityEngine;

// Put this on a trigger collider where the library ends: walking into it plays the L3_End cutscene.
// A different win condition can call Win() instead.
public class LibraryComplete : MonoBehaviour
{
    [SerializeField] private string nextScene = "MainMenu";

    private bool won = false;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<LibraryPlayer>() != null) Win();
    }

    public void Win()
    {
        if (won) return;
        won = true;

        AudioManager.instance.stopEvent("level03_music");
        CutsceneManager.Play("L3_End", nextScene);
    }
}
