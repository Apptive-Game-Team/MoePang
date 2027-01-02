using _01.Scripts._00.Manager;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace _01.Scripts._06.Shop
{
    public class ItemUI : MonoBehaviour
    {
        [SerializeField] private ItemData itemData;
        private GameObject _upgradePopup;
        private int _buyCount = 1;
        private ItemInfo _selectedInfo;
        private ItemObject _selectedItem;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _unitPriceText;
        private TextMeshProUGUI _countText;
        private TextMeshProUGUI _totalPriceText;
        private Button _plusButton;
        private Button _minusButton;
        private Button _confirmButton;
        private Button _cancelButton;
        

        private void Awake()
        {
            _upgradePopup = transform.parent.transform.Find("ItemBuyPopup").gameObject;
            
            _titleText = _upgradePopup.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            _unitPriceText = _upgradePopup.transform.GetChild(1).GetComponent<TextMeshProUGUI>();
            _countText = _upgradePopup.transform.GetChild(2).GetComponent<TextMeshProUGUI>();
            _totalPriceText = _upgradePopup.transform.GetChild(3).GetComponent<TextMeshProUGUI>();
          
            _plusButton = _upgradePopup.transform.GetChild(4).GetComponent<Button>();
            _minusButton = _upgradePopup.transform.GetChild(5).GetComponent<Button>();
            _confirmButton = _upgradePopup.transform.GetChild(6).GetComponent<Button>();
            _cancelButton = _upgradePopup.transform.GetChild(7).GetComponent<Button>();
            
            _minusButton.onClick.AddListener(() => ChangeBuyCount(-1));
            _plusButton.onClick.AddListener(() => ChangeBuyCount(1));
            _cancelButton.onClick.AddListener(() =>
            {
                Audio.PlayCancel();
                ClosePopup();
            });
            _confirmButton.onClick.AddListener(BuySelectedItem);
            InitialSetting();
        }

        private void InitialSetting()
        {
            List<ItemObject> items = new(transform.GetComponentsInChildren<ItemObject>());

            foreach (ItemObject item in items)
            {
                ItemInfo info = itemData.items.Find(i => i.type == item.type);
                Button itemButton = item.transform.GetComponentInChildren<Button>();
                
                item.Init(info);
                item.UpdateAmount();
                itemButton.interactable = IsItemUnlockedForPurchase(item.type);
                
                ItemObject currentItem = item;
                ItemInfo currentInfo = info;

                itemButton.onClick.AddListener(() =>
                {
                    OpenBuyPopup(currentItem, currentInfo);
                });
            }
        }
        
        private void OpenBuyPopup(ItemObject item, ItemInfo info)
            {
                if (!IsItemUnlockedForPurchase(item.type))
                    return;

                int availableBuyCount = GetAvailableBuyCount(item.type, info.price);
                
                if (availableBuyCount <= 0)
                    return;

                SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);

                _selectedItem = item;
                _selectedInfo = info;
                _buyCount = Mathf.Clamp(1, 1, availableBuyCount);

                RefreshPopupText();
                _upgradePopup.SetActive(true);
            }
            
            private void ChangeBuyCount(int amount)
            {
                if (_selectedInfo == null)
                    return;

                SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);

                int limit = GetAvailableBuyCount(_selectedItem.type, _selectedInfo.price);

                if (limit <= 0)
                {
                    ClosePopup();
                    return;
                }

                _buyCount = Mathf.Clamp(_buyCount + amount, 1, limit);

                RefreshPopupText();
            }

            private void RefreshPopupText()
            {
                int totalPrice = _selectedInfo.price * _buyCount;
                string itemName = GetItemName(_selectedInfo.type);
                string buyFormat = LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "07ItemBuyConfirm");
                string goldUnitText = LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "07G");
                _titleText.text = string.Format(buyFormat, itemName);
                _unitPriceText.text = _selectedInfo.price + goldUnitText;
                _countText.text = _buyCount.ToString();
                _totalPriceText.text = totalPrice + goldUnitText;
            }

            private string GetItemName(ItemType itemType)
            {
                string key = itemType switch
                {
                    ItemType.Joker => "07Joker",
                    ItemType.DestroyObstacle => "07Pure",
                    ItemType.CreateLineBomb => "07Support",
                    ItemType.RaiseSpawnProb => "07Potion",
                    _ => itemType.ToString()
                };

                return LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", key);
            }

            private void BuySelectedItem()
            {
                if (_selectedInfo == null || _selectedItem == null)
                    return;

                int availableBuyCount = GetAvailableBuyCount(_selectedItem.type, _selectedInfo.price);

                if (availableBuyCount <= 0)
                    return;

                _buyCount = Mathf.Clamp(_buyCount, 1, availableBuyCount);

                int totalPrice = _selectedInfo.price * _buyCount;

                if (availableBuyCount <= 0 || !GoldManager.Instance.TrySpendGold(totalPrice))
                    return;

                Audio.PlayConfirm();
                GoldManager.Instance.AdjustGold(-totalPrice);
                SoundManager.Instance.PlaySFX(SFX.SFX12_PurChase);

                GameManager.Instance.itemData.ItemAmounts[_selectedItem.type] += _buyCount;
                GameManager.Instance.SaveItemData();

                _selectedItem.UpdateAmount();

                ClosePopup();
            }

            private int GetAvailableBuyCount(ItemType itemType, int price)
            {
                int affordableCount = GoldManager.Instance.Gold / Mathf.Max(1, price);

                return Mathf.Max(0, affordableCount);
            }

            private bool IsItemUnlockedForPurchase(ItemType itemType)
            {
                return itemType != ItemType.RaiseSpawnProb ||
                       HabitatManager.Instance != null &&
                       HabitatManager.Instance.AreAllFinalHabitatUnitsUnlocked();
            }

            private void ClosePopup()
            {
                _upgradePopup.SetActive(false);
            }
    }
}
