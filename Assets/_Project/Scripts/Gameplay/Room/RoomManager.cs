using System; // 방 재등장에 쓰는 재현 가능한 난수
using System.Collections.Generic; // 현재 방과 연결된 방 목록
using ProjectP.Data; // 세션이 소유하는 연결 맵과 방 상태

namespace ProjectP.Gameplay.Room // 스테이지 방 이동 영역
{ // 방 이동 영역 시작
    public sealed class RoomManager // 연결된 방의 왕복 이동과 빈 방 재등장 처리
    { // 방 관리자 시작
        private readonly SessionData session; // 방문 기록과 방 상태를 보관하는 실제 세션

        public RoomManager(SessionData session, StageData definition) // 기존 맵 또는 새 스테이지의 방 맵 준비
        { // 방 맵 초기화 시작
            this.session = session; // 같은 도전 세션의 방 데이터 사용
            session.visitedPath ??= new List<int>(); // 이전 세션의 비어 있는 이동 기록 초기화
            if ((session.map?.rooms == null || session.map.rooms.Count == 0) && definition != null) // 이전에 유효한 맵이 만들어지지 않은 경우
            { // 첫 맵 생성 시작
                session.map = StageMapGenerator.Generate(RunRandom.MapSeed(session.runSeed), definition.MinRoomCount, definition.MaxRoomCount, definition.RoomPool, definition.RespawnChance, definition.BossRoom, definition.CompleteOnGoalBattle, definition.BossApproachEvent); // 전체 맵과 보스 진입 전 사건 방 생성
                session.currentRoomIndex = 0; // 새 스테이지의 입구 방
                if (definition.ArrivalStory != null) // 줄거리가 지정된 스테이지의 첫 진입
                { // 지역 진입 스토리 배치 시작
                    Current.roomType = RoomType.Story; // 기존 입구에서 같은 씬의 이야기 열기
                    Current.storyId = definition.ArrivalStory.Id; // 지정한 지역 이야기 원본
                    session.gameplayState = GameplayStateType.Story; // 첫 체크포인트부터 장면 진행 상태 저장
                } // 지역 진입 스토리 배치 끝
            } // 첫 맵 생성 끝
            if (Current != null && session.visitedPath.Count == 0) session.visitedPath.Add(session.currentRoomIndex); // 시작 방을 방문 기록에 포함
        } // 방 맵 초기화 끝

        public RoomData Current => GetRoom(session.currentRoomIndex); // 플레이어가 현재 위치한 방
        public IReadOnlyList<int> Connections => (IReadOnlyList<int>)Current?.connectedRoomIds ?? Array.Empty<int>(); // 이동할 수 있는 방 번호 목록

        public RoomData GetConnectedRoomInDirection(int xOffset, int yOffset) // 목록 위치와 별개인 방향별 이웃 조회
        { // 현재 위치의 방향 검색 시작
            var current = Current; // 출발할 격자 좌표
            if (current == null) return null; // 현재 위치가 없는 경우 이동 불가
            foreach (var id in Connections) // 실제로 통로가 연결된 이웃만 검사
            { // 방향 비교 시작
                var neighbor = GetRoom(id); // 연결된 이웃 방 원본
                if (neighbor != null && neighbor.x == current.x + xOffset && neighbor.y == current.y + yOffset) return neighbor; // 지정 방향의 연결만 반환
            } // 방향 비교 끝
            return null; // 현재 위치에 해당하는 방향이 없음
        } // 현재 위치의 방향 검색 끝

        public RoomData GetRoom(int id) // 생성 맵에 포함된 방 번호 조회
        { // 방 조회 시작
            var rooms = session.map?.rooms; // 세션의 전체 방 목록
            return rooms != null && id >= 0 && id < rooms.Count ? rooms[id] : null; // 맵에 존재하는 방만 반환
        } // 방 조회 끝

        internal bool TryMoveTo(int id) // 현재 방과 직접 연결된 곳으로 이동
        { // 연결 방 이동 시작
            var destination = GetRoom(id); // 연결을 검증할 목적지
            if (destination == null || Current?.connectedRoomIds.Contains(id) != true) return false; // 맵 밖이나 연결 없이 선택한 방 거부
            session.currentRoomIndex = id; // 실제 새 방으로 현재 위치 변경
            session.visitedPath.Add(id); // 뒤로 가기와 재방문을 포함한 경로 열람
            if (destination.IsBattle && destination.isEmpty) RollRespawn(destination); // 클리어한 빈 전투 방 재입장에서만 판정
            return true; // 연결된 방으로 이동 성공
        } // 연결 방 이동 끝

        internal void MarkBattleCleared() // 전투 승리를 현재 방의 실제 상태에 반영
        { // 빈 방 처리 시작
            if (Current?.IsBattle == true) Current.isEmpty = true; // 완료한 전투 방에서 적 제거
        } // 빈 방 처리 끝

        private void RollRespawn(RoomData room) // 한 번의 빈 방 재입장에 한 번만 재등장 판정
        { // 재등장 판정 시작
            room.respawnRollCount++; // 동일한 방의 새 방문 시도 번호 저장
            var seed = RunRandom.RespawnSeed(session.runSeed, room.roomId, room.respawnRollCount); // 맵과 보드에서 분리한 방 재등장 시드
            var respawned = new Random(seed).NextDouble() < session.map.respawnChance; // 설정 확률에 따른 이번 방문 결과
            room.isRespawnedBattle = respawned; // 재등장 전투 여부 기록
            room.isEmpty = !respawned; // 적이 나왔을 때 실제 전투 방 활성화
        } // 재등장 판정 끝
    } // 방 관리자 끝
} // 방 이동 영역 끝
