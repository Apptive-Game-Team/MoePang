using UnityEngine;

/// <summary>각 서식지의 1~10번째 스테이지에 표시할 디오라마를 순서대로 보관합니다.</summary>
[CreateAssetMenu(fileName = "DioramaData", menuName = "Scriptable Objects/DioramaData")]
public class DioramaData : ScriptableObject
{
    [Header("Meadow / 초원 (1~10)")] [SerializeField]
    private Sprite[] meadow = new Sprite[10];

    [Header("Ocean / 바다 (11~20)")] [SerializeField]
    private Sprite[] ocean = new Sprite[10];

    [Header("Desert / 사막 (21~30)")] [SerializeField]
    private Sprite[] desert = new Sprite[10];

    [Header("Forest / 숲 (31~40)")] [SerializeField]
    private Sprite[] forest = new Sprite[10];

    [Header("Polar / 극지방 (41~50)")] [SerializeField]
    private Sprite[] polar = new Sprite[10];

    /// <param name="index">서식지 안에서 0부터 시작하는 스테이지 순서입니다.</param>
    public Sprite GetSprite(Habitat habitat, int index)
    {
        Sprite[] sprites = habitat switch
        {
            Habitat.Meadow => meadow,
            Habitat.Ocean => ocean,
            Habitat.Desert => desert,
            Habitat.Forest => forest,
            Habitat.Polar => polar,
            _ => null
        };

        return sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;
    }
}
