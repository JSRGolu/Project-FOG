using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SliderController : MonoBehaviour
{
    public Slider slider;
    public TextMeshProUGUI valueText;
    public TextMeshProUGUI amountLeft;

    void Start()
    {
        UpdateSliderValue(slider.value);
        slider.onValueChanged.AddListener(UpdateSliderValue);
    }

    public void UpdateSliderValue(float value)
    {
        float amount = value * int.Parse(amountLeft.text);
        int showValue = (int)amount;
        valueText.text = showValue.ToString();
    }
}
