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
        public string shopId; // 연결된 상점
        public string rewardId; // 연결된 방 보상
        public string entryCondition; // 방 진입 조건 식별자
        public string exitCondition; // 방 종료 조건 식별자
        public bool isEmpty; // 완료한 전투 뒤 적이 없는 상태
        public bool isRespawnedBattle; // 이 방의 최근 전투가 재등장인지 구분
        public int respawnRollCount; // 빈 방 재입장마다 쌓을 재등장 판정 횟수

        public bool IsBattle => roomType == RoomType.Battle || roomType == RoomType.EliteBattle || roomType == RoomType.Boss; // 적과 전투가 가능한 방 여부
        public RoomType VisibleType => isEmpty ? RoomType.Empty : roomType; // 이동 화면에 공개할 현재 방 유형
    } // 방 상태 데이터 끝
} // 맵 데이터 끝
