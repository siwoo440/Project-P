using System.Collections.Generic; // 이미 방문한 방 번호 집합
using ProjectP.Data; // 현재 도전의 지도와 방문 기록
using UnityEngine; // 지도 사각형과 색
using UnityEngine.UI; // 입력 없는 미니맵 그래픽

namespace ProjectP.Gameplay.Stage // Gameplay 화면 영역
{ // 미니맵 영역 시작
    [RequireComponent(typeof(CanvasRenderer))] // 맵 도형을 UI 캔버스에 출력할 렌더러
    public sealed class GameplayMinimapView : MaskableGraphic // 방문한 방과 현재 위치의 작은 격자 지도
    { // 미니맵 그래픽 시작
        public const float ReferenceSize = 132f; // 기존 미니맵의 기준 변 길이
        private static readonly Color32 PathColor = new Color32(109, 119, 149, 255); // 지나간 연결의 색
        private static readonly Color32 VisitedColor = new Color32(164, 176, 206, 255); // 방문한 방의 색
        private static readonly Color32 CurrentColor = new Color32(242, 193, 78, 255); // 현재 방의 강조 색
        private readonly HashSet<int> visited = new HashSet<int>(); // 화면에 공개할 방 번호
        private SessionData session; // 읽기 전용으로 참조하는 현재 도전
        private int visitCount; // 마지막 변경 이후 처리한 방문 수
        private int currentRoom; // 마지막으로 배치한 플레이어 위치

        public void Show(SessionData source) // 실제 방 방문을 반영한 화면 갱신
        { // 미니맵 데이터 연결 시작
            var count = source?.visitedPath?.Count ?? 0; // 세션에 기록된 총 이동 수
            var room = source?.currentRoomIndex ?? -1; // 미니맵에서 강조할 좌표 번호
            if (session == source && count == visitCount && room == currentRoom) return; // 턴 갱신 시 같은 지도 재계산 생략
            session = source; // 현재 도전의 좌표 데이터 참조
            visitCount = count; // 그리기에 반영한 방문 수
            currentRoom = room; // 새 현재 위치 저장
            visited.Clear(); // 이전 경로 표식 비우기
            if (source?.visitedPath != null) visited.UnionWith(source.visitedPath); // 중복 방문은 한 칸으로 표시
            if (room >= 0) visited.Add(room); // 유효한 현재 방은 항상 표시
            SetVerticesDirty(); // 새 방의 연결과 표식 다시 그리기
        } // 미니맵 데이터 연결 끝

        protected override void OnPopulateMesh(VertexHelper mesh) // 미니맵 영역에 통로와 방을 배치
        { // 미니맵 그리기 시작
            mesh.Clear(); // 이전 프레임의 도형 정리
            var rooms = session?.map?.rooms; // 현재 도전의 실제 방 목록
            if (rooms == null || currentRoom < 0 || currentRoom >= rooms.Count) return; // 좌표가 없을 때 빈 지도 유지
            var current = rooms[currentRoom]; // 현재 방을 기준으로 그릴 영역 계산
            var minimum = new Vector2(current.x, current.y); // 표시 범위의 왼쪽 아래
            var maximum = minimum; // 표시 범위의 오른쪽 위
            foreach (var room in rooms) // 공개할 방의 범위만 계산
            { // 범위 확장 시작
                if (!visited.Contains(room.roomId)) continue; // 미방문 좌표 제외
                var point = new Vector2(room.x, room.y); // 현재 검사할 실제 격자 좌표
                minimum = Vector2.Min(minimum, point); // 작은 좌표까지 확대
                maximum = Vector2.Max(maximum, point); // 큰 좌표까지 확대
            } // 범위 확장 끝
            var rect = GetPixelAdjustedRect(); // 정사각 패널 안에서 쓸 크기
            var scale = Mathf.Min(rect.width, rect.height) / ReferenceSize; // 패널 확대에 맞는 지도 도형 배율
            var span = maximum - minimum + Vector2.one; // 표식 너비를 포함한 축별 칸 수
            var spacing = Mathf.Min(29f * scale, (rect.width - 16f * scale) / span.x, (rect.height - 16f * scale) / span.y); // 확대된 지도 안에서 방 사이 간격 유지
            var origin = rect.center - (minimum + maximum) * (spacing * 0.5f); // 공개된 방을 지도 가운데 정렬
            var square = Vector2.one * Mathf.Min(12f * scale, spacing * 0.58f); // 패널과 함께 커지는 방 표식
            var line = Mathf.Min(3f * scale, square.x * 0.3f); // 방 표식 비율에 맞춘 연결선 두께
            foreach (var room in rooms) // 먼저 방문한 방 사이의 통로 표시
            { // 통로 그리기 시작
                if (!visited.Contains(room.roomId) || room.connectedRoomIds == null) continue; // 미공개 방과 통로 제외
                var point = origin + new Vector2(room.x, room.y) * spacing; // 통로의 시작점
                foreach (var linked in room.connectedRoomIds) // 연결 대상 확인
                { // 한 방향 통로 확인 시작
                    if (linked <= room.roomId || linked >= rooms.Count || !visited.Contains(linked)) continue; // 중복 선과 미방문 방의 연결 생략
                    var neighbor = rooms[linked]; // 이미 방문한 이웃 방
                    var end = origin + new Vector2(neighbor.x, neighbor.y) * spacing; // 통로의 끝점
                    var size = new Vector2(Mathf.Abs(end.x - point.x) + line, Mathf.Abs(end.y - point.y) + line); // 가로 또는 세로 통로의 크기
                    AddSquare(mesh, (point + end) * 0.5f, size, PathColor); // 방 밑에 보이는 통로
                } // 한 방향 통로 확인 끝
            } // 통로 그리기 끝
            foreach (var room in rooms) // 통로 위에 방과 현재 위치 올리기
            { // 방 표식 시작
                if (!visited.Contains(room.roomId)) continue; // 미방문 방의 위치와 유형 숨김
                var point = origin + new Vector2(room.x, room.y) * spacing; // 화면에 표시할 방의 중심
                AddSquare(mesh, point, square, room.roomId == currentRoom ? CurrentColor : VisitedColor); // 현재 방을 금색으로 구분
            } // 방 표식 끝
        } // 미니맵 그리기 끝

        private static void AddSquare(VertexHelper mesh, Vector2 center, Vector2 size, Color32 color) // 사각 통로와 표식에 쓰는 도형
        { // 사각형 추가 시작
            var first = mesh.currentVertCount; // 새 도형의 첫 꼭짓점 번호
            var half = size * 0.5f; // 중심에서 꼭짓점까지 거리
            mesh.AddVert(center - half, color, Vector2.zero); // 왼쪽 아래 꼭짓점
            mesh.AddVert(center + new Vector2(-half.x, half.y), color, Vector2.zero); // 왼쪽 위 꼭짓점
            mesh.AddVert(center + half, color, Vector2.zero); // 오른쪽 위 꼭짓점
            mesh.AddVert(center + new Vector2(half.x, -half.y), color, Vector2.zero); // 오른쪽 아래 꼭짓점
            mesh.AddTriangle(first, first + 1, first + 2); // 첫 번째 삼각형
            mesh.AddTriangle(first, first + 2, first + 3); // 두 번째 삼각형
        } // 사각형 추가 끝
    } // 미니맵 그래픽 끝
} // 미니맵 영역 끝
