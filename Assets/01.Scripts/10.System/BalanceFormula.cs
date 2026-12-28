using _01.Scripts._01.ThreeMatch;
using _01.Scripts._11.HabitatMode;
using System;
using System.Collections.Generic;
using UnityEngine;

public static class BalanceFormula
{
    #region 스테이지 진행에 따른 아군 유닛 능력치 상승치 Formula
    
    private const int EarlyLevelLimit = 50;
    private const int StageBonusStartMaxStage = 51;
    private const float FriendlyBaseStatMultiplierAfterStage50 = 1.5f;
    
    /// <summary>
    /// 아군 유닛 MaxHp Setting
    /// </summary>
    public static float GetUnitMaxHp(float baseHp, float level, int grade, int maxStage)
    {
        float hp = GetFriendlyBaseStat(baseHp, maxStage) + GetUnitUpgradeValue(
            level,
            maxStage,
            GetUnitHpIncreaseBeforeStage51(grade),
            GetUnitHpIncreaseAfterStage51(grade));

        return Mathf.Ceil(hp);
    }

    /// <summary>
    /// 아군 유닛 Attack Damage Setting
    /// </summary>
    public static float GetUnitAttackDamage(float baseAttackDamage, float level, int grade, int maxStage)
    {
        float attackDamage = GetFriendlyBaseStat(baseAttackDamage, maxStage) + GetUnitUpgradeValue(
            level,
            maxStage,
            GetUnitAttackDamageIncreaseBeforeStage51(grade),
            GetUnitAttackDamageIncreaseAfterStage51(grade));

        return Mathf.Ceil(attackDamage);
    }
    
    /// <summary>
    /// 각성 기준 스탯 변화
    /// </summary>
    private static float GetFriendlyBaseStat(float baseStat, int maxStage)
    {
        if (maxStage < StageBonusStartMaxStage)
        {
            return baseStat;
        }

        return baseStat * FriendlyBaseStatMultiplierAfterStage50;
    }
    
    /// <summary>
    /// 51 스테이지 기준 아군 유닛 능력 상승치 변동
    /// </summary>
    private static float GetUnitUpgradeValue(float level, int maxStage, float beforeStage51Value, float afterStage51Value)
    {
        level = Mathf.Max(0f, level);

        if (maxStage < StageBonusStartMaxStage)
        {
            return level * beforeStage51Value;
        }

        float beforeStage51Level = Mathf.Min(level, EarlyLevelLimit);
        float afterStage51Level = Mathf.Max(0f, level - EarlyLevelLimit);

        return beforeStage51Level * beforeStage51Value + afterStage51Level * afterStage51Value;
    }
    
    /// <summary>
    /// 아군 유닛 51스테이지 이전 Unit Hp 증가량
    /// </summary>
    private static float GetUnitHpIncreaseBeforeStage51(int grade)
    {
        return grade switch
        {
            1 => 3f,
            2 => 4f,
            3 => 5f,
            4 => 6f,
            5 => 6f,
            _ => 3f
        };
    }
    
    /// <summary>
    /// 아군 유닛 51스테이지 이후 Unit Hp 증가량
    /// </summary>
    private static float GetUnitHpIncreaseAfterStage51(int grade)
    {
        return grade switch
        {
            1 => 4f,
            2 => 4f,
            3 => 5f,
            4 => 7f,
            5 => 7f,
            _ => 4f
        };
    }
    
    /// <summary>
    /// 아군 유닛 51스테이지 이전 AttackDamage 증가량
    /// </summary>
    private static float GetUnitAttackDamageIncreaseBeforeStage51(int grade)
    {
        return 1f;
    }

    /// <summary>
    /// 아군 유닛 51스테이지 이후 AttackDamage 증가량
    /// </summary>
    private static float GetUnitAttackDamageIncreaseAfterStage51(int grade)
    {
        return 1f;
    }
    
    #endregion
    
    #region 스테이지 진행에 따른 적군 유닛 능력치 상승 Formula
    
