using _01.Scripts._00.Manager;
using _01.Scripts._04.UI.MainScene.Profile;
using _01.Scripts._12.Backend;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace _01.Scripts._04.UI.MainScene.Ranking
{
    public class RankingUI : MonoBehaviour
    {
        [Header("Ranking UI")]
        [SerializeField] private GameObject rankingPanel;
        [SerializeField] private GameObject rankingUserPrefab;
        [SerializeField] private List<GameObject> topRankingUsers;
        [SerializeField] private RankerProfileUI rankerUI;
        [SerializeField] private RankingUserData myRanking;

        [Header("Avatar")]
        [SerializeField] private AvatarDatabase avatarDatabase;

#if UNITY_EDITOR
        [SerializeField] private bool usePreviewData;
#endif

        private const int RankingCount = 1000;
        private int _loadVersion;

        internal bool UsesPreviewData
        {
            get
            {
#if UNITY_EDITOR
                return usePreviewData;
#else
                return false;
#endif
            }
        }

        private async void OnEnable()
        {
            int loadVersion = ++_loadVersion;

            try
            {
#if UNITY_EDITOR
                if (UsesPreviewData)
                {
                    List<RankingEntry> entries = CreatePreviewRanking();
                    SetMyRanking(entries[7]);
                    await PopulateRanking(entries, loadVersion);
                    return;
                }
#endif

                await SupabaseManager.Instance.InitializationTask;
                if (!IsCurrentLoad(loadVersion))
                {
                    return;
                }

                await GetUserStageRanking(loadVersion);
                if (IsCurrentLoad(loadVersion))
                {
                    await GetStageRanking(loadVersion);
                }
            }
            catch (Exception e)
            {
                if (IsCurrentLoad(loadVersion))
                {
                    Debug.LogError($"Ranking Load Failed: {e}");
                }
            }
        }

        private void OnDisable()
        {
            _loadVersion++;

            foreach (GameObject ranker in topRankingUsers)
            {
                ranker.SetActive(false);
            }

            myRanking.gameObject.SetActive(false);
            rankerUI.gameObject.SetActive(false);

            foreach (Transform child in rankingPanel.transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private bool IsCurrentLoad(int loadVersion)
        {
            return this && isActiveAndEnabled && _loadVersion == loadVersion;
        }

        private async Task GetStageRanking(int loadVersion)
        {
            var client = SupabaseManager.Instance.Client;
            var response = await client.Rpc("get_stage_ranking", new { p_limit = RankingCount });

            if (!IsCurrentLoad(loadVersion) || response.Content == null)
            {
                return;
            }

            List<RankingEntry> rankingList = JsonConvert.DeserializeObject<List<RankingEntry>>(response.Content);
            if (rankingList == null)
            {
                Debug.LogError("Ranking JSON Parse Failed");
                return;
            }

            await PopulateRanking(rankingList, loadVersion);
        }

        private async Task PopulateRanking(IReadOnlyList<RankingEntry> rankingList, int loadVersion)
        {
            var avatarTasks = new List<Task>();
            int podiumCount = Math.Min(topRankingUsers.Count, rankingList.Count);

            for (int i = 0; i < podiumCount; i++)
            {
                RankingEntry entry = rankingList[i];
                GameObject ranker = topRankingUsers[i];
                Image image = ranker.GetComponent<Image>();
                Button button = ranker.GetComponent<Button>();

                image.sprite = avatarDatabase.GetAvatar(entry.AvatarId);
                ranker.GetComponentInChildren<TextMeshProUGUI>().text = entry.Nickname;
                BindProfile(button, entry, () => image.sprite);

                if (entry.IsGoogleAvatar && !string.IsNullOrEmpty(entry.GoogleAvatarUrl))
                {
                    avatarTasks.Add(ApplyGoogleAvatarAsync(entry.GoogleAvatarUrl, loadVersion, sprite =>
                    {
                        image.sprite = sprite;
                    }));
                }

                ranker.SetActive(true);
            }

            for (int i = podiumCount; i < rankingList.Count; i++)
            {
                RankingEntry entry = rankingList[i];
                GameObject row = Instantiate(rankingUserPrefab, rankingPanel.transform);
                RankingUserData userData = row.GetComponent<RankingUserData>();

                Sprite avatar = avatarDatabase.GetAvatar(entry.AvatarId);
                userData.ProfileSetting((int)entry.Ranking, avatar, entry.Nickname, entry.MaxStage, entry.MinUsedTime);

                Button button = userData.GetComponent<Button>() ?? userData.gameObject.AddComponent<Button>();
                button.targetGraphic = userData.GetComponent<Graphic>() ?? userData.GetComponentInChildren<Graphic>();
                BindProfile(button, entry, () => userData.ProfileSprite);

                if (entry.IsGoogleAvatar && !string.IsNullOrEmpty(entry.GoogleAvatarUrl))
                {
                    avatarTasks.Add(ApplyGoogleAvatarAsync(entry.GoogleAvatarUrl, loadVersion, userData.SetProfileImage));
                }
            }

            await Task.WhenAll(avatarTasks);
        }

        private async Task GetUserStageRanking(int loadVersion)
        {
            var client = SupabaseManager.Instance.Client;
            var user = client.Auth.CurrentUser;
            if (user == null)
            {
                return;
            }

            var response = await client.Rpc("get_user_stage_ranking", new { p_user_id = user.Id });
            if (!IsCurrentLoad(loadVersion) || response.Content == null)
            {
                return;
            }

            List<RankingEntry> entries = JsonConvert.DeserializeObject<List<RankingEntry>>(response.Content);
            if (entries != null && entries.Count > 0)
            {
                SetMyRanking(entries[0]);
            }
        }

        private void SetMyRanking(RankingEntry entry)
        {
            Sprite avatar = avatarDatabase.GetAvatar(entry.AvatarId);
            if (entry.IsGoogleAvatar && GameManager.Instance.googleAvatarSprite)
            {
                avatar = GameManager.Instance.googleAvatarSprite;
            }

            myRanking.ProfileSetting((int)entry.Ranking, avatar, entry.Nickname, entry.MaxStage, entry.MinUsedTime);
            myRanking.gameObject.SetActive(true);
        }

        private void BindProfile(Button button, RankingEntry entry, Func<Sprite> getAvatar)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                if (SoundManager.Instance)
                {
                    SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
                }

                rankerUI.InitialSetting(entry, getAvatar());
                rankerUI.gameObject.SetActive(true);
            });
        }

#if UNITY_EDITOR
        private static List<RankingEntry> CreatePreviewRanking()
        {
            string[] nicknames =
            {
                "ForestPaw", "RiverOtter", "SunlitMeadow", "Pebble", "MossRunner", "CloudBerry",
                "StarWhisker", "My Preview", "LittleFox", "MapleTrail", "DewDrop", "NightBloom"
            };

            var entries = new List<RankingEntry>(nicknames.Length);
            for (int i = 0; i < nicknames.Length; i++)
            {
                entries.Add(new RankingEntry
                {
                    Ranking = i + 1,
                    UserId = $"ranking-preview-{i + 1}",
                    Nickname = nicknames[i],
                    Comment = "Ranking preview",
                    MaxStage = 78 - i * 4,
                    MinUsedTime = 24.75f + i * 1.63f,
                    AvatarId = i,
                    StageProgress = new Dictionary<int, int>
                    {
                        { 1, i % 5 },
                        { 2, (i + 1) % 5 },
                        { 3, (i + 2) % 5 },
                        { 4, (i + 3) % 5 },
                        { 5, (i + 4) % 5 }
                    }
                });
            }

            return entries;
        }
#endif

        private async Task ApplyGoogleAvatarAsync(string imageUrl, int loadVersion, Action<Sprite> applySprite)
        {
            try
            {
                Sprite sprite = await LoadGoogleAvatarAsync(imageUrl);
                if (!sprite)
                {
                    return;
                }

                if (IsCurrentLoad(loadVersion))
                {
                    applySprite(sprite);
                }
                else
                {
                    Destroy(sprite.texture);
                    Destroy(sprite);
                }
            }
            catch (Exception e)
            {
                if (IsCurrentLoad(loadVersion))
                {
                    Debug.LogWarning($"Google Avatar Load Failed: {e.Message}");
                }
            }
        }

        private async Task<Sprite> LoadGoogleAvatarAsync(string imageUrl)
        {
            using UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl);
            request.timeout = 10;

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Google Avatar Load Failed: {request.error}");
                return null;
            }

            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            if (!texture)
            {
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
        }
    }
}
