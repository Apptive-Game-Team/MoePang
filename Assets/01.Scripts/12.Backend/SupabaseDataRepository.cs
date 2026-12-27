using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using _01.Scripts._00.Manager;
using _01.Scripts._06.Shop;
using _01.Scripts._08.Utility;
using Supabase.Postgrest;
using ItemData = _01.Scripts._00.Manager.ItemData;
using UnitData = _01.Scripts._00.Manager.UnitData;

namespace _01.Scripts._12.Backend
{
    public class SupabaseDataRepository
    {
        private readonly System.Threading.SemaphoreSlim _progressSaveLock = new(1, 1);
        private Supabase.Client Client => SupabaseManager.Instance.Client;

        private string UserId
        {
            get
            {
                Supabase.Gotrue.User user = Client.Auth.CurrentUser;

                if (user == null)
                {
                    throw new InvalidOperationException("Supabase user is not logged in.");
                }

                return user.Id;
            }
        }


        public bool IsLoggedIn()
        {
            return Client.Auth.CurrentUser != null &&
                   Client.Auth.CurrentSession != null;
        }
        
        
        public async Task<bool> HasInitialGameData()
        {
            if (!IsLoggedIn())
            {
                return false;
            }

            Supabase.Postgrest.Responses.ModeledResponse<PlayerDataModel> response =
                await Client
                    .From<PlayerDataModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals, UserId)
                    .Get();

            return response.Models.Count > 0;
        }


