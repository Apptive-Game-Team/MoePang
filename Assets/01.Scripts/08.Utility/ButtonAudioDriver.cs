using UnityEngine;

internal sealed class ButtonAudioDriver : MonoBehaviour
{
    private void LateUpdate()
    {
        ButtonAudio.Tick();
    }
}