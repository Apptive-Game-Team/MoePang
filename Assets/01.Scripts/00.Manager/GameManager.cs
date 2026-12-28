using _01.Scripts._06.Shop;
using System;
using System.Collections.Generic;
using UnityEngine;
using _01.Scripts._11.HabitatMode;
using _01.Scripts._08.Utility;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using _01.Scripts._12.Backend;
using Newtonsoft.Json;
using Supabase.Postgrest.Responses;
using System.Collections;
using UnityEngine.Networking;
using UnityEngine.Serialization;

namespace _01.Scripts._00.Manager
{
    public interface IConvertable
    {
        public void BeforeSave();
        public void AfterLoad();
    }

    public enum StageType
    {
        Normal,
        Meadow,
        Ocean,
        Desert,
        Forest,
        Polar,
    }
    
    [Serializable]
    public class PlayData : IConvertable
    {
        public int goldAmount;
        public int diaAmount;
        
        public Dictionary<StageType, int> MaxStages = new();
        [SerializeField] private List<StageType> clearedStageKeys;
        [SerializeField] private List<int> clearedStageValues;

        public Dictionary<StageType, Dictionary<int, StageData>> StageData = new();
        [SerializeField] private List<StageType> stageTypeKeys;
        [SerializeField] private List<StageDataList> stageTypeValues;

        public List<int> selectedStage = new();

        public PlayData()
        {
            foreach (StageType type in Enum.GetValues(typeof(StageType)))
            {
                MaxStages[type] = 0;
                StageData[type] = new Dictionary<int, StageData>();
                selectedStage.Add(0);
            }
        }

        public void BeforeSave()
        {
            GameManager.DictionaryToLists(
                MaxStages,
                out clearedStageKeys,
                out clearedStageValues
            );
            
            stageTypeKeys = new List<StageType>();
            stageTypeValues = new List<StageDataList>();

            foreach (KeyValuePair<StageType, Dictionary<int, StageData>> pair in StageData)
            {
                stageTypeKeys.Add(pair.Key);

                stageTypeValues.Add(new StageDataList
                {
                    stages = new List<StageData>(pair.Value.Values)
                });
            }
        }

        public void AfterLoad()
        {
            MaxStages = GameManager.ListsToDictionary(
                clearedStageKeys,
                clearedStageValues
            );
            
            StageData = new Dictionary<StageType, Dictionary<int, StageData>>();

            for (int i = 0; i < stageTypeKeys.Count; i++)
            {
                Dictionary<int, StageData> stageDict = new();

                foreach (StageData stage in stageTypeValues[i].stages)
                {
                    stageDict[stage.stageNum - 1] = stage;
                }

                StageData[stageTypeKeys[i]] = stageDict;
            }
            
            foreach (StageType type in Enum.GetValues(typeof(StageType)))
            {
                MaxStages.TryAdd(type, 0);

                if (!StageData.ContainsKey(type))
                {
                    StageData[type] = new Dictionary<int, StageData>();
                }
            }
        }
    }

    [Serializable]
    public class StageDataList
    {
        public List<StageData> stages = new();
    }
    
    [Serializable]
    public class StageData
    {
        public int stageNum;
        public float minUsedTime;
        public int minUsedTile;
        public int maxUsedTile;
    }


    [Serializable]
    public class UnitData : IConvertable
    {
        public Dictionary<FriendlyUnitData, bool> UnlockedUnits = new();
        public Dictionary<FriendlyUnitData, int> UnitLevels = new();
        
        [SerializeField] private List<FriendlyUnitData> unitKeys;
        [SerializeField] private List<bool> unitValues;
        [SerializeField] private List<FriendlyUnitData> unitLevelKeys;
        [SerializeField] private List<int> unitLevelValues;

        public UnitData() { }

        public UnitData(FriendlyUnitList unitList)
        {
            UnlockedUnits.Clear();
            
            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                List<FriendlyUnitData> units = unitList.GetUnits(habitat);
                if (units == null) continue;

                foreach (FriendlyUnitData unit in units)
                {
                    UnlockedUnits[unit] = false;
                    UnitLevels[unit] = Mathf.Max(1, Mathf.RoundToInt(unit.BaseUnitLevel));
                }

                if (units.Count > 0)
                {
                    UnlockedUnits[units[0]] = true;
                }
            }

            BeforeSave();
        }
        
