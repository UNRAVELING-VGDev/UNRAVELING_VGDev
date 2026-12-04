using UnityEngine;

// Level 2 boss fight: when paranoia fills up, stops the fight and shows the game over screen
// (GameOverMenu listens to LoseState.onGameOver).
public class BossFightLoseState : MonoBehaviour
{
    [SerializeField] private ParanoiaMeter paranoia;
    [SerializeField] private CentipedeBoss boss;
    [SerializeField] private PlayerControl player;
    [SerializeField] private LightBeamAdjustment beam;

    private bool over;

    private void Awake()
    {
        if (paranoia == null) paranoia = FindFirstObjectByType<ParanoiaMeter>();
        if (boss == null) boss = FindFirstObjectByType<CentipedeBoss>();
        if (player == null) player = FindFirstObjectByType<PlayerControl>();
        if (beam == null) beam = FindFirstObjectByType<LightBeamAdjustment>();
    }

    private void Update()
    {
        if (over || paranoia == null || !paranoia.IsMaxed) return;
        over = true;

        paranoia.recoveryPerSecond = 0f;

        if (boss != null)
        {
            boss.StopAllCoroutines();
            foreach (CentipedeAttack attack in boss.GetComponents<CentipedeAttack>())
                attack.enabled = false;
            boss.enabled = false;
        }
        // disabling the player also frees the cursor (PlayerControl.OnDisable)
        if (player != null) player.enabled = false;
        if (beam != null) beam.enabled = false;

        LoseState.RaiseGameOver();
    }
}
