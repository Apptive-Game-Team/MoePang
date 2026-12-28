using _01.Scripts._00.Manager;
using _01.Scripts._01.ThreeMatch;
using _01.Scripts._02.Unit;
using _01.Scripts._11.HabitatMode;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace _01.Scripts._10.System.Constraint
{
    public enum ConstraintType
    {
        SwapCount,
        BanHabitat,
        FastObstacleSpawn,
        FastEnemySpawn,
        RestartPuzzle,
        BanContinuousHabitat,
    }

    public class ConstraintContext
    {
        public PuzzleGenerator Puzzle { get; private set; }
        public UnitSpawner UnitSpawner { get; private set; }
        public SpawnStack[] SpawnStacks { get; private set; }

        public ConstraintContext(PuzzleGenerator puzzle, UnitSpawner unitSpawner, SpawnStack[] spawnStacks)
        {
            Puzzle = puzzle;
            UnitSpawner = unitSpawner;
            SpawnStacks = spawnStacks;
        }
    }
    
    public class ConstraintSystem : MonoBehaviour
    {
        private const string LocalizationTableName = "LocalizationDataTable";

        [Header("References")]
        [SerializeField] private List<Constraint> constraints;
        [SerializeField] private PuzzleGenerator puzzle;
        [SerializeField] private UnitSpawner unitSpawner;
        [SerializeField] private SpawnStack[] spawnStacks;
        [SerializeField] private GameObject rouletteObject;
        [SerializeField] private TextMeshProUGUI constraintText;
        [SerializeField] private Image constraintImage;
        [SerializeField] private TextMeshProUGUI constraintCount;
        [SerializeField] private TextMeshProUGUI highConstraintText;
        
        [Header("Constraint Settings")]
        [SerializeField] private int constraintApplyInterval;
        private ConstraintContext _constraintContext;
        private ConstraintRouletteSystem _constraintRouletteSystem;

        private int _testConstraintIndex;
        private Constraint _currentTestConstraint;

        private void Awake()
        {
            _constraintContext = new ConstraintContext(puzzle, unitSpawner, spawnStacks);
            _constraintRouletteSystem = GetComponent<ConstraintRouletteSystem>();
            _constraintRouletteSystem.InitializeItems();

            // todo : 디버깅 용 테스트 코드 추가됨
            bool setMiddleConstraint = GameManager.Instance.isTestMode ? false : StageManager.Instance.IsMiddleHurdleStage();
            if (setMiddleConstraint)
            {
                StartCoroutine(StartRoulette());
            }

            bool setHighConstraint = StageManager.Instance.IsHighHurdleStage();
            if (setHighConstraint)
            {
                StartCoroutine(ApplyHighConstraint());
            }
        }

        private void Update()
        {
            if (!GameManager.Instance.isTestMode)
            {
                return;
            }

            if (!Input.GetKeyDown(KeyCode.Alpha1))
            {
                return;
            }

            if (constraints == null || constraints.Count == 0)
            {
                return;
            }
            
            if (_currentTestConstraint)
            {
                _currentTestConstraint.CancelConstraint(_constraintContext);
            }
            
            _testConstraintIndex %= constraints.Count;

            _currentTestConstraint = constraints[_testConstraintIndex];

            Debug.Log($"[Constraint Test] Apply: {_currentTestConstraint.type}");

            ApplyMiddleConstraint(_currentTestConstraint.type);

            _testConstraintIndex++;
        }

        private IEnumerator StartRoulette()
        {
            rouletteObject.SetActive(true);
            SoundManager.Instance.PlaySFX(SFX.SFX13_SlotMachine);
            Time.timeScale = 0f;
            yield return _constraintRouletteSystem.StartRoulette(ApplyMiddleConstraint);
            yield return new WaitForSecondsRealtime(1f);
            Time.timeScale = 1f;
            rouletteObject.SetActive(false);
        }

        private void ApplyMiddleConstraint(ConstraintType type)
        {
            Constraint constraint = constraints.First(c => c.type == type);
            constraint.ApplyConstraint(_constraintContext);
            constraintText.text = constraint.LocalizedDescription;
            constraintText.transform.parent.gameObject.SetActive(true);

            switch (constraint)
            {
                case BanHabitatConstraint bc:
                    constraintImage.sprite = puzzle.normalPuzzleImages[(int)bc.banHabitat];
                    constraintImage.gameObject.SetActive(true);
                    constraintCount.text = "";
                    break;
                case SwapCountConstraint sc:
                    constraintImage.sprite = null;
                    constraintImage.gameObject.SetActive(true);
                    constraintCount.text = sc.maxSwapCount.ToString();
                    puzzle.OnSwapCountChanged += RegisterSwapCountConstraint;
                    break;
                default:
                    constraintImage.gameObject.SetActive(false);
                    puzzle.OnSwapCountChanged -= RegisterSwapCountConstraint;
                    constraintCount.text = "";
                    break;
            }
        }

        private void RegisterSwapCountConstraint(int count)
        {
            constraintCount.text = count.ToString();
        }

        private IEnumerator ApplyHighConstraint()
        {
            Time.timeScale = 0f;
            
            int habitatCount = Enum.GetValues(typeof(HabitatMode)).Length;
            HabitatMode type = (HabitatMode)((StageManager.Instance.CurrentStage / 10) % habitatCount);
            SetHighConstraintText(type);
            highConstraintText.transform.parent.gameObject.SetActive(true);
            
            CanvasGroup cg = highConstraintText.GetComponentInParent<CanvasGroup>();
            Sequence sq = DOTween.Sequence();
            sq.SetUpdate(true);
            sq.Append(cg.DOFade(1f, 0.5f));
            sq.Append(cg.DOFade(0f, 0.5f));
            sq.Append(cg.DOFade(1f, 0.5f));
            sq.Append(cg.DOFade(0f, 0.5f));
            sq.Append(cg.DOFade(1f, 0.5f));

            yield return new WaitForSecondsRealtime(3f);
            
            HabitatModeManager.Instance.habitatMode = type;
            HabitatModeManager.Instance.ApplyHabitatModeEffect();

            highConstraintText.transform.parent.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        private void SetHighConstraintText(HabitatMode mode)
        {
            string key = mode switch
            {
                HabitatMode.MeadowMode => "MeadowHighConstraint",
                HabitatMode.OceanMode => "OceanHighConstraint",
                HabitatMode.DesertMode => "DesertHighConstraint",
                HabitatMode.ForestMode => "ForestHighConstraint",
                HabitatMode.PolarMode => "PolarHighConstraint",
                _ => string.Empty
            };

            highConstraintText.text = string.IsNullOrEmpty(key)
                ? string.Empty
                : LocalizationSettings.StringDatabase.GetLocalizedString(LocalizationTableName, key);
        }
    }
}
