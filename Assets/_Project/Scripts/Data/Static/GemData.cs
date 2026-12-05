using UnityEngine;

namespace ProjectP.Data
{
    /// <summary>
    /// 보석 1종의 정의. 기획서 5.2 / 10.2
    /// 색만으로 구분하지 않도록 종류마다 고유 아이콘을 함께 쓴다.
    /// 8일차에 효과 계수를 이 에셋에 추가한다.
    /// </summary>
    [CreateAssetMenu(fileName = "Gem", menuName = "Project P/Gem Data")]
    public class GemData : ScriptableObject
    {
        [SerializeField] private GemType type;
        [SerializeField] private string displayName;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Color iconColor = Color.white;
        [SerializeField] private Sprite icon;
        [SerializeField] private Sprite boardArtwork; // 퍼즐판에 표시하는 배경 없는 보석 그림
        [SerializeField] private Sprite selectionImpact; // 보석을 이을 때 표시하는 투명 효과

        [Tooltip("무작위 생성 가중치. 0이면 무작위로 나오지 않는다. 기획서 5.2 공란 → 5종 균등(20)으로 시작.")]
        [Min(0)] [SerializeField] private int spawnWeight = 20;

        [Tooltip("물리·마법은 공격력, 회복은 최대 체력에 곱하는 계수. 혼돈·균형은 PuzzleConfig 수치를 사용.")] // 기획서 4.1.2 효과 기준
        [Min(0f)] [SerializeField] private float effectCoefficient = 1f;

        public GemType Type => type;
        public string DisplayName => displayName;
        public Color Color => color;
        public Color IconColor => iconColor;
        public Sprite Icon => icon;
        public Sprite BoardArtwork => boardArtwork; // 새 퍼즐 그림을 선택할 원본
        public Sprite SelectionImpact => selectionImpact; // 선택한 칸에 겹쳐 그리는 효과 원본
        public int SpawnWeight => spawnWeight;
        public float EffectCoefficient => effectCoefficient;
    }
}
