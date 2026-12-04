using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Plays animation clips on a model with smooth cross-fades, without needing an Animator Controller.
// Put it on the imported model (the object with the Animator), drag the model's clips into Clips.
// Other scripts call Play("Idle"), Play("Dash") etc. Clip names default to the part after the last '|'
// in the clip's name (e.g. "HallMonitor|Idle" -> "Idle").
[RequireComponent(typeof(Animator))]
public class ModelAnimator : MonoBehaviour
{
    [System.Serializable]
    public class Clip
    {
        public string name;
        public AnimationClip clip;
        public bool loop = true;
        [Min(0.01f)] public float speed = 1f;
    }

    [SerializeField] private Clip[] clips;
    [SerializeField] private string startClip = "Idle";
    [SerializeField] private float defaultFade = 0.15f;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable[] playables;
    private float[] weights;
    private int current = -1;
    private float fadeSpeed = 10f;

    public string Current => current >= 0 ? clips[current].name : null;

    private void Awake()
    {
        if (clips == null) clips = new Clip[0];
        foreach (Clip c in clips)
        {
            if (string.IsNullOrEmpty(c.name) && c.clip != null)
            {
                string n = c.clip.name;
                int bar = n.LastIndexOf('|');
                c.name = bar >= 0 ? n.Substring(bar + 1) : n;
            }
        }

        Animator animator = GetComponent<Animator>();
        animator.applyRootMotion = false;

        graph = PlayableGraph.Create(name + " ModelAnimator");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(graph, clips.Length);
        playables = new AnimationClipPlayable[clips.Length];
        weights = new float[clips.Length];

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].clip == null) continue;
            playables[i] = AnimationClipPlayable.Create(graph, clips[i].clip);
            playables[i].SetSpeed(clips[i].speed);
            graph.Connect(playables[i], 0, mixer, i);
            mixer.SetInputWeight(i, 0f);
        }

        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Animation", animator);
        output.SetSourcePlayable(mixer);
        graph.Play();

        if (!string.IsNullOrEmpty(startClip))
            Play(startClip, 0f);
    }

    // fade: seconds to blend in (negative = default). restart: start the clip over even if it's already playing.
    public void Play(string clipName, float fade = -1f, bool restart = false, float startTime = 0f)
    {
        int index = IndexOf(clipName);
        if (index < 0)
        {
            Debug.LogWarning($"ModelAnimator: no clip named '{clipName}' on {name}.", this);
            return;
        }
        if (index == current && !restart) return;

        if (index != current || restart)
            playables[index].SetTime(startTime);
        current = index;

        if (fade < 0f) fade = defaultFade;
        fadeSpeed = fade > 0.0001f ? 1f / fade : 1000f;
    }

    public bool Has(string clipName) => IndexOf(clipName) >= 0;

    public float Length(string clipName)
    {
        int i = IndexOf(clipName);
        return i >= 0 ? clips[i].clip.length / clips[i].speed : 0f;
    }

    // true once a non-looping clip has reached its end
    public bool IsFinished(string clipName)
    {
        int i = IndexOf(clipName);
        return i >= 0 && !clips[i].loop && playables[i].GetTime() >= clips[i].clip.length;
    }

    private int IndexOf(string clipName)
    {
        for (int i = 0; i < clips.Length; i++)
            if (clips[i].clip != null && clips[i].name == clipName) return i;
        return -1;
    }

    private void Update()
    {
        if (!graph.IsValid()) return;

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].clip == null) continue;

            float target = i == current ? 1f : 0f;
            weights[i] = Mathf.MoveTowards(weights[i], target, fadeSpeed * Time.deltaTime);
            mixer.SetInputWeight(i, weights[i]);

            double length = clips[i].clip.length;
            double t = playables[i].GetTime();
            if (clips[i].loop && length > 0 && t > length)
                playables[i].SetTime(t % length);
            else if (!clips[i].loop && t > length)
                playables[i].SetTime(length);   // hold the last frame
        }
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
