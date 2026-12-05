using System; // 시드 기반 난수와 방 범위 확인
using System.Collections.Generic; // 방 그래프와 방 후보
using System.Linq; // 연결 가능한 끝방과 가중치 목록 계산
using ProjectP.Data; // 방 템플릿과 세션 맵

namespace ProjectP.Gameplay.Room // 무작위 맵 생성 영역
{ // 맵 생성 영역 시작
    public static class StageMapGenerator // 모든 방이 연결된 그리드 맵 생성
    { // 맵 생성 규칙 시작
        public const int MaxConnections = 3; // 방 하나의 이동 방향 상한
        private static readonly (int X, int Y)[] Directions = { (0, 1), (1, 0), (0, -1), (-1, 0) }; // 상하좌우의 격자 이동

        public static StageMap Generate(int seed, int minRoomCount, int maxRoomCount, IReadOnlyList<StageRoomDefinition> pool, float respawnChance, StageRoomDefinition boss = null, bool combatGoal = false, StageRoomDefinition approachEvent = null) // 정해진 시드의 새 맵 생성
        { // 스테이지 맵 생성 시작
            if (minRoomCount < 2 || maxRoomCount < minRoomCount || maxRoomCount == int.MaxValue) throw new ArgumentOutOfRangeException(nameof(minRoomCount)); // 범위 내에서 입구와 목표 후보 배치 가능 여부
            if (pool == null) throw new ArgumentNullException(nameof(pool)); // 생성할 방 후보 필수
            var ordinary = pool.Where(room => room != null && room.Weight > 0 && room.Type != RoomType.Boss && room.Type != RoomType.Empty).ToArray(); // 가중치가 있는 일반 방 후보
            var battles = ordinary.Where(room => room.Type == RoomType.Battle || room.Type == RoomType.EliteBattle).ToArray(); // 일반 스테이지의 전투 방 보장 후보
            if (ordinary.Length == 0 || (boss == null && battles.Length == 0)) throw new ArgumentException("유효한 일반 방과 전투 방을 확인하세요.", nameof(pool)); // 전투 목표를 구성할 수 있는지 확인
            var random = new Random(seed); // 이 맵 생성 전용 난수
            var roomCount = random.Next(minRoomCount, maxRoomCount + 1); // 선택하지 않은 방까지 포함한 전체 수
            var map = new StageMap { respawnChance = Math.Clamp(respawnChance, 0f, 1f) }; // 도전 동안 유지하는 빈 방 재등장 설정
            map.rooms.Add(new RoomData { roomId = 0, roomType = RoomType.Empty }); // 모든 스테이지의 안전한 입구
            var occupied = new HashSet<(int X, int Y)> { (0, 0) }; // 겹치지 않도록 이미 쓴 좌표 기록
            for (var i = 1; i < roomCount; i++) // 입구에서 늘려 나갈 방 배치
            { // 다음 방 배치 시작
                var slot = ChooseOpenSlot(map.rooms, occupied, random); // 기존 방에서 연결할 수 있는 자리
                var room = Pick(ordinary, random).CreateRoom(i, slot.X, slot.Y); // 가중치로 고른 방을 선택한 좌표에 생성
                map.rooms[slot.Parent].connectedRoomIds.Add(i); // 기존 방에서 새 방으로 이동 가능
                room.connectedRoomIds.Add(slot.Parent); // 새 방에서 왔던 방으로 되돌아가기
                map.rooms.Add(room); // 새 방을 전체 맵에 추가
                occupied.Add((slot.X, slot.Y)); // 다른 방이 같은 좌표를 쓰지 않도록 표시
            } // 다음 방 배치 끝

            var ends = map.rooms.Where(room => room.roomId > 0 && room.connectedRoomIds.Count == 1).ToArray(); // 입구를 제외한 막다른 방 후보
            if (approachEvent != null) ends = ends.Where(room => room.connectedRoomIds[0] != 0).ToArray(); // 보스 앞 사건이 들어갈 중간 방을 확보
            if (ends.Length == 0) throw new InvalidOperationException("보스와 사건을 배치할 연결 방이 부족합니다."); // 장면 진행을 연결할 수 없는 맵 설정
            var goal = ends[random.Next(ends.Length)]; // 연결된 끝방 중 목표 후보 선택
            map.goalRoomId = goal.roomId; // 입구에서 도달할 목표 후보 저장
            if (approachEvent != null) ReplaceRoom(map, map.rooms[goal.connectedRoomIds[0]], approachEvent); // 보스에 가기 전에 해결하는 사건 방 배치
            if (boss != null) ReplaceRoom(map, goal, boss); // 챕터 보스는 목표 끝방에 배치
            else if ((combatGoal && !goal.IsBattle) || !map.rooms.Any(room => room.IsBattle)) ReplaceRoom(map, goal, Pick(battles, random)); // 지정된 목표 전투나 맵의 유일한 전투 확보
            return map; // 전체 연결과 배치가 완성된 맵
        } // 스테이지 맵 생성 끝

        private static (int Parent, int X, int Y) ChooseOpenSlot(List<RoomData> rooms, HashSet<(int X, int Y)> occupied, Random random) // 현재 연결에서 확장할 방향 선택
        { // 빈 위치 탐색 시작
            var options = new List<(int Parent, int X, int Y)>(); // 새 방을 연결할 수 있는 방향과 위치
            foreach (var room in rooms) // 배치한 방마다 연결 상한 확인
            { // 기존 방의 빈 방향 검사 시작
                if (room.connectedRoomIds.Count >= MaxConnections) continue; // 최대 연결 수에 도달한 방 제외
                foreach (var direction in Directions) // 현재 방의 상하좌우 검사
                { // 단일 이동 방향 확인 시작
                    var x = room.x + direction.X; // 연결할 방의 가로 좌표
                    var y = room.y + direction.Y; // 연결할 방의 세로 좌표
                    if (!occupied.Contains((x, y))) options.Add((room.roomId, x, y)); // 겹치지 않는 방향 등록
                } // 단일 이동 방향 확인 끝
            } // 기존 방의 빈 방향 검사 끝
            return options[random.Next(options.Count)]; // 전체 연결 후보 중 한 방향 선택
        } // 빈 위치 탐색 끝

        private static StageRoomDefinition Pick(StageRoomDefinition[] pool, Random random) // 정수 가중치로 방 후보 하나 추출
        { // 방 유형 추첨 시작
            var roll = random.Next(pool.Sum(room => room.Weight)); // 전체 가중치 범위에서 한 칸 추첨
            foreach (var room in pool) // 각 방의 가중치가 차지하는 구간 검사
            { // 가중치 구간 검사 시작
                if (roll < room.Weight) return room; // 이번 추첨의 방 후보
                roll -= room.Weight; // 다음 방의 가중치 구간으로 이동
            } // 가중치 구간 검사 끝
            throw new InvalidOperationException("방 가중치 범위를 벗어났습니다."); // 생성 데이터가 어긋난 경우 검출
        } // 방 유형 추첨 끝

        private static void ReplaceRoom(StageMap map, RoomData current, StageRoomDefinition template) // 지정 끝방의 연결과 좌표를 유지한 타입 교체
        { // 목표 후보 교체 시작
            var room = template.CreateRoom(current.roomId, current.x, current.y); // 지정한 보스 또는 전투 룸 사본 생성
            room.connectedRoomIds = current.connectedRoomIds; // 이미 구성한 왕복 연결 유지
            map.rooms[room.roomId] = room; // 같은 위치의 실제 방으로 반영
        } // 목표 후보 교체 끝
    } // 맵 생성 규칙 끝
} // 맵 생성 영역 끝
