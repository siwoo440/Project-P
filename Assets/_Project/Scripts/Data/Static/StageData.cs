using System; // 방 후보의 직렬화
using System.Collections.Generic; // StageData의 방 풀과 적 그룹
using UnityEngine; // 스테이지 조정용 Unity 데이터 에셋

namespace ProjectP.Data // 스테이지 원본 데이터 영역
{ // 스테이지 데이터 시작
    [CreateAssetMenu(fileName = "Stage", menuName = "Project P/Stage Data")] // 에디터에서 새 스테이지 정의 생성
    public sealed class StageData : ScriptableObject // 전체 방 수와 랜덤 배치를 조정하는 원본
    { // 스테이지 에셋 시작
        public const int ChapterCount = 5; // 진행 가능한 전체 챕터 수
        public const int StagesPerChapter = 5; // 챕터 안의 스테이지 수
        [SerializeField] private string stageId; // 스테이지 식별자
        [SerializeField] private string chapterId; // 소속 챕터 식별자
        [SerializeField, Min(1)] private int stageIndexInChapter = 1; // 챕터 안의 스테이지 순번
        [SerializeField] private string planetId; // 별도 행성에 소속된 경우의 식별자
        [SerializeField, Min(0)] private int stageIndexInPlanet; // 행성 안의 스테이지 순번
        [SerializeField] private Sprite battleBackground; // 이 스테이지의 전투 배경 그림
        [SerializeField, Min(2)] private int minRoomCount = 6; // 입구를 포함한 전체 방의 최소 수
        [SerializeField, Min(2)] private int maxRoomCount = 8; // 미선택 방을 포함한 전체 방의 최대 수
        [SerializeField] private List<StageRoomDefinition> roomPool = new List<StageRoomDefinition>(); // 타입과 가중치가 있는 방 후보
        [SerializeField] private string bossRoomId; // 챕터 보스 방 후보 식별자
        [SerializeField] private string bossApproachEventRoomId; // 보스 경로의 사건 방 키
        [SerializeField] private StoryData arrivalStory; // 스테이지 입구의 지역 진입 장면
        [SerializeField] private StoryData coreStory; // 보스 승리 후 핵심 회복 장면
        [SerializeField] private CharacterData chapterUnlock; // 핵심 회복 시 함께 해금할 후보
        [SerializeField] private string rewardTableId; // 스테이지 보상 테이블 식별자
        [SerializeField, Min(1)] private int recommendedLevel = 1; // 스테이지 선택 화면 권장 레벨
        [SerializeField, Range(0f, 1f)] private float respawnChance; // 빈 전투 방 재진입 시 적 출현 확률
        [SerializeField] private bool completeOnGoalBattle; // 지정 프로토타입에서 목표 방 전투 승리로 클리어

        public string Id => stageId; // 스테이지 식별자
        public string ChapterId => chapterId; // 챕터 식별자
        public int ChapterNumber => !IsPlanetStage && chapterId != null && chapterId.StartsWith("CHAPTER_", StringComparison.Ordinal) // 캠페인의 표준 챕터 식별자 확인
            && int.TryParse(chapterId.AsSpan("CHAPTER_".Length), out var number) && number > 0 ? number : 0; // 유효한 챕터 진행 번호
        public int StageIndexInChapter => IsPlanetStage ? 0 : stageIndexInChapter; // 캠페인 챕터 안의 진행 순번
        public string PlanetId => planetId; // 소속 행성 식별자
        public int StageIndexInPlanet => stageIndexInPlanet; // 행성 안의 표시 순번
        public bool IsPlanetStage => !string.IsNullOrWhiteSpace(planetId); // 독립 행성 스테이지 여부
        public Sprite BattleBackground => battleBackground; // 일반 전투와 보스가 공유하는 배경 그림
        public int MinRoomCount => minRoomCount; // 생성할 전체 방 수의 하한
        public int MaxRoomCount => maxRoomCount; // 생성할 전체 방 수의 상한
        public IReadOnlyList<StageRoomDefinition> RoomPool => roomPool; // 무작위 방을 고를 후보 목록
        public string RewardTableId => rewardTableId; // 결과가 참조할 보상 테이블
        public int RecommendedLevel => recommendedLevel; // 권장 캐릭터 레벨
        public float RespawnChance => respawnChance; // 빈 방 한 번 방문의 적 재등장 확률
        public bool CompleteOnGoalBattle => completeOnGoalBattle; // 이 스테이지에 지정된 목표 방 종료 방식
        public StoryData ArrivalStory => arrivalStory; // 이 도전의 지역 진입 장면
        public StoryData CoreStory => coreStory; // 챕터 정산 전 핵심 회복 장면
        public CharacterData ChapterUnlock => chapterUnlock; // 챕터 클리어와 함께 등록할 캐릭터
        public StageRoomDefinition BossApproachEvent => string.IsNullOrWhiteSpace(bossApproachEventRoomId) ? null // 지정 경로 사건 사용 여부
            : roomPool.Find(room => room != null && room.Type == RoomType.Event && room.Id == bossApproachEventRoomId) // 지정한 사건 방 후보 조회
                ?? throw new InvalidOperationException($"보스 앞 사건 방 정의가 없습니다. {stageId}"); // 잘못된 챕터 연결 원본 안내

