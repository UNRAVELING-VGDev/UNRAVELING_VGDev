using UnityEngine;

// When the paranoia bar fills, switches off everything in stopOnLose (and stops its coroutines)
// and shows the game over screen (GameOverMenu listens to LoseState.onGameOver).
public class ParanoiaLoseState : MonoBehaviour
{
    [SerializeField] private ParanoiaMeter paranoia;
    [SerializeField] private MonoBehaviour[] stopOnLose;

    private bool over;

    private void Update()
    {
        if (over || paranoia == null || !paranoia.IsMaxed) return;
        over = true;

        foreach (MonoBehaviour behaviour in stopOnLose)
        {
            if (behaviour == null) continue;
            behaviour.StopAllCoroutines();
            behaviour.enabled = false;
        }

        LoseState.RaiseGameOver();
    }
}
