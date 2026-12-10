using System;
using UnityEngine;

/// <summary>서식지별 전투 배경, 유닛 설명 배경, 아군 성 이미지를 보관합니다.</summary>
[CreateAssetMenu(fileName = "ChangableImageData", menuName = "Scriptable Objects/ChangableImageData")]
public class ChangableImageData : ScriptableObject
{
    [Serializable]
    public class HabitatImages
    {
        [Tooltip("전투 배경 Texture2D 또는 BattleCamera에 연결할 RenderTexture")] [SerializeField]
        private Texture battleTexture;

        [Tooltip("UnitDescription 씬의 CommonCanvas/BackgroundCanvas/BackgroundImage에 표시할 스프라이트")] [SerializeField]
        private Sprite descriptionBackground;

        [Tooltip("전투 씬의 FriendlyCastle에 표시할 스프라이트")] [SerializeField]
        private Sprite castleSprite;

        public Texture BattleTexture => battleTexture;
        public Sprite DescriptionBackground => descriptionBackground;
        public Sprite CastleSprite => castleSprite;
    }

    [Header("Meadow / 초원")] [SerializeField]
    private HabitatImages meadow = new();

    [Header("Ocean / 바다")] [SerializeField]
    private HabitatImages ocean = new();

    [Header("Desert / 사막")] [SerializeField]
    private HabitatImages desert = new();

    [Header("Forest / 숲")] [SerializeField]
    private HabitatImages forest = new();

    [Header("Polar / 극지방")] [SerializeField]
    private HabitatImages polar = new();

    public HabitatImages GetImages(Habitat habitat)
    {
        return habitat switch
        {
            Habitat.Meadow => meadow,
            Habitat.Ocean => ocean,
            Habitat.Desert => desert,
            Habitat.Forest => forest,
            Habitat.Polar => polar,
            _ => null
        };
    }
}