        public async Task CreateInitialGameData()
        {
            if (!IsLoggedIn())
            {
                throw new InvalidOperationException(
                    "Cannot create game data without a logged-in user.");
            }

            try
            {
                if (await HasInitialGameData())
                {
                    Debug.Log("Initial game data already exists. Skip creation.");
                    return;
                }

                await Client.Rpc(
                    "create_user_game_data",
                    new Dictionary<string, object>()
                );

                Debug.Log("Create initial game data success.");
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"Create initial game data failed\n{e}"
                );

                throw;
            }
        }


        public async Task LoadAllData(
            PlayData playData,
            CastleData castleData,
            _00.Manager.UnitData unitData,
            ItemData itemData,
            ComboData comboData,
            StaminaData staminaData,
            FriendlyUnitList unitList)
        {
            if (!IsLoggedIn())
            {
                throw new InvalidOperationException(
                    "Cannot load Supabase data without a logged-in user.");
            }

            try
            {
                await LoadPlayerData(playData, castleData);
                await LoadProgressData(playData);
                await LoadStageData(playData);
                await LoadUnitData(unitData, unitList);
                await LoadItemData(itemData);
                await LoadComboData(comboData);
                await LoadStaminaData(staminaData);

                Debug.Log("Load all Supabase data success.");
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"Load all Supabase data failed\n{e}"
                );

                throw;
            }
        }


        private async Task LoadPlayerData(PlayData playData, CastleData castleData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerDataModel> response =
                await Client
                    .From<PlayerDataModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals,UserId)
                    .Get();

            if (response.Models.Count == 0)
            {
                Debug.LogWarning("PlayerData does not exist.");
                return;
            }

            PlayerDataModel data = response.Models[0];

            playData.goldAmount = data.Gold;
            playData.diaAmount = data.Dia;

            castleData.castleLevel = data.CastleLevel;
        }


        private async Task LoadProgressData(PlayData playData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerProgressModel> response =
                await Client
                    .From<PlayerProgressModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals,UserId)
                    .Get();

            playData.MaxStages.Clear();
            playData.selectedStage.Clear();

            foreach (StageType stageType in Enum.GetValues(typeof(StageType)))
            {
                playData.MaxStages[stageType] = 0;
                playData.selectedStage.Add(0);
            }

            foreach (PlayerProgressModel data in response.Models)
            {
                StageType stageType = (StageType)data.StageType;

                playData.MaxStages[stageType] = data.MaxStage;
                playData.selectedStage[(int)stageType] = data.SelectedStage;
            }
        }


        private async Task LoadStageData(PlayData playData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerStageModel> response =
                await Client
                    .From<PlayerStageModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals, UserId)
                    .Get();

            playData.StageData.Clear();

            foreach (StageType stageType in Enum.GetValues(typeof(StageType)))
            {
                playData.StageData[stageType] =
                    new Dictionary<int, StageData>();
            }

            foreach (PlayerStageModel data in response.Models)
            {
                StageType stageType = (StageType)data.StageType;

                StageData stageData = new()
                {
                    stageNum = data.StageNum,
                    minUsedTime = data.MinUsedTime,
                    minUsedTile = data.MinUsedTile,
                    maxUsedTile = data.MaxUsedTile
                };

                int dictionaryKey = data.StageNum - 1;

                playData.StageData[stageType][dictionaryKey] = stageData;
            }
        }


        private async Task LoadUnitData(_00.Manager.UnitData unitData, FriendlyUnitList unitList)
        {
            if (unitList == null)
            {
                Debug.LogError("FriendlyUnitList is null.");
                return;
            }

            Supabase.Postgrest.Responses.ModeledResponse<PlayerUnitModel> response =
                await Client
                    .From<PlayerUnitModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals, UserId)
                    .Get();

            unitData.UnlockedUnits ??= new Dictionary<FriendlyUnitData, bool>();

            unitData.UnitLevels ??= new Dictionary<FriendlyUnitData, int>();

            unitData.UnlockedUnits.Clear();
            unitData.UnitLevels.Clear();

            Dictionary<UnitName, FriendlyUnitData> unitMap = CreateUnitMap(unitList);

            foreach (PlayerUnitModel data in response.Models)
            {
                UnitName unitName = (UnitName)data.UnitId;

                if (!unitMap.TryGetValue(unitName, out FriendlyUnitData unit))
                {
                    Debug.LogWarning($"Cannot find FriendlyUnitData for UnitId: {data.UnitId}");

                    continue;
                }

                unitData.UnlockedUnits[unit] = data.Unlocked;
                unitData.UnitLevels[unit] = data.Level;
            }

            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                List<FriendlyUnitData> units = unitList.GetUnits(habitat);

                if (units == null || units.Count == 0)
                {
                    continue;
                }

                foreach (FriendlyUnitData unit in units)
                {
                    unitData.UnlockedUnits.TryAdd(unit, false);

                    if (!unitData.UnitLevels.ContainsKey(unit))
                    {
                        unitData.UnitLevels[unit] =
                            Mathf.Max(
                                1,
                                Mathf.RoundToInt(unit.BaseUnitLevel)
                            );
                    }
                }
                
                unitData.UnlockedUnits[units[0]] = true;
            }
        }


        private Dictionary<UnitName, FriendlyUnitData> CreateUnitMap(FriendlyUnitList unitList)
        {
            Dictionary<UnitName, FriendlyUnitData> map = new();

            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                List<FriendlyUnitData> units =
                    unitList.GetUnits(habitat);

                if (units == null)
                {
                    continue;
                }

                foreach (FriendlyUnitData unit in units)
                {
                    if (unit == null)
                    {
                        continue;
                    }

                    map[unit.UnitName] = unit;
                }
            }

            return map;
        }


        private async Task LoadItemData(ItemData itemData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerItemModel> response =
                await Client
                    .From<PlayerItemModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals, UserId)
                    .Get();

            itemData.ItemAmounts.Clear();

            foreach (ItemType itemType in Enum.GetValues(typeof(ItemType)))
            {
                itemData.ItemAmounts[itemType] = 0;
            }

            foreach (PlayerItemModel data in response.Models)
            {
                ItemType itemType = (ItemType)data.ItemType;

                itemData.ItemAmounts[itemType] = data.Amount;
            }
        }


        private async Task LoadComboData(ComboData comboData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerComboModel> response =
                await Client
                    .From<PlayerComboModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals,UserId)
                    .Get();

            comboData.ComboLevels.Clear();

            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                comboData.ComboLevels[habitat] = 1;
            }

            foreach (PlayerComboModel data in response.Models)
            {
                Habitat habitat = (Habitat)data.Habitat;

                comboData.ComboLevels[habitat] = data.Level;
            }
        }

        private async Task LoadStaminaData(StaminaData staminaData)
        {
            Supabase.Postgrest.Responses.ModeledResponse<PlayerStaminaModel> response =
                await Client
                    .From<PlayerStaminaModel>()
                    .Select("*")
                    .Filter("user_id", Constants.Operator.Equals,UserId)
                    .Get();

            if (response.Models.Count == 0)
            {
                return;
            }

            PlayerStaminaModel data = response.Models[0];

            staminaData.additionalStamina = data.AdditionalStamina;
            staminaData.stamina = data.Stamina;
            staminaData.lastSavedDateTime = StaminaRules.ToUtc(data.LastSavedDateTime);
        }


        public async Task SavePlayData(PlayData playData)
        {
            await SavePlayerData(playData.goldAmount, playData.diaAmount, null);

            await _progressSaveLock.WaitAsync();
            try
            {
                await SaveProgressData(playData);
            }
            finally
            {
                _progressSaveLock.Release();
            }

            await SaveStageData(playData);
        }

        public async Task SaveSelectedStage(PlayData playData, StageType stageType, int stage)
        {
            string userId = UserId;
            int index = (int)stageType;

            await _progressSaveLock.WaitAsync();
            try
            {
                if (Client.Auth.CurrentUser?.Id != userId || playData.selectedStage[index] != stage)
                {
                    return;
                }

                var response = await Client.From<PlayerProgressModel>()
                    .Where(row => row.UserId == userId)
                    .Where(row => row.StageType == index)
                    .Set(row => row.SelectedStage, stage)
                    .Update();

                if (response.Models == null || response.Models.Count != 1)
                {
                    throw new InvalidOperationException("Expected one player progress row when saving a stage selection.");
                }
            }
            finally
            {
                _progressSaveLock.Release();
            }
        }

