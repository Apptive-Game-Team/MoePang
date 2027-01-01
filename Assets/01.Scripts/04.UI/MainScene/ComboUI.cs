using _01.Scripts._00.Manager;
using _01.Scripts._10.System.Combo;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

namespace _01.Scripts._04.UI.MainScene
{
    public class ComboUI : MonoBehaviour
    {
        [SerializeField] private Button comboOrderButton;
        [SerializeField] private GameObject comboUIPrefab;
        [SerializeField] private GameObject content;
        [SerializeField] private GameObject upgradeUI;
        [SerializeField] private List<Combo> combos;

        private bool _isComboOrdering;
        
        private void Awake()
        {
            InitialSetting();
        }

        private void InitialSetting()
        {
            // 콤보 버튼 UI 설정
            CanvasGroup scrollRectCG = content.transform.parent.parent.GetComponent<CanvasGroup>();
            ScrollRect scrollRect = content.transform.parent.parent.GetComponent<ScrollRect>();
            int correctionValue = 0;

            SortComboSequence();
            
            foreach (var (type,idx) in GameManager.Instance.comboData.comboSequence.Select((value, index) => (value, index)))
            {
                Combo combo = combos.Find(c => c.info.comboType == type);

                StageType stageType = GetStageTypeWithHabitat(combo.info.comboType);
                
                // if (GameManager.Instance.playData.MaxStages[stageType] < 5)
                // {
                //     correctionValue++;
                //     continue;
                // }
                
                GameObject comboUI = Instantiate(comboUIPrefab, content.transform);
                ComboUIObject obj = comboUI.GetComponent<ComboUIObject>();
                var comboLevels = GameManager.Instance.comboData.ComboLevels;
                
                obj.Initialize(this);
                obj.habitat = type;
                
                TextMeshProUGUI comboOrder = comboUI.transform.GetChild(0).GetComponentInChildren<TextMeshProUGUI>();
                Image comboImage = comboUI.transform.GetChild(2).GetComponent<Image>();
                TextMeshProUGUI comboLevel = comboUI.transform.GetChild(3).GetComponent<TextMeshProUGUI>();
                TextMeshProUGUI comboDescription = comboUI.transform.GetChild(4).GetComponent<TextMeshProUGUI>();
                Button comboUpgradeButton =  comboUI.transform.GetChild(5).GetComponent<Button>();
                TextMeshProUGUI upgradeText = comboUpgradeButton.GetComponentInChildren<TextMeshProUGUI>();
                
                comboOrder.text = (idx + 1 - correctionValue).ToString();
                comboImage.sprite = combo.info.comboImage;
                comboLevel.text = $"{LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "Lv")}{comboLevels[type]}";
                comboDescription.text = combo.DynamicDescription();
                if (comboLevels[type] == combo.info.ComboMaxLevel)
                {
                    comboUpgradeButton.interactable = false;
                    upgradeText.text = "Level Max";
                }
                comboUpgradeButton.onClick.AddListener(() =>
                {
                    if (comboLevels[type] < combo.info.ComboMaxLevel)
                    {
                        if (!GoldManager.Instance.TrySpendDia(comboLevels[type] * 100))
                        {
                            return;
                        }
                        SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
                        SetComboUpgradePopupText(type, comboLevels[type], comboLevels[type] * 100);
                        upgradeUI.transform.GetChild(0).GetComponent<Button>().onClick.RemoveAllListeners();
                        upgradeUI.transform.GetChild(0).GetComponent<Button>().onClick.AddListener(() =>
                        {
                            Audio.PlayConfirm();
                            GoldManager.Instance.AdjustDia(-comboLevels[type] * 100);
                            SoundManager.Instance.PlaySFX(SFX.SFX12_PurChase);
                            combo.UpgradeCombo();
                            GameManager.Instance.SaveGoldData();
                            GameManager.Instance.SaveComboData();
                            upgradeUI.SetActive(false);
                            
                            comboLevel.text = $"{LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "Lv")}{comboLevels[type]}";
                            comboDescription.text = combo.DynamicDescription();
                        
                            if (comboLevels[type] == combo.info.ComboMaxLevel)
                            {
                                comboUpgradeButton.interactable = false;
                                upgradeText.text = "Level Max";
                            }
                            
                            scrollRectCG.interactable = true;
                            scrollRectCG.blocksRaycasts = true;
                            scrollRect.enabled = true;
                        });
                        
                        scrollRect.enabled = false;
                        scrollRectCG.interactable = false;
                        scrollRectCG.blocksRaycasts = false;
                        upgradeUI.SetActive(true);
                    }
                });
            }
            
            upgradeUI.transform.GetChild(1).GetComponent<Button>().onClick.AddListener(() =>
            {
                Audio.PlayCancel();
                upgradeUI.SetActive(false);
                scrollRectCG.interactable = true;
                scrollRectCG.blocksRaycasts = true;
                scrollRect.enabled = true;
            });
            
            // 콤보 정렬 버튼 설정
            comboOrderButton.onClick.AddListener(() =>
            {
                _isComboOrdering = !_isComboOrdering;
                
                SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
                comboOrderButton.GetComponentInChildren<TextMeshProUGUI>().text =
                    LocalizationSettings.StringDatabase.GetLocalizedString(
                        "LocalizationDataTable",
                        _isComboOrdering ? "05ComboSortComplete" : "05ComboSort");
                foreach (ComboUIObject ui in content.transform.GetComponentsInChildren<ComboUIObject>())
                {
                    ui.transform.GetChild(5).GetComponent<Button>().interactable = !_isComboOrdering;
                    ui.transform.GetChild(1).gameObject.SetActive(_isComboOrdering);
                }

                if (!_isComboOrdering)
                {
                    GameManager.Instance.SaveComboData();
                }
            });
        }
        
