using ProjectP.Core; // 연출 줄이기 옵션 읽기
using UnityEngine; // 피버 색과 화면 좌표
using UnityEngine.UI; // 입력 없는 무지개 그래픽

namespace ProjectP.Gameplay.Puzzle // 퍼즐 피버 화면 영역
{ // 피버 그래픽 영역 시작
    [RequireComponent(typeof(CanvasRenderer))] // 캔버스에 무지개 도형을 그릴 렌더러
    public sealed class FeverSpectrumGraphic : MaskableGraphic // 세로 피버 바와 화면 가장자리 무지개 효과
    { // 무지개 효과 시작
        private const int ColorSteps = 8; // 그라데이션의 색 보간 구간 수
        [SerializeField] private bool screenEdge; // 전체 화면 가장자리 효과 선택
        private bool flow; // 세로 막대의 색 흐름 활성화 상태
        private float hueOffset; // 현재 무지개색의 시작 위치

        public void SetFlow(bool enabled) // 피버 발동 중에만 막대 색 이동
        { // 막대 흐름 전환 시작
            flow = enabled; // 발동 중 채움의 색 이동 상태 반영
            if (enabled || hueOffset == 0f) return; // 이미 맞는 색 시작 위치 유지
            hueOffset = 0f; // 충전 상태로 돌아갈 때 고정 무지개색 복구
            SetVerticesDirty(); // 고정 색으로 다시 그리기
        } // 막대 흐름 전환 끝

        private void Update() // 화면 가장자리와 발동 막대의 부드러운 색 이동
        { // 무지개 움직임 시작
            if ((!screenEdge && !flow) || GameServices.Save?.Settings.reduceMotion == true) return; // 충전 중 또는 연출 줄이기에서 움직임 생략
            hueOffset = Mathf.Repeat(hueOffset + Time.unscaledDeltaTime * 0.13f, 1f); // 초당 색 이동 거리와 반복 범위
            SetVerticesDirty(); // 달라진 무지개색 갱신
        } // 무지개 움직임 끝

        protected override void OnPopulateMesh(VertexHelper mesh) // 영역에 맞는 무지개 표시 형상 생성
        { // 피버 그리기 시작
            mesh.Clear(); // 이전 도형 정리
            var bounds = GetPixelAdjustedRect(); // 부모 화면 또는 채움의 표시 영역
            if (bounds.width <= 0f || bounds.height <= 0f) return; // 게이지가 비었을 때 렌더링 생략
            if (screenEdge) DrawEdges(mesh, bounds); // 화면 가장자리에만 퍼지는 효과
            else DrawBar(mesh, bounds); // 아래에서 위로 읽는 세로 무지개 막대
        } // 피버 그리기 끝

        private void DrawBar(VertexHelper mesh, Rect bounds) // 막대 안을 세로 무지개로 그리기
        { // 막대 색 띠 시작
            for (var step = 0; step < ColorSteps; step++) // 아래부터 위까지 색을 이어 붙이기
            { // 막대의 한 구간 시작
                var a = step / (float)ColorSteps; // 아래쪽 색의 위치
                var b = (step + 1) / (float)ColorSteps; // 위쪽 색의 위치
                var low = Mathf.Lerp(bounds.yMin, bounds.yMax, a); // 아래쪽 색 경계의 화면 좌표
                var high = Mathf.Lerp(bounds.yMin, bounds.yMax, b); // 위쪽 색 경계의 화면 좌표
                var first = Spectrum(a * 0.88f, 1f); // 막대의 낮은 쪽 색
                var second = Spectrum(b * 0.88f, 1f); // 막대의 높은 쪽 색
                AddQuad(mesh, new Vector2(bounds.xMin, low), new Vector2(bounds.xMin, high), // 세로 막대의 왼쪽 변
                    new Vector2(bounds.xMax, high), new Vector2(bounds.xMax, low), first, second, second, first); // 오른쪽 변과 높이에 따른 색 지정
            } // 막대의 한 구간 끝
        } // 막대 색 띠 끝