        // Dict <-> List
        public void BeforeSave()
        {
            GameManager.DictionaryToLists(UnlockedUnits, out unitKeys, out unitValues);
            GameManager.DictionaryToLists(UnitLevels, out unitLevelKeys, out unitLevelValues);
        }

        public void AfterLoad()
        {
            UnlockedUnits = GameManager.ListsToDictionary(unitKeys, unitValues);
            UnitLevels = GameManager.ListsToDictionary(unitLevelKeys, unitLevelValues);

            foreach (var unit in UnlockedUnits.Keys)
            {
                if (!UnitLevels.ContainsKey(unit))
                {
                    UnitLevels[unit] = Mathf.Max(1, Mathf.RoundToInt(unit.BaseUnitLevel));
                }
            }
        }

        public int GetUnitLevel(FriendlyUnitData unit)
        {
            if (unit == null)
            {
                return 1;
            }

            if (!UnitLevels.TryGetValue(unit, out int level))
            {
                level = Mathf.Max(1, Mathf.RoundToInt(unit.BaseUnitLevel));
                UnitLevels[unit] = level;
            }

            return level;
        }

        public void IncreaseUnitLevel(FriendlyUnitData unit)
        {
            if (unit == null)
            {
                return;
            }

            UnitLevels[unit] = GetUnitLevel(unit) + 1;
        }
    }

    [Serializable]
    public class CastleData
    {
        public int castleLevel = 1;
    }

    [Serializable]
    public class ItemData : IConvertable
    {
        public Dictionary<ItemType, int> ItemAmounts = new();

        [SerializeField] private List<ItemType> items;
        [SerializeField] private List<int> amounts;

        public ItemData()
        {
            ItemAmounts.Clear();

            foreach (ItemType itemType in Enum.GetValues(typeof(ItemType)))
            {
                ItemAmounts.Add(itemType, 0);
            }
        }

        public void BeforeSave()
        {
            GameManager.DictionaryToLists(ItemAmounts, out items, out amounts);
        }

        public void AfterLoad()
        {
            ItemAmounts = GameManager.ListsToDictionary(items, amounts);
        }
    }
    
    [Serializable]
    public class ComboData : IConvertable
    {
        public List<Habitat> comboSequence = new()
        {
            Habitat.Meadow,
            Habitat.Ocean,
            Habitat.Desert,
            Habitat.Forest,
            Habitat.Polar
        };
        
        public Dictionary<Habitat, int> ComboLevels = new();

        [SerializeField] private List<Habitat> combos;
        [SerializeField] private List<int> levels;

        public ComboData()
        {
            ComboLevels.Clear();

            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                ComboLevels.Add(habitat, 1);
            }
        }
        
        public void BeforeSave()
        {
            GameManager.DictionaryToLists(ComboLevels, out combos, out levels);
        }

        public void AfterLoad()
        {
            ComboLevels = GameManager.ListsToDictionary(combos, levels);
        }
    }

    [Serializable]
    public class GameData
    {
        public SoundData soundData;
        public LanguageData languageData;
        public bool cameraLockEnabled = true;
    }

    [Serializable]
    public class SoundData
    {
        public float masterVolume = 0.5f;
        public float bgmVolume = 0.5f;
        public float sfxVolume = 0.5f;
    }

    [Serializable]
    public class LanguageData
    {
        public int languageIndex;
    }

    [Serializable]
    public class LocalProfileData
    {
        public int avatarId;
        public string nickname = "localPlayer";
    }

    [Serializable]
    public class StaminaData : ISerializationCallbackReceiver
    {
        public int stamina = StaminaRules.MaxStamina;
        public int additionalStamina;
        public DateTime lastSavedDateTime;

        [SerializeField] private string lastSavedUtc;

        public int Total => (int)Math.Min(int.MaxValue, Math.Max(0L, stamina) + Math.Max(0L, additionalStamina));

        public void OnBeforeSerialize() => lastSavedUtc = lastSavedDateTime == DateTime.MinValue
            ? null : StaminaRules.ToUtc(lastSavedDateTime).ToString("O");

        public void OnAfterDeserialize()
        {
            if (DateTime.TryParse(lastSavedUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                lastSavedDateTime = StaminaRules.ToUtc(parsed);
            }
        }
    }

    public class GameManager : SingletonObject<GameManager>
    {
        [SerializeField] private FriendlyUnitList unitList;
        [SerializeField] private Material sceneFadeMaterial;
        [SerializeField] private Texture2D sceneFadeParticleAtlas;

        internal Material SceneFadeMaterial => sceneFadeMaterial;
        internal Texture2D SceneFadeParticleAtlas => sceneFadeParticleAtlas;
        
        public PlayData playData;
        public CastleData castleData;
        public UnitData unitData;
        public ItemData itemData;
        public ComboData comboData;
        public GameData gameData;
        public StaminaData staminaData;
        public LocalProfileData localProfileData;
        
        private AuthRepository _authRepository;
        public bool isLoggedIn = true;
        private SupabaseDataRepository _supabaseDataRepository;

        private bool _useSupabase;
        private bool _dataLoaded;
        public bool IsDataLoaded => _dataLoaded;
#if UNITY_EDITOR
        public SupabaseDataRepository StageTestRepository => _useSupabase && IsDataLoaded ? _supabaseDataRepository : null;

        public void ApplyStageTestProgress(PlayerProgressModel progress)
        {
            playData.MaxStages[StageType.Normal] = progress.MaxStage;
            playData.selectedStage[(int)StageType.Normal] = progress.SelectedStage;

            StageManager stageManager = StageManager.Instance;
            if (stageManager != null)
            {
                stageManager.SetMaxStage(progress.MaxStage);
                stageManager.SetStage(progress.SelectedStage);
            }

            MainButtonManager lobby = FindFirstObjectByType<MainButtonManager>();
            if (lobby != null)
            {
                lobby.RefreshStageUI();
            }
        }
#endif
        internal int SavedNormalStage => playData?.selectedStage is { Count: > 0 } stages
            ? stages[(int)StageType.Normal]
            : 0;
        private readonly System.Threading.SemaphoreSlim _staminaSaveLock = new(1, 1);

        public bool isTestMode;
#if UNITY_EDITOR
        private bool _isStageProgressTestBattle;
        public bool SuppressStageClearProgress => isTestMode || _isStageProgressTestBattle;
#else
        public bool SuppressStageClearProgress => isTestMode;
#endif
        public Sprite googleAvatarSprite;
        [Tooltip("스테이지 진입 시 매치/전투 튜토리얼을 활성화합니다.")]
        [FormerlySerializedAs("isTutorial")]
        [SerializeField] private bool isMatchTutorial;
        [Tooltip("메인 화면, 동물 정보, 상점의 UI 튜토리얼을 활성화합니다.")]
        [SerializeField] private bool isUiTutorial;
        public bool IsMatchTutorial => isMatchTutorial;
        public bool IsUiTutorial => isUiTutorial;

        public void CompleteMatchTutorial()
        {
            isMatchTutorial = false;
        }

        public void CompleteUiTutorial()
        {
            isUiTutorial = false;
            HabitatManager.Instance?.EndTutorialUnlockPreview();
        }

        protected override void Awake()
        {
            base.Awake();

            _authRepository = new AuthRepository();
            _supabaseDataRepository = new SupabaseDataRepository();
            
            playData = new PlayData();
            castleData = new CastleData();
            unitData = new UnitData(unitList);
            itemData = new ItemData();
            comboData = new ComboData();
            gameData = new GameData();
            staminaData = new StaminaData();
            localProfileData = new LocalProfileData();
        }

        private void Start()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            PlayBGMForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            if (mode == LoadSceneMode.Single)
            {
                _isStageProgressTestBattle = IsStageProgressTestBattle(scene);
            }
#endif
            PlayBGMForScene(scene.name);
        }

#if UNITY_EDITOR
        private bool IsStageProgressTestBattle(Scene scene)
        {
            if (scene.name != SceneInfo.GetSceneName(SceneType.MatchAndBattle) || !isLoggedIn ||
                (HabitatModeManager.Instance != null && HabitatModeManager.Instance.IsHabitatBattle))
            {
                return false;
            }

            SupabaseManager manager = SupabaseManager.Instance;
            string account = manager != null ? manager.Client?.Auth.CurrentUser?.Id : null;
            if (string.IsNullOrEmpty(account) || account != StageProgressTestSnapshot.RegisteredAccount)
            {
                return false;
            }

            StageManager stageManager = StageManager.Instance;
            if (stageManager == null)
            {
                return false;
            }

            try
            {
                return StageProgressTestSnapshot.Load(account)?.IncludesStage(stageManager.CurrentStage) == true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"테스트 해금 기록을 읽을 수 없어 이번 전투 결과를 저장하지 않습니다. ({exception.GetType().Name})", this);
                return true;
            }
        }