    private const float EnemyStage200HpMultiplier = 5.5f;
    private const float EnemyStage200AttackDamageMultiplier = 4f;
    private const int EnemyStageScaleBaseStage = 49;
    private const int EnemyStageScaleStartStage = 50;
    private const int EnemyStageScaleExtraStartStage = 199;
    private const int EnemyStageScaleExtraInterval = 50;
    
    /// <summary>
    /// 현재 스테이지 배율을 적용한 적 최종 MaxHp 계산
    /// <para>스테이지 강화 배율 => 허들 스테이지 여부 강화 배율 적용</para>
    /// </summary>
    public static float GetEnemyMaxHp(float baseHp, int currentStage)
    {
        return Mathf.Ceil(baseHp * GetEnemyHpMultiplier(currentStage));
    }
    
    /// <summary>
    /// 현재 스테이지 배율을 적용한 적 최종 Attack Damage 계산
    /// </summary>
    public static float GetEnemyAttackDamage(float baseAttackDamage, int currentStage)
    {
        return Mathf.Ceil(baseAttackDamage * GetEnemyAttackDamageMultiplier(currentStage));
    }
    
    /// <summary>
    /// 기본 체력 성장 배율에 보스 스테이지 보정 배율 곱연산
    /// </summary>
    private static float GetEnemyHpMultiplier(int currentStage)
    {
        float multiplier = GetEnemyBaseHpMultiplier(currentStage);
        return multiplier * GetEnemyBossStageMultiplier(currentStage);
    }
    
    /// <summary>
    /// 기본 공격력 성장 배율에 보스 스테이지 보정 배율 곱연산
    /// </summary>
    private static float GetEnemyAttackDamageMultiplier(int currentStage)
    {
        float multiplier = GetEnemyBaseAttackDamageMultiplier(currentStage);
        return multiplier * GetEnemyBossStageMultiplier(currentStage);
    }
    
    /// <summary>
    /// 51 ~ 200 스테이지까지 체력 배율을 선형 증가
    /// <para>201 스테이지부터는 50 스테이지마다 추가 배율 더함</para>
    /// </summary>
    private static float GetEnemyBaseHpMultiplier(int currentStage)
    {
        if (currentStage < EnemyStageScaleStartStage)
        {
            return 1f;
        }

        if (currentStage > EnemyStageScaleExtraStartStage)
        {
            return EnemyStage200HpMultiplier + GetEnemyExtraMultiplierAfterStage200(currentStage);
        }

        return 1f + 0.03f * (currentStage - EnemyStageScaleBaseStage);
    }
    
    /// <summary>
    /// 51 ~ 200 스테이지까지 공격력 배율을 선형 증가
    /// <para>201 스테이지부터는 50 스테이지마다 추가 배율 더함</para>
    /// </summary>
    private static float GetEnemyBaseAttackDamageMultiplier(int currentStage)
    {
        if (currentStage < EnemyStageScaleStartStage)
        {
            return 1f;
        }

        if (currentStage > EnemyStageScaleExtraStartStage)
        {
            return EnemyStage200AttackDamageMultiplier + GetEnemyExtraMultiplierAfterStage200(currentStage);
        }

        return 1f + 0.02f * (currentStage - EnemyStageScaleBaseStage);
    }
    
    /// <summary>
    /// 5의 배수, 10의 배수 보스 스테이지 따라 배율 적용
    /// </summary>
    private static float GetEnemyBossStageMultiplier(int currentStage)
    {
        if (currentStage < EnemyStageScaleStartStage)
        {
            return 1f;
        }

        if (currentStage % 10 == 9)
        {
            return 1.2f;
        }

        if (currentStage % 5 == 4)
        {
            return 1.1f;
        }

        return 1f;
    }
    
    /// <summary>
    /// 200 스테이지 이후, 50 스테이지마다 추가되는 후반 성장 배율 계산
    /// </summary>
    private static float GetEnemyExtraMultiplierAfterStage200(int currentStage)
    {
        return Mathf.FloorToInt((currentStage - EnemyStageScaleExtraStartStage) / (float)EnemyStageScaleExtraInterval);
    }
    #endregion
    
