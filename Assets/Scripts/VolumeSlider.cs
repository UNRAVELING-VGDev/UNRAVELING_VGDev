using UnityEngine;
using UnityEngine.UI;

// Put on a Slider (0..1) to control an FMOD bus volume, e.g. bus = "Music" controls bus:/Music.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [SerializeField] private string bus = "Music";

    private void Start()
    {
        Slider slider = GetComponent<Slider>();
        slider.SetValueWithoutNotify(AudioManager.instance.getBusVolume(bus));
        slider.onValueChanged.AddListener(value => AudioManager.instance.setBusVolume(bus, value));
    }
}