        public StageRoomDefinition BossRoom // 챕터 마지막 스테이지의 보스 방 후보
        { // 지정 보스 방 조회 시작
            get // 생성기가 사용할 보스 룸 데이터
            { // 보스 방 후보 결정 시작
                if (IsPlanetStage || stageIndexInChapter != StagesPerChapter) return null; // 캠페인 마지막 스테이지의 보스 방만 배치
                return roomPool.Find(room => room != null && room.Type == RoomType.Boss && room.Id == bossRoomId) // 등록된 보스 후보를 식별자로 조회
                    ?? throw new InvalidOperationException($"보스 방 정의가 없습니다. {stageId}"); // 보스 스테이지의 필수 데이터 검증
            } // 보스 방 후보 결정 끝
        } // 지정 보스 방 조회 끝
    } // 스테이지 에셋 끝

    [Serializable] // StageData 방 풀에서 직렬화하는 개별 후보
    public sealed class StageRoomDefinition // 생성 전 방 종류와 가중치, 콘텐츠 참조
    { // 방 후보 데이터 시작
        [SerializeField] private string roomId; // 방 후보 식별자
        [SerializeField] private RoomType roomType; // 플레이어가 이동 전에 확인할 방 종류
        [SerializeField, Min(0)] private int weight; // 일반 배치에서 선택할 상대 가중치
        [SerializeField] private string enemyGroupId; // 일반·정예·보스 전투의 적 그룹
        [SerializeField] private List<string> enemyIds; // 실제 전투에 넘길 적 식별자와 순서
        [SerializeField] private string eventId; // 이벤트 방의 콘텐츠 식별자
        [SerializeField] private string storyId; // 스토리 방의 장면 식별자
        [SerializeField, Range(0, 100)] private int recoveryPercent; // 메인 체력의 회복 비율
        [SerializeField] private string shopId; // 상점 방의 상품 풀 식별자
        [SerializeField] private string rewardId; // 해당 방의 보상 식별자
        [SerializeField] private string entryCondition; // 방 진입 제약을 지정할 식별자
        [SerializeField] private string exitCondition; // 방 종료 제약을 지정할 식별자

        public StageRoomDefinition(RoomType type, int weight, string enemyGroupId = null, IEnumerable<string> enemies = null) // 에셋 없이도 배치를 검증할 수 있는 방 후보
        { // 무작위 방 초기값 설정
            roomType = type; // 후보 방 종류 선택
            this.weight = weight; // 후보 선택 가중치
            this.enemyGroupId = enemyGroupId; // 선택한 적 그룹 식별자
            enemyIds = enemies == null ? null : new List<string>(enemies); // 적 순서의 독립 사본
        } // 무작위 방 초기값 설정 끝

        public string Id => roomId; // 원본 방 후보 식별자
        public RoomType Type => roomType; // 배치된 방의 원래 유형
        public int Weight => weight; // 무작위로 방을 고를 가중치
        public int RecoveryPercent => recoveryPercent; // 이전에 저장한 회복 방의 설정 복원

        public RoomData CreateRoom(int id, int x, int y) // 스테이지 원본을 실제 방 노드 한 곳으로 복사
        { // 방 사본 생성 시작
            return new RoomData // 이번 맵에서만 변경할 방
            { // 방 사본의 필드 시작
                roomId = id, // 맵 내의 고유 방 번호
                x = x, // 지도 가로 좌표
                y = y, // 지도 세로 좌표
                templateId = roomId, // 배치한 원본 후보의 식별자
                roomType = roomType, // 이번 노드의 원래 방 종류
                enemyGroupId = enemyGroupId, // 이번 방에 지정한 적 그룹
                enemyIds = enemyIds == null ? new List<string>() : new List<string>(enemyIds), // 배치할 적들의 순서
                eventId = eventId, // 선택한 이벤트 참조
                storyId = storyId, // 선택한 스토리 참조
                recoveryPercent = recoveryPercent, // 회복 방의 최대 체력 비율
                shopId = shopId, // 선택한 상품 풀 참조
                rewardId = rewardId, // 선택한 방 보상 참조
                entryCondition = entryCondition, // 방 내용에 정해진 진입 조건
                exitCondition = exitCondition // 방 내용에 정해진 종료 조건
            }; // 방 사본의 필드 끝
        } // 방 사본 생성 끝
    } // 방 후보 데이터 끝
} // 스테이지 데이터 끝