    #region 서식지 모드 콤보 강화 Fomula

    private const float habitatBonusHp = 10f;
    private const float habitatBonusAttackDamage = 1f;
    
    public static float GetHabitatBonusHp(int clearedStage)
    {
        return Mathf.Max(0, clearedStage) * habitatBonusHp;
    }

    public static float GetHabitatBonusAttackDamage(int clearedStage)
    {
        return Mathf.Max(0, clearedStage) * habitatBonusAttackDamage;
    }
    
    #endregion
    
    #region 유닛 소환 가중치 Formula
    
    private const int EnemySpawnWeightDynamicStartStage = 100;
    private const int EnemySpawnWeightDynamicInterval = 10;
    private const int EnemySpawnMinimumWeight = 2;

    public static int[][] FriendlyTutorialWeights =
    {
        new[] { 100 }, 
        new[] { 70, 30 }, 
        new[] { 60, 30, 10 }
    };

    public static int[][] FriendlyWeights =
    {
        new[] {100},
        new[] {70, 30},
        new[] {60, 30, 10},
        new[] {50, 30, 15, 5},
        new[] {35, 25, 18, 14, 8}
    };
    
    /// <summary>
    /// 아군 소환 확률 가중치
    /// </summary>
    public static int[] GetFriendlySpawnWeights(List<FriendlyUnitData> unlockedUnits)
    {
        int currentStage = _01.Scripts._00.Manager.GameManager.Instance.IsMatchTutorial
            ? StageManager.Instance.CurrentStage : StageManager.Instance.DifficultyStage;
        int unlockedCount = unlockedUnits.Count;

        int[] result = new int[unlockedCount];

        if (currentStage < 50)
        {
            int useCount = Mathf.Min(unlockedCount, 3);
            int startIndex = Mathf.Max(0, unlockedCount - 3);

            int[] selectedWeights = FriendlyTutorialWeights[useCount - 1];

            for (int i = 0; i < useCount; i++)
            {
                result[startIndex + i] = selectedWeights[i];
            }
        }
        else
        {
            Array.Copy(FriendlyWeights[unlockedCount - 1], result, unlockedCount);
        }

        return result;
    }
    
    /// <summary>
    /// 현재 스테이지에서 해당 등급 적군의 등장 가중치 반환
    /// </summary>
    public static int GetEnemySpawnWeight(int grade, int currentStage)
    {
        int[] weights = GetEnemySpawnWeights(currentStage);
        int index = Mathf.Clamp(grade, 1, weights.Length) - 1;
        return weights[index];
    }
    
    /// <summary>
    /// 현재 스테이지 기준 전체 적군 등급별 등장 가중치 배열 반환
    /// </summary>
    private static int[] GetEnemySpawnWeights(int currentStage)
    {
        int[] weights = GetEnemySpawnBaseWeights(currentStage);

        if (currentStage < EnemySpawnWeightDynamicStartStage)
        {
            return weights;
        }

        int step = (currentStage - EnemySpawnWeightDynamicStartStage) / EnemySpawnWeightDynamicInterval + 1;

        for (int i = 0; i < step; i++)
        {
            int decreased = DecreaseLowEnemySpawnWeights(weights);
            IncreaseHighEnemySpawnWeights(weights, decreased);
        }

        return weights;
    }
    