        private void SortComboSequence()
        {
            List<Habitat> visible = new();
            List<Habitat> hidden = new();

            foreach (Habitat habitat in GameManager.Instance.comboData.comboSequence)
            {
                StageType stageType = GetStageTypeWithHabitat(habitat);

                if (GameManager.Instance.playData.MaxStages[stageType] >= 5)
                {
                    visible.Add(habitat);
                }
                else
                {
                    hidden.Add(habitat);
                }
            }

            GameManager.Instance.comboData.comboSequence =
                visible.Concat(hidden).ToList();
        }
        
        public void OnOrderChanged()
        {
            List<ComboUIObject> objs = content.transform.GetComponentsInChildren<ComboUIObject>().ToList();
            List<Habitat> list = objs.ConvertAll(c => c.habitat);

            for (int i = 0; i < list.Count; i++)
            {
                GameManager.Instance.comboData.comboSequence[i] = list[i];
                objs[i].gameObject.transform.GetChild(0).GetComponentInChildren<TextMeshProUGUI>().text = (i + 1).ToString();
            }
        }

        private StageType GetStageTypeWithHabitat(Habitat habitat)
        {
            return habitat switch
            {
                Habitat.Meadow => StageType.Meadow,
                Habitat.Ocean => StageType.Ocean,
                Habitat.Desert => StageType.Desert,
                Habitat.Forest => StageType.Forest,
                Habitat.Polar => StageType.Polar,
                _ => throw new ArgumentOutOfRangeException(nameof(habitat), habitat, null)
            };
        }

        private void SetComboUpgradePopupText(Habitat habitat, int currentLevel, int price)
        {
            TextMeshProUGUI nameText = GetPopupText("NameText", 0);
            TextMeshProUGUI costText = GetPopupText("CostText", 0);

            nameText.text = LocalizationSettings.StringDatabase.GetLocalizedString(
                "LocalizationDataTable",
                GetComboUpgradeTitleKey(habitat));

            costText.text = GetComboUpgradeCostText(currentLevel, price);
        }

        private TextMeshProUGUI GetPopupText(string childName, int fallbackChildIndex)
        {
            Transform child = upgradeUI.transform.Find(childName);

            if (child != null && child.TryGetComponent(out TextMeshProUGUI text))
            {
                return text;
            }

            return upgradeUI.transform.GetChild(fallbackChildIndex).GetComponent<TextMeshProUGUI>();
        }

        private string GetComboUpgradeCostText(int currentLevel, int price)
        {
            string levelText = LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "Lv");
            string usedDiaText = LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "UsedDia");
            string diaText = LocalizationSettings.StringDatabase.GetLocalizedString("LocalizationDataTable", "05Dia");

            return $"{levelText}{currentLevel} => {levelText}{currentLevel + 1}\n" +
                   $"{usedDiaText} {price}{diaText}";
        }

        private string GetComboUpgradeTitleKey(Habitat habitat)
        {
            return habitat switch
            {
                Habitat.Meadow => "MeadowComboUpgrade",
                Habitat.Ocean => "OceanComboUpgrade",
                Habitat.Desert => "DesertComboUpgrade",
                Habitat.Forest => "ForestComboUpgrade",
                Habitat.Polar => "PolarComboUpgrade",
                _ => throw new ArgumentOutOfRangeException(nameof(habitat), habitat, null)
            };
        }
    }
}
