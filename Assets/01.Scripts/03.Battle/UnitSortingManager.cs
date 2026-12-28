using System.Collections.Generic;
using UnityEngine;

public static class UnitSortingManager
{
    private const int FirstOrder = 1000;
    // 그림자(-1)와 전용 이펙트(+10)를 포함해 유닛별 정렬 구간을 분리합니다.
    // 투사체(20000), 공통 피격 이펙트(30000+)와 튜토리얼 강조(32000)는 그 위에 둡니다.
    private const int LastOrder = 19980;
    private const int OrderStep = 16;
    private const int MaxActiveUnits = (LastOrder - FirstOrder) / OrderStep + 1;
    private static readonly List<SortEntry> activeUnits = new();
    private static long nextSpawnSequence;

    private sealed class SortEntry
    {
        public readonly SpriteRenderer Renderer;
        public readonly float SpawnY;
        public readonly long SpawnSequence;
        public int? OrderOverride;

        public SortEntry(SpriteRenderer renderer, long spawnSequence)
        {
            Renderer = renderer;
            // 점프/피격 연출의 높이 변화가 아니라 소환된 지면 Y를 기준으로 합니다.
            SpawnY = renderer.transform.position.y;
            SpawnSequence = spawnSequence;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        activeUnits.Clear();
        nextSpawnSequence = 0;
    }

    public static void Register(SpriteRenderer renderer)
    {
        if (renderer == null) return;

        // 풀 재사용 시 이전 소환 위치와 강조 상태를 버리고 새 위치로 등록합니다.
        activeUnits.RemoveAll(item => item.Renderer == null || item.Renderer == renderer);

        if (activeUnits.Count >= MaxActiveUnits)
            throw new System.InvalidOperationException("Too many active units for unique sorting orders.");

        activeUnits.Add(new SortEntry(renderer, nextSpawnSequence++));
        RefreshOrders();
    }

    public static void Unregister(SpriteRenderer renderer)
    {
        activeUnits.RemoveAll(item => item.Renderer == null || item.Renderer == renderer);
        RefreshOrders();
    }

    /// <summary>튜토리얼에서 앞으로 가져온 유닛은 다른 유닛이 소환되어도 강조 순서를 유지합니다.</summary>
    public static void SetOrderOverride(SpriteRenderer renderer, int? sortingOrder)
    {
        if (renderer == null) return;

        int index = activeUnits.FindIndex(item => item.Renderer == renderer);
        if (index < 0) return;

        SortEntry entry = activeUnits[index];
        entry.OrderOverride = sortingOrder;
        renderer.sortingOrder = sortingOrder ?? FirstOrder + index * OrderStep;
    }

    private static void RefreshOrders()
    {
        activeUnits.Sort(CompareSpawnOrder);
        for (int i = 0; i < activeUnits.Count; i++)
        {
            SortEntry entry = activeUnits[i];
            entry.Renderer.sortingOrder = entry.OrderOverride ?? FirstOrder + i * OrderStep;
        }
    }

    private static int CompareSpawnOrder(SortEntry first, SortEntry second)
    {
        // 위쪽 유닛부터 작은 값을 배정합니다. 같은 Y는 소환 순서로 안정적으로 구분합니다.
        int yOrder = second.SpawnY.CompareTo(first.SpawnY);
        return yOrder != 0 ? yOrder : first.SpawnSequence.CompareTo(second.SpawnSequence);
    }
}
