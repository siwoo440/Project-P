using System; // 세션에 저장할 방 직렬화
using System.Collections.Generic; // 연결 방향과 전투 적 목록

namespace ProjectP.Data // 런타임 탐험 데이터 영역
{ // 맵 데이터 시작
    [Serializable] // 추후 이어하기용 세션과 함께 보관
    public sealed class StageMap // 입구와 미방문 방을 포함한 전체 지도
    { // 스테이지 맵 시작
        public List<RoomData> rooms = new List<RoomData>(); // 입구 0부터 이어진 전체 방
        public int goalRoomId; // 입구에서 도달할 수 있는 목표 후보
        public float respawnChance; // 이번 스테이지에서 유지할 빈 방 재등장 확률
    } // 스테이지 맵 끝

    [Serializable] // 방 진입 정보와 전투 유무를 세션으로 저장
    public sealed class RoomData // 생성된 방 한 곳의 연결 상태와 콘텐츠
    { // 방 상태 데이터 시작
        public int roomId; // 세션 맵에서의 방 번호
        public int x; // 지도 가로 좌표
        public int y; // 지도 세로 좌표
        public string templateId; // 생성할 때 고른 방 원본
        public RoomType roomType; // 이 방의 원래 유형
        public List<int> connectedRoomIds = new List<int>(); // 상하좌우로 연결된 방 번호
        public string enemyGroupId; // 지정된 적 그룹 식별자
        public List<string> enemyIds = new List<string>(); // 적 배치 순서
        public string eventId; // 연결된 이벤트
        public string eventChoiceId; // 처리한 사건의 선택 결과
        public string storyId; // 방에서 읽을 스토리 식별자
        public int storyPage; // 이어하기에서 복원할 현재 페이지
        public int recoveryPercent; // 현재 회복 방의 최대 체력 비율
        public string shopId; // 연결된 상점
        public string rewardId; // 연결된 방 보상
        public string entryCondition; // 방 진입 조건 식별자
        public string exitCondition; // 방 종료 조건 식별자
        public bool isEmpty; // 전투나 상호작용을 완료한 빈 방 상태
        public bool isRespawnedBattle; // 이 방의 최근 전투가 재등장인지 구분
        public int respawnRollCount; // 빈 방 재입장마다 쌓을 재등장 판정 횟수

        public bool IsBattle => roomType == RoomType.Battle || roomType == RoomType.EliteBattle || roomType == RoomType.Boss; // 적과 전투가 가능한 방 여부
        public RoomType VisibleType => isEmpty ? RoomType.Empty : roomType; // 이동 화면에 공개할 현재 방 유형
    } // 방 상태 데이터 끝

    [Serializable] // 현재 조우의 진입과 완료 상태를 세션에 보관
    public sealed class RoomBattleProgress // 같은 방에서도 조우마다 한 번 기록되는 전투
    { // 전투 기록 시작
        public int roomId; // 전투가 열린 방 번호
        public int number; // 같은 방의 최초 및 재등장 전투 순번
        public int entryPlayerHp; // 새 보드 재도전에 복원할 진입 체력
        public int boardAttempts; // 같은 전투에서 연 보드의 수
        public bool respawned; // 재등장 보상에 사용할 조우 분류
        public bool cleared; // 실제로 승리해 빈 방으로 전환한 상태
        public bool rewardClaimed; // 보상 지급 여부를 기록할 조우별 값
        public int grantedRunCurrency; // 이번 조우에서 실제로 지급한 임시 재화
    } // 전투 기록 끝

    [Serializable] // 스테이지 진행 동안 방별 상점 방문 상태 보관
    public sealed class RoomShopProgress // 상품 갱신과 구매를 같은 방에서 유지하는 상태
    { // 상점 기록 시작
        public const int SlotCount = 4; // 기획서의 상점 진열 슬롯 수
        public int roomId; // 이 상품 목록을 가진 방 번호
        public bool refreshUsed; // 이번 상점의 1회 갱신 사용 여부
        public List<RoomShopOffer> offers = new List<RoomShopOffer>(); // 현재 상품 슬롯을 표시 순서로 보관
    } // 상점 기록 끝

    [Serializable] // 상점을 나갔다 와도 같은 상품과 가격 유지
    public sealed class RoomShopOffer // 상점 슬롯 하나의 상품과 구매 기록
    { // 상품 슬롯 데이터 시작
        public string itemId; // 현재 슬롯에 배치된 상품 식별자
        public int price; // 이 슬롯의 확정 가격
        public bool purchased; // 구입해서 비활성화된 슬롯 여부
    } // 상품 슬롯 데이터 끝
} // 맵 데이터 끝
