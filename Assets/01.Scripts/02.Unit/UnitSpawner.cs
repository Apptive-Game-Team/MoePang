using _01.Scripts._00.Manager;
using _01.Scripts._11.HabitatMode;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _01.Scripts._02.Unit
{
    /// <summary>
    /// 유닛 스폰하는 스크립트
    /// </summary>
    public class UnitSpawner : MonoBehaviour
    {
        [Header("프리팹")]
        [SerializeField] private FriendlyUnit friendlyPrefab;
        [SerializeField] private EnemyUnit enemyPrefab;

        [Header("유닛 리스트")]
        [SerializeField] private FriendlyUnitList friendlyUnitList;
        [SerializeField] private EnemyUnitList enemyUnitList;

        [Header("스폰 위치")]
        [SerializeField] private Transform friendlySpawnPosition;
        [SerializeField] private Transform enemySpawnPosition;

        [Header("소환 Y 조절")]
        [Tooltip("아군 소환 기준 위치에 더할 월드 Y 값입니다. 양수는 위, 음수는 아래로 이동합니다.")]
        [SerializeField] private float friendlySpawnYOffset;
        [Tooltip("적 소환 기준 위치에 더할 월드 Y 값입니다. 양수는 위, 음수는 아래로 이동합니다.")]
        [SerializeField] private float enemySpawnYOffset;
        [Tooltip("추가할 랜덤 Y 범위입니다. X는 최소, Y는 최대이며 둘 다 0이면 랜덤 이동이 없습니다.")]
        [SerializeField] private Vector2 spawnYRandomRange = new(0f, 0.2f);

        [Header("아군 소환 위치 디버그")]
        [Tooltip("에디터와 Development Build에서만 아군 소환 기준 Y와 랜덤 Y 범위를 빨간 선으로 표시합니다. 플레이 중에도 변경한 값을 따라갑니다.")]
        [SerializeField] private bool showFriendlySpawnGuide;
        [Min(0.01f)] [SerializeField] private float friendlySpawnGuideLength = 1.5f;
        [Min(0.001f)] [SerializeField] private float friendlySpawnGuideWidth = 0.01f;
        [SerializeField] private Material friendlySpawnGuideMaterial;

        public float FriendlySpawnYOffset => friendlySpawnYOffset;
        public float EnemySpawnYOffset => enemySpawnYOffset;
        public Vector2 SpawnYRandomRange => spawnYRandomRange;
    
        public float enemySpawnInterval = 5f;
        private int enemySpawnCount;

        private Dictionary<Habitat, List<FriendlyUnitData>> _unlockedUnitsByHabitat;
        private readonly Vector3[] friendlySpawnGuidePoints = new Vector3[6];
        private LineRenderer friendlySpawnGuide;
        private LineRenderer friendlySpawnRangeGuide;

        public event Action OnFriendlySpawning;
        public event Action<FriendlyUnit> OnFriendlySpawned;

        private void CreateFriendly(FriendlyUnitData data)
        {
            OnFriendlySpawning?.Invoke();
            var unit = (FriendlyUnit)UnitPool.Instance.Get(friendlyPrefab, data, friendlySpawnPosition,
                friendlySpawnYOffset, spawnYRandomRange);
            // 풀에서 꺼내 활성화하고 데이터 적용까지 끝난 실제 소환 시점입니다.
            OnFriendlySpawned?.Invoke(unit);
        }

        private void Start()
        {
            var testSpawn = FindFirstObjectByType<TestSpawn>(
                FindObjectsInactive.Include);

            if (testSpawn != null)
                testSpawn.gameObject.SetActive(GameManager.Instance.isTestMode);
            
            enemySpawnCount = 0;
            BuildUnlockedUnitDictionary();

            if (GameManager.Instance.isTestMode || GameManager.Instance.IsMatchTutorial) return;
            StartCoroutine(SpawnEnemyCoroutine());
        }

        private void LateUpdate()
        {
            bool showGuide = (Application.isEditor || Debug.isDebugBuild) && showFriendlySpawnGuide &&
                             friendlySpawnPosition != null && friendlySpawnGuideMaterial != null;
            if (!showGuide)
            {
                if (friendlySpawnGuide != null)
                    friendlySpawnGuide.enabled = false;
                if (friendlySpawnRangeGuide != null)
                    friendlySpawnRangeGuide.enabled = false;
                return;
            }

            if (friendlySpawnGuide == null)
                friendlySpawnGuide = CreateFriendlySpawnGuide("FriendlySpawnYGuide", 2, false);
            if (friendlySpawnRangeGuide == null)
                friendlySpawnRangeGuide = CreateFriendlySpawnGuide("FriendlySpawnYRangeGuide", 4, true);

            UpdateFriendlySpawnGuidePoints();
            bool hasRange = !Mathf.Approximately(spawnYRandomRange.x, spawnYRandomRange.y);
            friendlySpawnRangeGuide.loop = hasRange;
            friendlySpawnRangeGuide.positionCount = hasRange ? 4 : 2;
            UpdateFriendlySpawnGuideRenderer(friendlySpawnGuide, 0);
            UpdateFriendlySpawnGuideRenderer(friendlySpawnRangeGuide, 2);
        }

        private LineRenderer CreateFriendlySpawnGuide(string objectName, int pointCount, bool loop)
        {
            var guideObject = new GameObject(objectName);
            guideObject.transform.SetParent(transform, false);
            int battleLayer = LayerMask.NameToLayer("BattleArea");
            guideObject.layer = battleLayer >= 0 ? battleLayer : gameObject.layer;

            var guide = guideObject.AddComponent<LineRenderer>();
            guide.useWorldSpace = true;
            guide.positionCount = pointCount;
            guide.loop = loop;
            guide.startColor = Color.red;
            guide.endColor = Color.red;
            guide.sortingOrder = 32760;
            guide.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            guide.receiveShadows = false;
            return guide;
        }

        private void UpdateFriendlySpawnGuideRenderer(LineRenderer guide, int firstPoint)
        {
            guide.sharedMaterial = friendlySpawnGuideMaterial;
            guide.startWidth = Mathf.Max(0.001f, friendlySpawnGuideWidth);
            guide.endWidth = guide.startWidth;
            for (int i = 0; i < guide.positionCount; i++)
                guide.SetPosition(i, friendlySpawnGuidePoints[firstPoint + i]);
            guide.enabled = true;
        }

        private void OnDisable()
        {
            if (friendlySpawnGuide != null)
                friendlySpawnGuide.enabled = false;
            if (friendlySpawnRangeGuide != null)
                friendlySpawnRangeGuide.enabled = false;
        }

        private void OnDrawGizmos()
        {
            if (Application.isPlaying || !enabled || !showFriendlySpawnGuide || friendlySpawnPosition == null)
                return;

            UpdateFriendlySpawnGuidePoints();
            Gizmos.color = Color.red;
            Gizmos.DrawLine(friendlySpawnGuidePoints[0], friendlySpawnGuidePoints[1]);
            for (int i = 2; i < friendlySpawnGuidePoints.Length; i++)
                Gizmos.DrawLine(friendlySpawnGuidePoints[i], friendlySpawnGuidePoints[i == 5 ? 2 : i + 1]);
        }

        private void UpdateFriendlySpawnGuidePoints()
        {
            Vector3 origin = friendlySpawnPosition.position + Vector3.up * friendlySpawnYOffset;
            // 실제 유닛도 Unit.SetData에서 Z=0으로 정렬합니다.
            origin.z = 0f;
            Vector3 right = Vector3.right * Mathf.Max(0.01f, friendlySpawnGuideLength);
            Vector3 lower = origin + Vector3.up * Mathf.Min(spawnYRandomRange.x, spawnYRandomRange.y);
            Vector3 upper = origin + Vector3.up * Mathf.Max(spawnYRandomRange.x, spawnYRandomRange.y);

            // 기준 Y 가로선과 소환 가능한 최소~최대 Y의 테두리입니다.
            friendlySpawnGuidePoints[0] = origin;
            friendlySpawnGuidePoints[1] = origin + right;
            friendlySpawnGuidePoints[2] = lower;
            friendlySpawnGuidePoints[3] = lower + right;
            friendlySpawnGuidePoints[4] = upper + right;
            friendlySpawnGuidePoints[5] = upper;
        }

        /// <summary>
        /// 서식지별 해금 유닛 딕셔너리 생성
        /// <para>Scene 새로 들어갈때마다 생성</para>
        /// </summary>
        private void BuildUnlockedUnitDictionary()
        {
            _unlockedUnitsByHabitat = new Dictionary<Habitat, List<FriendlyUnitData>>();

            foreach (Habitat habitat in Enum.GetValues(typeof(Habitat)))
            {
                List<FriendlyUnitData> unlockedList = new();

                var list = friendlyUnitList.GetUnits(habitat);
                if (list != null)
                {
                    foreach (var unit in list)
                    {
                        if (HabitatManager.Instance.IsUnlocked(unit))
                        {
                            unlockedList.Add(unit);
                        }
                    }
                }

                _unlockedUnitsByHabitat[habitat] = unlockedList;
            }
        }

        /// <summary>
        /// 특정 서식지에서 랜덤 유닛 스폰
        /// </summary>
        public void SpawnFriendly(Habitat habitat)
        {
            SpawnFriendly(habitat, TutorialManager.FriendlyGradeOverride);
        }

        public void SpawnFriendly(Habitat habitat, int tutorialGrade)
        {
            if (TrySpawnTutorialFriendly(habitat, tutorialGrade))
                return;

            if (!_unlockedUnitsByHabitat.TryGetValue(habitat, out var unitList))
            {
                Debug.Log($"{habitat} 서식지 없음");
                return;
            }

            if (unitList.Count == 0)
            {
                Debug.Log($"{habitat} 해금 유닛 없음");
                return;
            }

            FriendlyUnitData data;
        
            //서식지 모드 시 마지막 단계 유닛 소환
            if (HabitatModeManager.Instance.IsHabitatBattle)
            {
                data = unitList[^1];
            }
            else
            {
                data = GetWeightedFriendlyUnit(unitList);
            }

            CreateFriendly(data);
        }

        public void SpawnHighestFriendly(Habitat habitat)
        {
            if (TrySpawnTutorialFriendly(habitat, TutorialManager.FriendlyGradeOverride))
                return;

            if (!_unlockedUnitsByHabitat.TryGetValue(habitat, out var unitList))
            {
                Debug.Log($"{habitat} 서식지 없음");
                return;
            }

            if (unitList.Count == 0)
            {
                Debug.Log($"{habitat} 해금 유닛 없음");
                return;
            }
        
            CreateFriendly(unitList[^1]);
        }

        private bool TrySpawnTutorialFriendly(Habitat habitat, int grade)
        {
            if (grade == 0 || !TutorialManager.TryGetFriendlyUnitOverride(
                    friendlyUnitList.GetUnits(habitat), out FriendlyUnitData unit, grade))
                return false;

            if (unit != null)
                CreateFriendly(unit);
            return true;
        }

        /// <summary>
        /// 해금별 소환 확률
        /// </summary>
        private FriendlyUnitData GetWeightedFriendlyUnit(List<FriendlyUnitData> unlockedUnits)
        {
            int[] weights = BalanceFormula.GetFriendlySpawnWeights(unlockedUnits);

            int totalWeight = weights.Sum();
            int random = Random.Range(0, totalWeight);

            int cumulative = 0;

            for (int i = 0; i < unlockedUnits.Count; i++)
            {
                cumulative += weights[i];

                if (random < cumulative)
                {
                    return unlockedUnits[i];
                }
            }

            return unlockedUnits[0];
        }

        public void SpawnTutorialEnemy(int unitIndex)
        {
            if (!GameManager.Instance.IsMatchTutorial)
                return;

            var list = enemyUnitList.GetUnits();
            if (list == null || unitIndex < 0 || unitIndex >= list.Count || list[unitIndex] == null)
            {
                Debug.LogError($"UnitSpawner: 튜토리얼 적 유닛 인덱스 {unitIndex}를 확인해 주세요.", this);
                return;
            }

            UnitPool.Instance.Get(enemyPrefab, list[unitIndex], enemySpawnPosition,
                enemySpawnYOffset, spawnYRandomRange);
        }

        private void SpawnEnemy()
        {
            var list = enemyUnitList.GetUnits();

            if (list == null || list.Count == 0) return;

            EnemyUnitData data = SetEnemyData(list);

            UnitPool.Instance.Get(enemyPrefab, data, enemySpawnPosition,
                enemySpawnYOffset, spawnYRandomRange);
        }

        private IEnumerator SpawnEnemyCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(enemySpawnInterval);

                enemySpawnCount++;

                SpawnEnemy();

                if (enemySpawnCount >= 3 && (enemySpawnCount - 3) % 6 == 0)
                {
                    StartCoroutine(SpawnAdditionalEnemiesCoroutine(2, 0.2f));
                }
            }
        }
        
        private IEnumerator SpawnAdditionalEnemiesCoroutine(int count, float interval)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(interval);
                SpawnEnemy();
            }
        }

        private EnemyUnitData SetEnemyData(List<EnemyUnitData> list)
        {
            int stage = StageManager.Instance.DifficultyStage;
        
            const int totalWeight = 100;

            int pivot = Random.Range(1, totalWeight + 1);
            int cumulative = 0;

            for (int i = 0; i < list.Count; i++)
            {
                cumulative += BalanceFormula.GetEnemySpawnWeight(i + 1, stage);

                if (pivot <= cumulative)
                {
                    return list[i];
                }
            }

            return list[0];
        }
    }
}