    /// <summary>
    /// 스테이지 구간에 따른 적군 등장 가중치 배열
    /// </summary>
    private static int[] GetEnemySpawnBaseWeights(int currentStage)
    {
        if (currentStage <= 49)
        {
            int[] result = new int[9];

            int step = (currentStage <= 2) ? 0 :
                       (currentStage <= 5) ? 1 :
                       (currentStage * 2 - 1) / 7;

            int startIndex = step / 2;

            if (step % 2 == 0)
            {
                result[startIndex] = 70;
                result[startIndex + 1] = 30;
            }
            else
            {
                result[startIndex] = 50;
                result[startIndex + 1] = 30;
                result[startIndex + 2] = 20;
            }

            return result;
        }

        return currentStage switch
        {
            <= 59 => new[] { 18, 16, 14, 13, 12, 10, 8, 6, 3 },
            <= 69 => new[] { 14, 14, 13, 13, 12, 11, 10, 8, 5 },
            <= 79 => new[] { 10, 11, 11, 12, 12, 12, 12, 10, 10 },
            <= 89 => new[] { 7, 8, 9, 10, 11, 12, 13, 14, 16 },
            _ => new[] { 4, 5, 6, 7, 9, 11, 14, 18, 26 }
        };
    }
    
    /// <summary>
    /// 낮은 등급 적군의 등장 가중치를 최소값까지 감소시키고 감소한 총량 반환
    /// </summary>
    private static int DecreaseLowEnemySpawnWeights(int[] weights)
    {
        int decreased = 0;

        for (int i = 0; i < 3; i++)
        {
            if (weights[i] <= EnemySpawnMinimumWeight)
            {
                weights[i] = EnemySpawnMinimumWeight;
                continue;
            }

            weights[i]--;
            decreased++;
        }

        return decreased;
    }

    /// <summary>
    /// 낮은 등급에서 감소한 가중치만큼 높은 등급 적군의 등장 가중치 증가
    /// </summary>
    private static void IncreaseHighEnemySpawnWeights(int[] weights, int amount)
    {
        for (int i = 6; i < weights.Length && amount > 0; i++)
        {
            weights[i]++;
            amount--;
        }
    }
    
    #endregion
    
    #region 유닛 해금/업그레이드 비용 Formula
    
    private const int UnitUpgradeCostIncreaseAfterLevel5 = 10;
    
    /// <summary>
    /// 단계별 유닛 해금 비용
    /// </summary>
    public static int GetUnitUnlockCost(int grade)
    {
        return grade switch
        {
            1 => 0,
            2 => 50,
            3 => 100,
            4 => 200,
            5 => 400,
            _ => 0
        };
    }
    
    /// <summary>
    /// 유닛 업그레이드 비용
    /// </summary>
    public static int GetUnitUpgradeCost(int grade, float level)
    {
        int nextLevel = Mathf.Max(2, Mathf.FloorToInt(level) + 1);
        int level5Cost = GetUnitUpgradeCostUntilLevel5(grade, 5);

        if (nextLevel > 5)
        {
            return level5Cost + (nextLevel - 5) * UnitUpgradeCostIncreaseAfterLevel5;
        }

        return GetUnitUpgradeCostUntilLevel5(grade, nextLevel);
    }
    
    /// <summary>
    /// 5레벨 전까지의 단계별 유닛 업그레이드 비용
    /// </summary>
    private static int GetUnitUpgradeCostUntilLevel5(int grade, int nextLevel)
    {
        return grade switch
        {
            1 => nextLevel switch
            {
                2 => 30,
                3 => 40,
                4 => 50,
                5 => 60,
                _ => 30
            },
            2 => nextLevel switch
            {
                2 => 35,
                3 => 55,
                4 => 65,
                5 => 75,
                _ => 35
            },
            3 => nextLevel switch
            {
                2 => 40,
                3 => 65,
                4 => 75,
                5 => 85,
                _ => 40
            },
            4 => nextLevel switch
            {
                2 => 45,
                3 => 75,
                4 => 85,
                5 => 95,
                _ => 45
            },
            5 => nextLevel switch
            {
                2 => 50,
                3 => 85,
                4 => 95,
                5 => 105,
                _ => 50
            },
            _ => GetUnitUpgradeCostUntilLevel5(1, nextLevel)
        };
    }

    #endregion
    