        private void DrawEdges(VertexHelper mesh, Rect bounds) // 무지개빛이 화면 중앙으로 사라지는 테두리
        { // 화면 테두리 그리기 시작
            var depth = Mathf.Min(bounds.width, bounds.height) * 0.085f; // 짧은 쪽 화면 비율로 고정한 빛의 폭
            var inner = Rect.MinMaxRect(bounds.xMin + depth, bounds.yMin + depth, bounds.xMax - depth, bounds.yMax - depth); // 중앙이 투명해지는 안쪽 경계
            for (var side = 0; side < 4; side++) // 좌·상·우·하 네 변을 이어서 처리
            { // 화면의 한 변 시작
                var start = Corner(bounds, side); // 현재 변의 바깥 시작 모서리
                var end = Corner(bounds, side + 1); // 현재 변의 바깥 끝 모서리
                var innerStart = Corner(inner, side); // 현재 변의 투명한 시작 모서리
                var innerEnd = Corner(inner, side + 1); // 현재 변의 투명한 끝 모서리
                for (var step = 0; step < ColorSteps; step++) // 한 변에 여러 색을 부드럽게 보간
                { // 가장자리의 한 구간 시작
                    var a = step / (float)ColorSteps; // 현재 색 구간의 시작 비율
                    var b = (step + 1) / (float)ColorSteps; // 현재 색 구간의 종료 비율
                    var hueA = (side + a) / 4f; // 전체 테두리 기준 시작 색 위치
                    var hueB = (side + b) / 4f; // 전체 테두리 기준 종료 색 위치
                    var outerA = Vector2.Lerp(start, end, a); // 바깥 테두리의 시작점
                    var outerB = Vector2.Lerp(start, end, b); // 바깥 테두리의 끝점
                    var innerA = Vector2.Lerp(innerStart, innerEnd, a); // 완전히 투명한 시작점
                    var innerB = Vector2.Lerp(innerStart, innerEnd, b); // 완전히 투명한 끝점
                    var middleA = Vector2.Lerp(outerA, innerA, 0.28f); // 빛이 빠르게 약해지는 시작점
                    var middleB = Vector2.Lerp(outerB, innerB, 0.28f); // 빛이 빠르게 약해지는 끝점
                    var midColorA = Spectrum(hueA, 0.32f); // 테두리 중간 시작 색
                    var midColorB = Spectrum(hueB, 0.32f); // 테두리 중간 끝 색
                    AddQuad(mesh, outerA, outerB, middleB, middleA, Spectrum(hueA, 0.86f), Spectrum(hueB, 0.86f), midColorB, midColorA); // 화면 끝의 밝은 무지개 띠
                    AddQuad(mesh, middleA, middleB, innerB, innerA, midColorA, midColorB, Spectrum(hueB, 0f), Spectrum(hueA, 0f)); // 화면 안쪽으로 흐려지는 빛
                } // 가장자리의 한 구간 끝
            } // 화면의 한 변 끝
        } // 화면 테두리 그리기 끝

        private Color32 Spectrum(float hue, float alpha) // 화면과 막대가 함께 쓰는 무지개색
        { // 색 계산 시작
            var result = Color.HSVToRGB(Mathf.Repeat(hue + hueOffset, 1f), 0.78f, 1f); // 높이와 위치에 따른 선명한 색
            result.a = alpha; // 가장자리에서 중앙으로 흐려지는 투명도
            return result; // 정점에 적용할 색
        } // 색 계산 끝

        private static Vector2 Corner(Rect bounds, int index) => (index % 4) switch // 서로 붙는 화면 꼭짓점의 순서
        { // 사각형 모서리 위치 시작
            0 => new Vector2(bounds.xMin, bounds.yMin), // 왼쪽 아래
            1 => new Vector2(bounds.xMin, bounds.yMax), // 왼쪽 위
            2 => new Vector2(bounds.xMax, bounds.yMax), // 오른쪽 위
            _ => new Vector2(bounds.xMax, bounds.yMin) // 오른쪽 아래
        }; // 사각형 모서리 위치 끝

        private static void AddQuad(VertexHelper mesh, Vector2 first, Vector2 second, Vector2 third, Vector2 fourth, // 그라데이션에 필요한 사각형 좌표
            Color32 firstColor, Color32 secondColor, Color32 thirdColor, Color32 fourthColor) // 각 좌표의 색과 투명도
        { // 사각형 메시 추가 시작
            var start = mesh.currentVertCount; // 현재 사각형의 첫 정점 번호
            mesh.AddVert(first, firstColor, Vector2.zero); // 첫 번째 좌표와 색
            mesh.AddVert(second, secondColor, Vector2.zero); // 두 번째 좌표와 색
            mesh.AddVert(third, thirdColor, Vector2.zero); // 세 번째 좌표와 색
            mesh.AddVert(fourth, fourthColor, Vector2.zero); // 네 번째 좌표와 색
            mesh.AddTriangle(start, start + 1, start + 2); // 사각형의 첫 번째 삼각형
            mesh.AddTriangle(start, start + 2, start + 3); // 사각형의 두 번째 삼각형
        } // 사각형 메시 추가 끝
    } // 무지개 효과 끝
} // 피버 그래픽 영역 끝
