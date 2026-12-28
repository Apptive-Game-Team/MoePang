using System;
using _01.Scripts._00.Manager;
using _01.Scripts._08.Utility;
using _01.Scripts._12.Backend;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class StageProgressTestWindow : EditorWindow
{
    private const int DefaultUnlockThrough = 41;
    private static bool _busy;
    private string _accountInput;
    private int _unlockThrough = DefaultUnlockThrough;
    private string _message;
    private MessageType _messageType;

    [MenuItem("Tools/MoePang/Stage Progress Test")]
    private static void Open()
    {
        GetWindow<StageProgressTestWindow>("Stage Progress Test");
    }

    private void OnEnable()
    {
        _accountInput = StageProgressTestSnapshot.RegisteredAccount;
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private void OnGUI()
    {
        string account = StageProgressTestSnapshot.RegisteredAccount;
        bool hasSnapshot = StageProgressTestSnapshot.Exists(account);
        GameManager game = GetActiveTestGame(account);

        EditorGUILayout.HelpBox("Play 모드에서 등록한 테스트 계정으로 로그인한 뒤 로비에서 사용하세요. 테스트로 추가 해금한 스테이지는 일반 플레이에서도 클리어 기록과 보상이 저장되지 않습니다.", MessageType.Info);

        using (new EditorGUI.DisabledScope(_busy || hasSnapshot))
        {
            _accountInput = EditorGUILayout.TextField("테스트 계정 Supabase UID", _accountInput);
            using (new EditorGUI.DisabledScope(!Guid.TryParse(_accountInput, out _)))
            {
                if (GUILayout.Button("테스트 계정 등록"))
                {
                    StageProgressTestSnapshot.RegisteredAccount = Guid.Parse(_accountInput).ToString();
                    SetMessage("이 Editor에 테스트 계정을 등록했습니다.", MessageType.Info);
                }
            }
        }

        string liveAccount = GetActiveAccount();
        using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(liveAccount)))
        {
            if (GUILayout.Button("현재 로그인 계정 UID 복사"))
            {
                EditorGUIUtility.systemCopyBuffer = liveAccount;
            }
        }

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(game == null || _busy))
        {
            _unlockThrough = EditorGUILayout.IntField("해금할 스테이지", _unlockThrough);
            using (new EditorGUI.DisabledScope(_unlockThrough < 1))
            {
                if (GUILayout.Button("지정 스테이지까지 해금"))
                {
                    ChangeProgress(game, account, _unlockThrough - 1, restore: false);
                }
            }

            using (new EditorGUI.DisabledScope(!hasSnapshot))
            {
                if (GUILayout.Button("원래 해금 범위와 선택 스테이지 복원"))
                {
                    ChangeProgress(game, account, 0, restore: true);
                }
            }
        }

        if (_busy)
        {
            EditorGUILayout.HelpBox("서버 진행도를 확인하는 중입니다.", MessageType.Info);
        }
        else if (!string.IsNullOrEmpty(_message))
        {
            EditorGUILayout.HelpBox(_message, _messageType);
        }
    }

    private static string GetActiveAccount()
    {
        SupabaseManager manager = SupabaseManager.Instance;
        if (!EditorApplication.isPlaying || manager == null || manager.Client?.Auth.CurrentSession == null)
        {
            return null;
        }

        return manager.Client.Auth.CurrentUser?.Id;
    }

    private static GameManager GetActiveTestGame(string account)
    {
        if (string.IsNullOrEmpty(account) || GetActiveAccount() != account || EditorApplication.isPaused ||
            SceneManager.GetActiveScene().name != SceneInfo.GetSceneName(SceneType.Main) || SceneFade.IsTransitioning)
        {
            return null;
        }

        GameManager game = GameManager.Instance;
        return game != null && game.isLoggedIn && !game.isTestMode && game.StageTestRepository != null ? game : null;
    }

    private async void ChangeProgress(GameManager game, string account, int target, bool restore)
    {
        if (_busy || GetActiveTestGame(account) != game || game == null)
        {
            return;
        }

        _busy = true;
        bool changeRequested = false;
        try
        {
            StageProgressTestSnapshot snapshot = StageProgressTestSnapshot.Load(account);
            await game.StageTestRepository.EditNormalProgressForTesting(account, current =>
            {
                if (GetActiveTestGame(account) != game)
                {
                    throw new InvalidOperationException("테스트 계정의 로비에서 다시 시도하세요.");
                }

                if (snapshot != null && current.MaxStage != snapshot.OriginalMax &&
                    current.MaxStage != snapshot.AppliedMax && current.MaxStage != snapshot.PendingMax)
                {
                    throw new InvalidOperationException("해금 범위가 테스트 도구 밖에서 변경되었습니다. 서버 진행도를 먼저 확인하세요.");
                }

                if (restore)
                {
                    if (snapshot == null)
                    {
                        throw new InvalidOperationException("복원할 테스트 시작 전 기록이 없습니다.");
                    }

                    if (current.MaxStage == snapshot.OriginalMax && current.SelectedStage == snapshot.OriginalSelection)
                    {
                        return null;
                    }

                    return (snapshot.OriginalMax, snapshot.OriginalSelection);
                }

                if (target <= current.MaxStage)
                {
                    return null;
                }

                if (current.SelectedStage < 0 || current.SelectedStage > current.MaxStage)
                {
                    throw new InvalidOperationException("서버 선택 스테이지가 해금 범위를 벗어났습니다.");
                }

                snapshot ??= new StageProgressTestSnapshot { OriginalMax = current.MaxStage, OriginalSelection = current.SelectedStage };
                snapshot.AppliedMax = current.MaxStage;
                snapshot.PendingMax = target;
                snapshot.Save(account);
                changeRequested = true;
                return (target, null);
            }, progress =>
            {
                if (restore)
                {
                    StageProgressTestSnapshot.Remove(account);
                }
                else if (changeRequested)
                {
                    snapshot.AppliedMax = progress.MaxStage;
                    snapshot.PendingMax = -1;
                    snapshot.Save(account);
                }

                if (GetActiveTestGame(account) == game)
                {
                    game.ApplyStageTestProgress(progress);
                }

                string action = restore ? "복원 완료" : "해금 범위 확인";
                SetMessage($"{action}. {progress.MaxStage + 1}스테이지까지 해금, {progress.SelectedStage + 1}스테이지 선택.", MessageType.Info);
            });
        }
        catch (InvalidOperationException e)
        {
            SetMessage(e.Message, MessageType.Error);
        }
        catch (Exception e)
        {
            SetMessage($"서버 진행도 확인에 실패했습니다. 저장된 복원값은 유지됩니다. ({e.GetType().Name})", MessageType.Error);
        }
        finally
        {
            _busy = false;
            if (this != null)
            {
                Repaint();
            }
        }
    }

    private void SetMessage(string message, MessageType type)
    {
        _message = message;
        _messageType = type;
    }
}
