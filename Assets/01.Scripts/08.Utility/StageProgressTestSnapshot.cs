#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace _01.Scripts._08.Utility
{
    [Serializable]
    public sealed class StageProgressTestSnapshot
    {
        public int Version = 1;
        public int OriginalMax;
        public int OriginalSelection;
        public int AppliedMax;
        public int PendingMax = -1;

        private static string AccountKey => $"MoePang.StageProgressTest.{Application.dataPath}.Account";
        private static string SnapshotKey(string account) => $"MoePang.StageProgressTest.{Application.dataPath}.{account}.Snapshot";

        public static string RegisteredAccount
        {
            get => EditorPrefs.GetString(AccountKey, string.Empty);
            set => EditorPrefs.SetString(AccountKey, value);
        }

        public bool IncludesStage(int stageIndex)
        {
            return stageIndex > OriginalMax && stageIndex <= Math.Max(AppliedMax, PendingMax);
        }

        public static bool Exists(string account)
        {
            return !string.IsNullOrEmpty(account) && EditorPrefs.HasKey(SnapshotKey(account));
        }

        public static StageProgressTestSnapshot Load(string account)
        {
            if (!Exists(account))
            {
                return null;
            }

            var snapshot = JsonUtility.FromJson<StageProgressTestSnapshot>(EditorPrefs.GetString(SnapshotKey(account)));
            if (snapshot == null || snapshot.Version != 1 || snapshot.OriginalMax < 0 || snapshot.OriginalSelection < 0 ||
                snapshot.OriginalSelection > snapshot.OriginalMax || snapshot.AppliedMax < snapshot.OriginalMax || snapshot.PendingMax < -1)
            {
                throw new InvalidOperationException("저장된 복원 기록을 읽을 수 없습니다.");
            }

            return snapshot;
        }

        public void Save(string account)
        {
            EditorPrefs.SetString(SnapshotKey(account), JsonUtility.ToJson(this));
        }

        public static void Remove(string account)
        {
            EditorPrefs.DeleteKey(SnapshotKey(account));
        }
    }
}
#endif
