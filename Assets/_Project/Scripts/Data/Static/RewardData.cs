using UnityEngine; // 보상 수치를 편집할 데이터 에셋

namespace ProjectP.Data // 보상 원본 데이터 영역
{ // 보상 원본 시작
    public readonly struct RewardValues // 전투 또는 스테이지에 지급할 공통 수치
    { // 보상 수치 시작
        public RewardValues(int runCurrency, int experience, int growthCurrency, int firstClearBonus, TempBuff buff = null) // 보상 원본에서 값을 읽어 생성
        { // 보상 값 초기화 시작
            RunCurrency = runCurrency; // 스테이지 임시 재화
            Experience = experience; // 성장에 쓸 경험치
            GrowthCurrency = growthCurrency; // 공용 영구 성장 재화
            FirstClearBonus = firstClearBonus; // 최초 클리어 추가 성장 재화
            Buff = buff; // 지급 시 복사할 임시 강화 원본
        } // 보상 값 초기화 끝

        public int RunCurrency { get; } // 지급할 RunCurrency
        public int Experience { get; } // 편성에 정산할 경험치
        public int GrowthCurrency { get; } // 성장 재화 지급량
        public int FirstClearBonus { get; } // 스테이지 첫 클리어 추가량
        public TempBuff Buff { get; } // 선택적인 임시 강화
    } // 보상 수치 끝

    [CreateAssetMenu(fileName = "Reward", menuName = "Project P/Reward Data")] // 보상을 데이터로 조정하는 메뉴
    public sealed class RewardData : ScriptableObject // 방 또는 스테이지가 참조하는 보상표
    { // 보상 에셋 시작
        [SerializeField] private string id; // 방과 스테이지가 참조할 식별자
        [SerializeField, Min(0)] private int runCurrency; // 보상으로 지급할 임시 재화
        [SerializeField, Min(0)] private int experience; // 정산까지 누적할 경험치
        [SerializeField, Min(0)] private int growthCurrency; // 정산까지 누적할 성장 재화
        [SerializeField, Min(0)] private int firstClearBonus; // 최초 스테이지 완료 때 지급할 추가 재화
        [SerializeField] private TempBuff buff; // 정의된 경우에만 지급할 임시 강화

        public string Id => id; // 보상 조회 식별자
        public RewardValues Values => new RewardValues(runCurrency, experience, growthCurrency, firstClearBonus, buff); // 보상 계산부에 전달할 값
    } // 보상 에셋 끝
} // 보상 원본 끝