#if UNITY_EDITOR
        public async Task EditNormalProgressForTesting(
            string testAccountId,
            Func<PlayerProgressModel, (int MaxStage, int? SelectedStage)?> plan,
            Action<PlayerProgressModel> apply)
        {
            const int normalMode = (int)StageType.Normal;
            await _progressSaveLock.WaitAsync();
            try
            {
                if (Client.Auth.CurrentUser?.Id != testAccountId || Client.Auth.CurrentSession == null)
                {
                    throw new InvalidOperationException("등록한 테스트 계정으로 로그인해야 합니다.");
                }

                var response = await Client.From<PlayerProgressModel>()
                    .Where(row => row.UserId == testAccountId)
                    .Where(row => row.StageType == normalMode)
                    .Get();
                if (response.Models == null || response.Models.Count != 1)
                {
                    throw new InvalidOperationException("일반 모드 서버 진행도 행을 하나만 찾을 수 있어야 합니다.");
                }

                PlayerProgressModel current = response.Models[0];
                if (Client.Auth.CurrentUser?.Id != testAccountId || Client.Auth.CurrentSession == null)
                {
                    throw new InvalidOperationException("작업 중 로그인 계정이 변경되었습니다.");
                }

                var change = plan(current);
                if (change.HasValue)
                {
                    int currentMax = current.MaxStage;
                    int targetMax = change.Value.MaxStage;
                    int? targetSelection = change.Value.SelectedStage;
                    var query = Client.From<PlayerProgressModel>()
                        .Where(row => row.UserId == testAccountId)
                        .Where(row => row.StageType == normalMode)
                        .Where(row => row.MaxStage == currentMax)
                        .Set(row => row.MaxStage, targetMax);
                    if (targetSelection.HasValue)
                    {
                        int currentSelection = current.SelectedStage;
                        int selection = targetSelection.Value;
                        query = query.Where(row => row.SelectedStage == currentSelection)
                            .Set(row => row.SelectedStage, selection);
                    }

                    var updated = await query.Update();
                    if (updated.Models == null || updated.Models.Count != 1 || updated.Models[0].MaxStage != targetMax ||
                        (targetSelection.HasValue && updated.Models[0].SelectedStage != targetSelection.Value))
                    {
                        throw new InvalidOperationException("서버 진행도 변경을 확인하지 못했습니다. 계정 상태를 확인하고 다시 시도하세요.");
                    }

                    current = updated.Models[0];
                }

                apply(current);
            }
            finally
            {
                _progressSaveLock.Release();
            }
        }
