using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromDungeon.Players
{
    /// <summary>
    /// On-screen info of the player at this computer: messages, items, map, battery and stamina.
    /// Belongs to the scene, not to a player object, because every player has an object but only one has the screen.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private TextMeshProUGUI _inventoryText;
        [SerializeField] private GameObject _mapPanel;
        [SerializeField] private Slider _batterySlider;
        [SerializeField] private Slider _staminaSlider;

        private float _messageTimeLeft;
        private string _status = "";

        private void Awake()
        {
            _messageText.text = "";
            _mapPanel.SetActive(false);
        }

        private void Update()
        {
            if (_messageTimeLeft <= 0f) return;

            _messageTimeLeft -= Time.deltaTime;
            if (_messageTimeLeft <= 0f) _messageText.text = _status;
        }

        /// <summary>A line that stays until it is changed. Messages cover it while they last.</summary>
        public void ShowStatus(string status)
        {
            if (status == _status) return;

            _status = status;
            if (_messageTimeLeft <= 0f) _messageText.text = status;
        }

        public void ShowMessage(string message, float seconds = 3f)
        {
            _messageText.text = message;
            _messageTimeLeft = seconds;
        }

        public void ShowItems(int batteries, int adrenaline, bool hasMap)
        {
            _inventoryText.text = $"Batteries: {batteries} \nAdrenaline: {adrenaline} \nMap: {(hasMap ? "Yes" : "No")}";
        }

        public void ToggleMap() => _mapPanel.SetActive(!_mapPanel.activeSelf);

        public void ShowBattery(float charge, float maxCharge)
        {
            _batterySlider.maxValue = maxCharge;
            _batterySlider.value = charge;
        }

        public void ShowStamina(float stamina, float maxStamina)
        {
            _staminaSlider.maxValue = maxStamina;
            _staminaSlider.value = stamina;
        }
    }
}
