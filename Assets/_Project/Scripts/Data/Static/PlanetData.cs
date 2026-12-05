using System.Collections.Generic; // 행성별 정렬된 스테이지 목록
using UnityEngine; // 행성 그림과 Unity 데이터 에셋

namespace ProjectP.Data // 행성 원본 데이터 영역
{ // 행성 데이터 시작
    [CreateAssetMenu(fileName = "Planet", menuName = "Project P/Planet Data")] // 에디터의 행성 에셋 생성 메뉴
    public sealed class PlanetData : ScriptableObject // 하나의 행성과 선택할 스테이지 원본
    { // 행성 에셋 시작
        public const int Count = 8; // 선택할 전체 행성 수
        public const int StagesPerPlanet = 10; // 각 행성의 스테이지 수

        [SerializeField] private string planetId; // 행성의 안정적인 식별자
        [SerializeField] private string displayName; // 선택 화면의 행성 이름
        [SerializeField] private string theme; // 행성 환경의 짧은 소개
        [SerializeField] private Sprite portrait; // 행성 선택 카드의 대표 이미지
        [SerializeField] private List<StageData> stages = new List<StageData>(); // 표시 순서대로 연결한 행성 스테이지

        public string Id => planetId; // 행성 식별자 읽기
        public string DisplayName => displayName; // 행성 표시 이름 읽기
        public string Theme => theme; // 행성 환경 소개 읽기
        public Sprite Portrait => portrait; // 행성 대표 그림 읽기
        public IReadOnlyList<StageData> Stages => stages; // 행성 스테이지 목록 읽기
    } // 행성 에셋 끝
} // 행성 데이터 끝