#endif

        public async Task SaveCastleData(CastleData castleData, PlayData playData)
        {
            await SavePlayerData(playData.goldAmount, playData.diaAmount, castleData.castleLevel);
        }


        public async Task SaveUnitData(_00.Manager.UnitData unitData, PlayData playData)
        {
            await SavePlayerData(playData.goldAmount, playData.diaAmount, null);

            List<PlayerUnitModel> rows = new();

            foreach (KeyValuePair<FriendlyUnitData, bool> pair in unitData.UnlockedUnits)
            {
                if (pair.Key == null)
                {
                    continue;
                }

                rows.Add(
                    new PlayerUnitModel
                    {
                        UserId = UserId,
                        UnitId = (int)pair.Key.UnitName,
                        Unlocked = pair.Value,
                        Level = unitData.GetUnitLevel(pair.Key)
                    }
                );
            }

            if (rows.Count > 0)
            {
                await Client
                    .From<PlayerUnitModel>()
                    .Upsert(rows);
            }
        }


        public async Task SaveItemData(ItemData itemData, PlayData playData)
        {
            await SavePlayerData(playData.goldAmount, playData.diaAmount, null);

            List<PlayerItemModel> rows = new();

            foreach (KeyValuePair<ItemType, int> pair in itemData.ItemAmounts)
            {
                rows.Add(
                    new PlayerItemModel
                    {
                        UserId = UserId,
                        ItemType = (int)pair.Key,
                        Amount = pair.Value
                    }
                );
            }

            if (rows.Count > 0)
            {
                await Client
                    .From<PlayerItemModel>()
                    .Upsert(rows);
            }
        }


        public async Task SaveComboData(ComboData comboData)
        {
            List<PlayerComboModel> rows = new();

            foreach (KeyValuePair<Habitat, int> pair in comboData.ComboLevels)
            {
                rows.Add(
                    new PlayerComboModel
                    {
                        UserId = UserId,
                        Habitat = (int)pair.Key,
                        Level = pair.Value
                    }
                );
            }

            if (rows.Count > 0)
            {
                await Client
                    .From<PlayerComboModel>()
                    .Upsert(rows);
            }
        }


        private async Task SavePlayerData(int gold, int dia, int? castleLevel)
        {
            PlayerDataModel data =
                new()
                {
                    UserId = UserId,
                    Gold = gold,
                    Dia = dia,
                    CastleLevel = castleLevel ?? 1
                };

            if (castleLevel == null)
            {
                Supabase.Postgrest.Responses.ModeledResponse<PlayerDataModel> response = await Client
                        .From<PlayerDataModel>()
                        .Select("*")
                        .Filter("user_id", Constants.Operator.Equals,UserId)
                        .Get();

                if (response.Models.Count > 0)
                {
                    data.CastleLevel = response.Models[0].CastleLevel;
                }
            }

            await Client
                .From<PlayerDataModel>()
                .Upsert(data);
        }


        private async Task SaveProgressData(PlayData playData)
        {
            List<PlayerProgressModel> rows = new();

            foreach (StageType stageType in Enum.GetValues(typeof(StageType)))
            {
                int index = (int)stageType;

                int maxStage = playData.MaxStages.GetValueOrDefault(stageType, 0);

                int selectedStage = index < playData.selectedStage.Count
                        ? playData.selectedStage[index]
                        : 0;

                rows.Add(
                    new PlayerProgressModel
                    {
                        UserId = UserId,
                        StageType = index,
                        MaxStage = maxStage,
                        SelectedStage = selectedStage
                    }
                );
            }

            await Client
                .From<PlayerProgressModel>()
                .Upsert(rows);
        }


        private async Task SaveStageData(PlayData playData)
        {
            List<PlayerStageModel> rows = new();

            foreach (
                KeyValuePair<
                    StageType,
                    Dictionary<int, StageData>
                > stageTypePair in playData.StageData)
            {
                foreach (KeyValuePair<int, StageData> stagePair in stageTypePair.Value)
                {
                    StageData stage = stagePair.Value;

                    rows.Add(
                        new PlayerStageModel
                        {
                            UserId = UserId,
                            StageType = (int)stageTypePair.Key,
                            StageNum = stage.stageNum,
                            MinUsedTime = stage.minUsedTime,
                            MinUsedTile = stage.minUsedTile,
                            MaxUsedTile = stage.maxUsedTile
                        }
                    );
                }
            }

            if (rows.Count > 0)
            {
                await Client
                    .From<PlayerStageModel>()
                    .Upsert(rows);
            }
        }

        public async Task SaveStaminaData(StaminaData staminaData)
        {
            PlayerStaminaModel data = new()
            {
                UserId = UserId,
                Stamina = staminaData.stamina,
                AdditionalStamina = staminaData.additionalStamina,
                LastSavedDateTime = StaminaRules.ToUtc(staminaData.lastSavedDateTime),
            };
            
            await Client
                .From<PlayerStaminaModel>()
                .Upsert(data);
        }
    }
}