#endif
        
        public async Task LoadData()
        {
            if (isLoggedIn)
            {
                try
                {
                    _useSupabase = true;

                    await _supabaseDataRepository.LoadAllData(
                        playData,
                        castleData,
                        unitData,
                        itemData,
                        comboData,
                        staminaData,
                        unitList
                    );

                    LoadGoogleAvatarSprite();

                    Debug.Log("Game data loaded from Supabase.");
                }
                catch (Exception e)
                {
                    Debug.LogError(
                        $"Supabase data load failed.\n{e}\n" +
                        "Fallback to local save."
                    );

                    _useSupabase = false;

                    LoadLocalData();
                }
            }
            else
            {
                _useSupabase = false;

                LoadLocalData();
            }

            StageManager stageManager = StageManager.Instance;
            if (stageManager != null)
            {
                stageManager.SetStage(SavedNormalStage);
                stageManager.SetMaxStage(playData.MaxStages.GetValueOrDefault(StageType.Normal, 0));
            }

            _dataLoaded = true;
        }

        internal async Task SaveStageSelection(StageType stageType, int stage)
        {
            int index = (int)stageType;
            if (!_dataLoaded || isTestMode || playData.selectedStage == null || index < 0 || index >= playData.selectedStage.Count)
            {
                return;
            }

            playData.selectedStage[index] = stage;

            try
            {
                if (isLoggedIn)
                {
                    await _supabaseDataRepository.SaveSelectedStage(playData, stageType, stage);
                }
                else
                {
                    SaveLoadManager.Instance.SaveData(playData, "PlayData");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Could not save the selected {stageType} stage.\n{e}");
            }
        }
        
        private void LoadLocalData()
        {
            SaveLoadManager.Instance.LoadData(
                playData,
                "PlayData"
            );

            SaveLoadManager.Instance.LoadData(
                castleData,
                "CastleData"
            );

            SaveLoadManager.Instance.LoadData(
                unitData,
                "UnitData"
            );

            SaveLoadManager.Instance.LoadData(
                itemData,
                "ItemData"
            );

            SaveLoadManager.Instance.LoadData(
                comboData,
                "ComboData"
            );

            SaveLoadManager.Instance.LoadData(
                gameData,
                "GameData"
            );
            
            SaveLoadManager.Instance.LoadData(
                staminaData,
                "StaminaData");

            SaveLoadManager.Instance.LoadData(
                localProfileData,
                "LocalProfileData");

            Debug.Log("Game data loaded from local JSON.");
        }

        public async Task<bool> HasInitialGameData()
        {
            return await _supabaseDataRepository.HasInitialGameData();
        }
        
        public async Task<bool> MigrateLocalDataToSupabase(bool forceMigrate = false)
        {
            if (!_dataLoaded)
            {
                Debug.LogError("Game data has not been loaded.");
                return false;
            }

            if (!_authRepository.IsLoggedIn())
            {
                Debug.LogError("Supabase user is not logged in.");
                return false;
            }

            if (_useSupabase)
            {
                Debug.LogWarning("Supabase mode is already enabled.");
                return false;
            }

            try
            {
                if (!forceMigrate)
                {
                    bool hasCloudData = await HasInitialGameData();

                    if (hasCloudData)
                    {
                        Debug.LogWarning("Cloud game data already exists. Migration cancelled.");

                        return false;
                    }
                }
                
                await _supabaseDataRepository.SavePlayData(playData);

                await _supabaseDataRepository.SaveCastleData(
                    castleData,
                    playData
                );

                await _supabaseDataRepository.SaveUnitData(
                    unitData,
                    playData
                );

                await _supabaseDataRepository.SaveItemData(
                    itemData,
                    playData
                );

                await _supabaseDataRepository.SaveComboData(comboData);

                await _supabaseDataRepository.SaveStaminaData(staminaData);
                
                _useSupabase = true;

                Debug.Log("Local game data migration completed.");

                return true;
            }
            catch (Exception e)
            {
                _useSupabase = false;

                Debug.LogError(
                    $"Local game data migration failed.\n{e}"
                );

                return false;
            }
        }

        private void PlayBGMForScene(string sceneName)
        {
            if (sceneName == SceneInfo.GetSceneName(SceneType.MatchAndBattle))
            {
                PlayBattleBGM();
                return;
            }

            if (sceneName == SceneInfo.GetSceneName(SceneType.HabitatModeSelect))
            {
                SoundManager.Instance.PlayHabitatModeSelectBGM();
                return;
            }

            SoundManager.Instance.PlayTitleAndLobbyBGM();
        }

        public void PlayBattleBGM()
        {
            if (HabitatModeManager.Instance != null &&
                HabitatModeManager.Instance.IsHabitatBattle)
            {
                SoundManager.Instance.PlayHabitatModeBGM();
                return;
            }

            if (StageManager.Instance.IsHighHurdleStage())
            {
                SoundManager.Instance.PlayHighHurdleStageBGM();
                return;
            }

            if (StageManager.Instance.IsMiddleHurdleStage())
            {
                SoundManager.Instance.PlayMiddleHurdleStageBGM();
                return;
            }

            SoundManager.Instance.PlayInGameDefaultBGM();
        }
        
        public static void DictionaryToLists<TKey, TValue>(Dictionary<TKey, TValue> dict, out List<TKey> keys, out List<TValue> values)
        {
            keys = new List<TKey>();
            values = new List<TValue>();
    
            if (dict == null) return;

            foreach (var kvp in dict)
            {
                keys.Add(kvp.Key);
                values.Add(kvp.Value);
            }
        }

        public static Dictionary<TKey, TValue> ListsToDictionary<TKey, TValue>(List<TKey> keys, List<TValue> values)
        {
            var dict = new Dictionary<TKey, TValue>();
            if (keys == null || values == null) return dict;

            for (int i = 0; i < keys.Count; i++)
            {
                dict.Add(keys[i], values[i]);
            }
            return dict;
        }

        public async void SavePlayData()
        {
            if (SuppressStageClearProgress)
            {
                return;
            }

            StageManager stageManager = StageManager.Instance;
            GoldManager goldManager = GoldManager.Instance;
            
            float time = stageManager.CurrentTime;
            int usedTileCount = stageManager.UsedTileCount;

            playData.goldAmount = goldManager.Gold;
            playData.diaAmount = goldManager.Dia;

            StageType stageType;
            int currentStage;
            
            if (HabitatModeManager.Instance != null && HabitatModeManager.Instance.IsHabitatBattle)
            {
                HabitatMode mode = HabitatModeManager.Instance.HabitatMode;
                stageType = GetStageTypeWithHabitat(mode);
                playData.selectedStage[(int)stageType] = playData.MaxStages[stageType] == stageManager.CurrentHabitatStage ?
                    playData.MaxStages[stageType] + 1 : stageManager.CurrentHabitatStage;
                playData.MaxStages[stageType] = Mathf.Max(playData.MaxStages[stageType], stageManager.CurrentHabitatStage + 1);
                currentStage = stageManager.CurrentHabitatStage;
                stageManager.SetMaxHabitatStage(mode, Mathf.Max(stageManager.GetMaxHabitatStage(mode), stageManager.CurrentHabitatStage + 1));
            }
            else
            {
                stageType = StageType.Normal;
                playData.selectedStage[(int)stageType] = playData.MaxStages[stageType] == stageManager.CurrentStage ?
                    playData.MaxStages[stageType] + 1 : stageManager.CurrentStage;
                playData.MaxStages[stageType] = Mathf.Max(playData.MaxStages[stageType], stageManager.CurrentStage + 1);
                currentStage = stageManager.CurrentStage;
                stageManager.SetMaxStage(Mathf.Max(stageManager.MaxStage, stageManager.CurrentStage + 1));
            }
            
            if (!playData.StageData[stageType]
                    .TryGetValue(currentStage, out StageData stageData))
            {
                stageData = new StageData();
            }
            
            stageData.stageNum = currentStage + 1;
            stageData.maxUsedTile = Mathf.Max(stageData.maxUsedTile, usedTileCount);
            stageData.minUsedTile = stageData.minUsedTile == 0 ?
                usedTileCount : Mathf.Min(stageData.maxUsedTile, usedTileCount);
            stageData.minUsedTime = stageData.minUsedTime == 0 ?
                time : Mathf.Min(stageData.minUsedTime, time);
            
            playData.StageData[stageType][currentStage] = stageData;
            
            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SavePlayData(
                        playData
                    );

                    Debug.Log("PlayData saved to Supabase.");
                }
                else
                {
                    playData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        playData,
                        "PlayData"
                    );

                    Debug.Log("PlayData saved locally.");
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SavePlayData failed.\n{e}"
                );
            }
            
            if (StageManager.Instance != null)
            {
                StageManager.Instance.RefreshFromPlayData();
            }
        }
        
        public async void SaveCastleData()
        {
            playData.goldAmount = GoldManager.Instance.Gold;
            playData.diaAmount = GoldManager.Instance.Dia;

            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SaveCastleData(
                        castleData,
                        playData
                    );
                }
                else
                {
                    playData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        playData,
                        "PlayData"
                    );

                    SaveLoadManager.Instance.SaveData(
                        castleData,
                        "CastleData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveCastleData failed.\n{e}"
                );
            }
        }

        public async void SaveUnitData()
        {
            playData.goldAmount = GoldManager.Instance.Gold;
            playData.diaAmount = GoldManager.Instance.Dia;

            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SaveUnitData(
                        unitData,
                        playData
                    );
                }
                else
                {
                    playData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        playData,
                        "PlayData"
                    );

                    unitData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        unitData,
                        "UnitData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveUnitData failed.\n{e}"
                );
            }
        }
        
        public async void SaveItemData()
        {
            playData.goldAmount = GoldManager.Instance.Gold;
            playData.diaAmount = GoldManager.Instance.Dia;

            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SaveItemData(
                        itemData,
                        playData
                    );
                }
                else
                {
                    playData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        playData,
                        "PlayData"
                    );

                    itemData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        itemData,
                        "ItemData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveItemData failed.\n{e}"
                );
            }
        }

        public void SaveGameData()
        {
            SaveLoadManager.Instance.SaveData(gameData, "GameData");
        }

        public void SaveLocalProfileData()
        {
            SaveLoadManager.Instance.SaveData(localProfileData, "LocalProfileData");
        }

        public async void SaveComboData()
        {
            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SaveComboData(
                        comboData
                    );
                }
                else
                {
                    comboData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        comboData,
                        "ComboData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveComboData failed.\n{e}"
                );
            }
        }

        public async void SaveGoldData()
        {
            playData.goldAmount = GoldManager.Instance.Gold;
            playData.diaAmount = GoldManager.Instance.Dia;

            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SavePlayData(
                        playData
                    );
                }
                else
                {
                    playData.BeforeSave();

                    SaveLoadManager.Instance.SaveData(
                        playData,
                        "PlayData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveGoldData failed.\n{e}"
                );
            }
        }

        public async void SaveStaminaData()
        {
            await _staminaSaveLock.WaitAsync();
            try
            {
                if (_useSupabase)
                {
                    await _supabaseDataRepository.SaveStaminaData(
                        staminaData
                    );
                }
                else
                {
                    SaveLoadManager.Instance.SaveData(
                        staminaData,
                        "StaminaData"
                    );
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"SaveStaminaData failed.\n{e}"
                );
            }
            finally
            {
                _staminaSaveLock.Release();
            }
        }

        public StageType GetStageTypeWithHabitat(HabitatMode mode)
        {
            return mode switch
            {
                HabitatMode.MeadowMode => StageType.Meadow,
                HabitatMode.OceanMode => StageType.Ocean,
                HabitatMode.DesertMode => StageType.Desert,
                HabitatMode.ForestMode => StageType.Forest,
                HabitatMode.PolarMode => StageType.Polar,
                _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
            };
        }
        
        public int GetClearedHabitatStage(HabitatMode mode)
        {
            return mode switch
            {
                HabitatMode.MeadowMode => playData.MaxStages[StageType.Meadow],
                HabitatMode.OceanMode => playData.MaxStages[StageType.Ocean],
                HabitatMode.DesertMode => playData.MaxStages[StageType.Desert],
                HabitatMode.ForestMode => playData.MaxStages[StageType.Forest],
                HabitatMode.PolarMode => playData.MaxStages[StageType.Polar],
                _ => playData.MaxStages[StageType.Meadow]
            };
        }

        public void LoadGoogleAvatarSprite()
        {
            StartCoroutine(LoadGoogleAvatarSprite(SupabaseLoginManager.Instance.profile.GoogleAvatarUrl));
        }

        private IEnumerator LoadGoogleAvatarSprite(string imageUrl)
        {
            if (imageUrl == null)
            {
                yield break;
            }
            
            using UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    $"Google avatar load failed.\n{request.error}"
                );

                yield break;
            }

            Texture2D texture = DownloadHandlerTexture.GetContent(request);

            if (texture == null)
            {
                Debug.LogError("Google avatar texture is null.");
                yield break;
            }

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(
                    0,
                    0,
                    texture.width,
                    texture.height
                ),
                new Vector2(0.5f, 0.5f)
            );

            googleAvatarSprite = sprite;
        }
    }
}
