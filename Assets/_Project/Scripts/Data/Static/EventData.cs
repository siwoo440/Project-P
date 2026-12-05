using System; // 선택지의 Unity 직렬화
using System.Collections.Generic; // 선택지 순서 보관
using UnityEngine; // 사건 원본 에셋과 Inspector 입력

namespace ProjectP.Data // 방 콘텐츠 원본
{ // 사건 데이터 영역 시작
    [CreateAssetMenu(fileName = "Event", menuName = "Project P/Event Data")] // 새 사건 에셋 생성 메뉴
    public sealed class EventData : ScriptableObject // 사건마다 다른 소개와 선택지
    { // 사건 원본 시작
        public const int MaxChoices = 3; // 현재 Gameplay 패널의 선택지 한도
        [SerializeField] private string id; // 스테이지 방에서 참조하는 사건 키
        [SerializeField] private string title; // 사건 제목
        [SerializeField, TextArea] private string description; // 선택 전 상황 소개
        [SerializeField] private List<EventChoice> choices = new List<EventChoice>(); // 표시 순서가 있는 선택지
        public string Id => id; // 원본 조회용 식별자
        public string Title => title; // 사건의 표시 이름
        public string Description => description; // 선택 전 상황
        public IReadOnlyList<EventChoice> Choices => choices; // 화면과 판정이 사용하는 선택지
    } // 사건 원본 끝

    [Serializable] // 사건에 직접 포함되는 선택지
    public sealed class EventChoice // 선택 조건과 실제 도전 효과의 설정
    { // 선택지 데이터 시작
        [SerializeField] private string id; // 선택 완료 시 남길 고유 키
        [SerializeField] private string label; // 선택 행동의 이름
        [SerializeField, TextArea] private string outcome; // 효과 안내 문구
        [SerializeField, Min(0)] private int cost; // 선택에 필요한 임시 재화
        [SerializeField] private bool requiresWound; // 체력이 감소한 경우에만 선택하는 조건
        [SerializeField, Range(0, 100)] private int healPercent; // 최대 체력 대비 즉시 회복량
        [SerializeField, Min(0)] private int currency; // 즉시 지급할 임시 재화
        [SerializeField] private TempBuff buff; // 선택에 따라 적용할 임시 효과
        [SerializeField, Min(0)] private int nextRoomCurrency; // 다음 방에서 한 번 찾을 재화
        public string Id => id; // 선택 결과 기록 키
        public string Label => label; // 버튼에 나오는 행동
        public string Outcome => outcome; // 데이터에 정의된 선택 효과 문구
        public int Cost => cost; // 필요한 임시 재화
        public bool RequiresWound => requiresWound; // 부상 여부의 필요 조건
        public int HealPercent => healPercent; // 구매와 독립된 체력 회복 비율
        public int Currency => currency; // 현재 지급되는 임시 재화
        public TempBuff Buff => buff; // 복사해서 적용할 선택 효과
        public int NextRoomCurrency => nextRoomCurrency; // 다음 이동에서 지급할 재화
    } // 선택지 데이터 끝
} // 사건 데이터 영역 끝
