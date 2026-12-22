using UnityEngine;
using UnityEngine.UI;

public class OptionButton : MonoBehaviour
{
    [SerializeField] private GameObject optionWindowPrefab;

    private GameObject optionWindow;
    public void OpenOptions()
    {
        if (optionWindow != null) return;
        SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
        optionWindow = Instantiate(optionWindowPrefab);

        if (this.gameObject != null)
        {
            //this.gameObject.transform.DOPunchScale(new Vector3(0.35f, 0.7f, 1f) * -0.2f, 0.2f).SetEase(Ease.InBack); dotween 임포트 필요
            this.gameObject.GetComponent<Button>().interactable = false;
            optionWindow.GetComponent<OptionWindow>().optionButton = this.gameObject.GetComponent<Button>();
        }

        optionWindow.GetComponent<OptionWindow>().Init();
    }
}