    #region 성 체력 업그레이드 스탯/비용 Formula
    private const float EnemyCastleBaseHp = 2000f;
    private const int EnemyCastleStageScaleStartStage = 50;
    private const int EnemyCastleStageScaleBaseStage = 49;
    private const int castleHpIncreasePerLevel = 10;
    private const int castleHpBaseCost = 100;
    public static int CastleHpIncreasePerLevel => castleHpIncreasePerLevel;
    public static int CastleHpBaseCost => castleHpBaseCost;
    
    public static float GetEnemyCastleMaxHp(int currentStage)
    {
        float hp = EnemyCastleBaseHp;

        if (currentStage >= EnemyCastleStageScaleStartStage)
        {
            hp *= 1f + 0.03f * (currentStage - EnemyCastleStageScaleBaseStage);
        }

        if (currentStage >= EnemyCastleStageScaleStartStage)
        {
            if (currentStage % 10 == 9)
            {
                hp *= 1.2f;
            }
            else if (currentStage % 5 == 4)
            {
                hp *= 1.1f;
            }
        }

        return Mathf.Ceil(hp);
    }
    
    #endregion

    #region 장애물 타일 소환 확률 가중치

    public const int AdvancedObstacleStartStage = 101;
    public const int PortalObstacleStartStage = 131;

    // DifficultyStage is zero-based, while the design tables use displayed stage numbers.
    public static int ObstacleStageNumber => StageManager.Instance.DifficultyStage + 1;
    
    public static int[] InitialObstacleWeights =>
        ObstacleStageNumber switch
        {
            <= 110 => new[] { 0, 0, 10,  0,  0, 0, 0 },
            <= 120 => new[] { 0, 0, 15, 10,  0, 0, 0 },
            <= 140 => new[] { 0, 0, 15, 10, 10, 0, 0 },
            _      => new[] { 0, 0, 15, 15, 10, 0, 5 }
        };

    public static List<PuzzleGenerator.ObstacleWeight> ObstacleWeights =>
        ObstacleStageNumber switch
        {
            < AdvancedObstacleStartStage => new List<PuzzleGenerator.ObstacleWeight>()
            {
                new() { type = ObstaclePuzzleType.Fixed, weight = 70 },
                new() { type = ObstaclePuzzleType.DeActivated, weight = 30 },
            },
            <= 110 => new List<PuzzleGenerator.ObstacleWeight>()
            {
                new() { type = ObstaclePuzzleType.Fixed, weight = 60 },
                new() { type = ObstaclePuzzleType.DeActivated, weight = 30 },
                new() { type = ObstaclePuzzleType.ForcedRowColumn, weight = 10 },
            },
            <= 120 => new List<PuzzleGenerator.ObstacleWeight>()
            {
                new() { type = ObstaclePuzzleType.Fixed, weight = 45 },
                new() { type = ObstaclePuzzleType.DeActivated, weight = 30 },
                new() { type = ObstaclePuzzleType.ForcedRowColumn, weight = 15 },
                new() { type = ObstaclePuzzleType.ChangingHabitat, weight = 10 },
            },
            <= 140 => new List<PuzzleGenerator.ObstacleWeight>()
            {
                new() { type = ObstaclePuzzleType.Fixed, weight = 40 },
                new() { type = ObstaclePuzzleType.DeActivated, weight = 25 },
                new() { type = ObstaclePuzzleType.ForcedRowColumn, weight = 15 },
                new() { type = ObstaclePuzzleType.ChangingHabitat, weight = 10 },
                new() { type = ObstaclePuzzleType.LockedTwice, weight = 10 },
            },
            _ => new List<PuzzleGenerator.ObstacleWeight>()
            {
                new() { type = ObstaclePuzzleType.Fixed, weight = 35 },
                new() { type = ObstaclePuzzleType.DeActivated, weight = 20 },
                new() { type = ObstaclePuzzleType.ForcedRowColumn, weight = 15 },
                new() { type = ObstaclePuzzleType.ChangingHabitat, weight = 15 },
                new() { type = ObstaclePuzzleType.LockedTwice, weight = 10 },
                new() { type = ObstaclePuzzleType.Infection, weight = 5 },
            }
        };

    #endregion
}
