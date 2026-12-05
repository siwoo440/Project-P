using System; // 입력 자료와 방 템플릿 오류 처리
using System.Collections.Generic; // 고유 이미지와 에셋 목록 검증
using System.Linq; // 원본 캠페인의 일반 방 템플릿 조회
using ProjectP.Data; // 행성·스테이지·게임 카탈로그 에셋
using UnityEditor; // 에셋 작성과 직렬화 속성 연결
using UnityEngine; // 행성 그림과 ScriptableObject 생성

namespace ProjectP.EditorTools // 게임 데이터 작성 도구 영역
{ // 행성 카탈로그 도구 시작
    public static class PlanetCatalogSetup // 고정 행성 목록과 플레이 가능한 스테이지 작성 도구
    { // 행성 에셋 작성 시작
        private const string CatalogPath = "Assets/_Project/Data/GameDatabase.asset"; // 정식 게임 진입점의 카탈로그
        private const string DataFolder = "Assets/_Project/Data/Planets"; // 작성할 행성과 스테이지 폴더
        private const string ArtFolder = "Assets/_Project/Art/Sprites/Planets"; // 행성 초상과 스테이지 전용 배경 경로

        private static readonly (string Key, string Name, string Theme, int Chapter)[] Defaults = // 선택 화면 순서와 일반 방 원본 챕터
        { // 기본 행성 목록 시작
            ("forest", "신록의 행성", "울창한 숲과 고대 유적", 1), // 첫 행성의 숲과 유적 배경
            ("ember", "잿불의 행성", "화산 지대와 식어 가는 용암", 2), // 두 번째 행성의 화산 배경
            ("frost", "서리의 행성", "만년설과 얼어붙은 유적", 2), // 세 번째 행성의 빙설 배경
            ("tide", "조수의 행성", "해안과 물에 잠긴 유적", 3), // 네 번째 행성의 해안 배경
            ("dune", "모래의 행성", "모래 언덕과 사막 도시", 3), // 다섯 번째 행성의 사막 배경
            ("crystal", "수정의 행성", "수정 동굴과 빛나는 광맥", 4), // 여섯 번째 행성의 광물 배경
            ("storm", "폭풍의 행성", "번개구름과 공중섬", 4), // 일곱 번째 행성의 폭풍과 부유섬 배경
            ("twilight", "황혼의 행성", "빛나는 균사림과 황혼의 유적", 5) // 여덟 번째 행성의 생물 발광 배경
        }; // 기본 행성 목록 끝

        [MenuItem("Project P/Rebuild/Planet Catalog")] // 행성 카탈로그 단독 재생성 메뉴
        public static void Build() // 메뉴와 배치 모드의 공통 작성 진입점
        { // 행성 카탈로그 생성 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(CatalogPath); // 기존 캠페인과 적 원본 조회
            if (database == null || Defaults.Length != PlanetData.Count) throw new InvalidOperationException("행성 기본값과 GameDatabase를 확인하세요."); // 등록에 필요한 카탈로그와 행성 수 검증
            var portraits = new Sprite[PlanetData.Count]; // 각 행성의 선택 카드 이미지
            var backgrounds = new Sprite[PlanetData.Count, PlanetData.StagesPerPlanet]; // 각 행성의 열 스테이지 전용 배경
            var templates = new StageData[PlanetData.Count, PlanetData.StagesPerPlanet]; // 전투 밸런스의 기본이 될 캠페인 일반 스테이지
            var usedSprites = new HashSet<Sprite>(); // 행성 초상과 배경의 중복 검사
            for (var planetIndex = 0; planetIndex < Defaults.Length; planetIndex++) // 저장하기 전에 필요한 원본 전부 확인
            { // 행성 원본 확인 시작
                var entry = Defaults[planetIndex]; // 현재 행성의 경로와 원본 챕터
                portraits[planetIndex] = RequireSprite($"{ArtFolder}/{entry.Key}/planet.png", usedSprites); // 고유 행성 초상화 확인
                for (var stageIndex = 0; stageIndex < PlanetData.StagesPerPlanet; stageIndex++) // 각 스테이지의 배경과 템플릿 확인
                { // 개별 스테이지 원본 확인 시작
                    var stageNumber = stageIndex + 1; // 화면에 표시할 첫 번째 기준 순번
                    var templateNumber = Math.Min(4, stageIndex / 3 + 1); // 진행에 따라 기존 일반 조우 원본 선택
                    backgrounds[planetIndex, stageIndex] = RequireSprite($"{ArtFolder}/{entry.Key}/stage-{stageNumber:00}.png", usedSprites); // 실제 플레이에 표시할 고유 배경 확인
                    templates[planetIndex, stageIndex] = RequireTemplate(database, entry.Chapter, templateNumber); // 정상 전투와 보상이 있는 일반 원본 확인
                } // 개별 스테이지 원본 확인 끝
            } // 행성 원본 확인 끝

            EnsureFolder("Assets/_Project/Data", "Planets"); // 행성 데이터의 고정 저장 위치 준비
            var planets = new PlanetData[PlanetData.Count]; // 카탈로그에 등록할 행성 목록
            for (var planetIndex = 0; planetIndex < Defaults.Length; planetIndex++) // 정해진 순서로 각 행성 생성
            { // 행성 생성 시작
                var entry = Defaults[planetIndex]; // 현재 행성의 기본 표시값
                var folder = $"{DataFolder}/{entry.Key}"; // 행성별 고정 에셋 폴더
                var planetId = $"PLANET_{entry.Key.ToUpperInvariant()}"; // 저장에 사용할 언어 독립 행성 식별자
                EnsureFolder(DataFolder, entry.Key); // 개별 행성 에셋 경로 준비
                var stages = new StageData[PlanetData.StagesPerPlanet]; // 한 행성의 스테이지 목록
                for (var stageIndex = 0; stageIndex < stages.Length; stageIndex++) // 진행 순번에 따라 스테이지 작성
                { // 개별 스테이지 작성 시작
                    var stageNumber = stageIndex + 1; // 실제 스테이지 표시 번호
                    var recommendedLevel = Math.Min(CharacterStats.MaxLevel, 1 + planetIndex * 3 + stageIndex * 2 / 3); // 전체 행성과 스테이지의 권장 레벨
                    stages[stageIndex] = WriteStage(folder, planetId, stageNumber, recommendedLevel, templates[planetIndex, stageIndex], backgrounds[planetIndex, stageIndex]); // 재실행 가능한 고정 주소의 스테이지 에셋
                } // 개별 스테이지 작성 끝
                planets[planetIndex] = WritePlanet(folder, planetId, entry.Name, entry.Theme, portraits[planetIndex], stages); // 행성 대표 이미지와 스테이지 순서 연결
            } // 행성 생성 끝

            var catalog = new SerializedObject(database); // 기존 게임 카탈로그의 직렬화 수정
            AssignAssets(catalog.FindProperty("planets"), planets); // 별도 행성 목록만 수정
            catalog.ApplyModifiedPropertiesWithoutUndo(); // 작성한 행성 목록 저장 준비
            AssetDatabase.SaveAssets(); // 에셋과 참조 일괄 저장
            Debug.Log($"[PlanetCatalogSetup] 행성 {planets.Length}개와 스테이지 {planets.Length * PlanetData.StagesPerPlanet}개 등록 완료."); // 에디터와 배치 로그의 생성 결과
        } // 행성 카탈로그 생성 끝

        private static StageData WriteStage(string folder, string planetId, int number, int level, StageData template, Sprite background) // 일반 방 원본과 독립 스테이지 정보 저장
        { // 스테이지 에셋 작성 시작
            var assetName = $"Stage_{planetId}_{number:00}"; // 재실행 시 계속 사용할 고정 에셋 이름
            var stage = LoadOrCreate<StageData>($"{folder}/{assetName}.asset"); // 기존 GUID를 유지할 스테이지 에셋
            EditorUtility.CopySerialized(template, stage); // 이미 검증된 적 배치와 보상 규칙 복사
            stage.name = assetName; // 파일 이름에 맞춘 에셋 표시 이름
            var values = new SerializedObject(stage); // 행성용 스테이지 속성 연결
            values.FindProperty("stageId").stringValue = $"STAGE_{planetId}_{number:00}"; // 새 저장에 기록할 고유 스테이지 식별자
            values.FindProperty("planetId").stringValue = planetId; // 처음 선택한 행성의 식별자
            values.FindProperty("stageIndexInPlanet").intValue = number; // 행성 목록 안의 표시 순번
            values.FindProperty("chapterId").stringValue = string.Empty; // 캠페인 진행과 분리한 소속 정보
            values.FindProperty("stageIndexInChapter").intValue = 1; // 캠페인 순번 필드의 에셋 기본값
            values.FindProperty("battleBackground").objectReferenceValue = background; // 스테이지에서 쓸 전용 배경
            values.FindProperty("recommendedLevel").intValue = level; // 스테이지 선택 화면의 권장 레벨
            values.FindProperty("minRoomCount").intValue = 5 + (number - 1) / 3; // 후반으로 갈수록 넓어지는 방 수 하한
            values.FindProperty("maxRoomCount").intValue = 7 + (number - 1) / 3; // 후반으로 갈수록 넓어지는 방 수 상한
            values.FindProperty("bossRoomId").stringValue = string.Empty; // 캠페인 보스 방 참조 해제
            values.FindProperty("bossApproachEventRoomId").stringValue = string.Empty; // 캠페인 보스 앞 사건 참조 해제
            values.FindProperty("arrivalStory").objectReferenceValue = null; // 캠페인 챕터 진입 장면 제외
            values.FindProperty("coreStory").objectReferenceValue = null; // 캠페인 핵심 회복 장면 제외
            values.FindProperty("chapterUnlock").objectReferenceValue = null; // 캠페인 해금 캐릭터 참조 해제
            values.FindProperty("completeOnGoalBattle").boolValue = true; // 일반 목표 전투 승리로 스테이지 완료
            values.ApplyModifiedPropertiesWithoutUndo(); // 정해진 행성 스테이지 값 저장 준비
            return stage; // 행성 에셋에 연결할 스테이지 참조
        } // 스테이지 에셋 작성 끝

        private static PlanetData WritePlanet(string folder, string id, string name, string theme, Sprite portrait, IReadOnlyList<StageData> stages) // 행성 표시값과 선택 스테이지 연결
        { // 행성 에셋 작성 시작
            var planet = LoadOrCreate<PlanetData>($"{folder}/{id}.asset"); // 기존 GUID를 유지할 행성 에셋
            var values = new SerializedObject(planet); // 행성 속성의 직렬화 연결
            values.FindProperty("planetId").stringValue = id; // 저장과 선택에 사용할 행성 식별자
            values.FindProperty("displayName").stringValue = name; // 선택 화면에 보일 행성 이름
            values.FindProperty("theme").stringValue = theme; // 선택 화면에 보일 환경 소개
            values.FindProperty("portrait").objectReferenceValue = portrait; // 행성 대표 이미지 연결
            AssignAssets(values.FindProperty("stages"), stages); // 스테이지 열 개를 순서대로 연결
            values.ApplyModifiedPropertiesWithoutUndo(); // 행성 데이터 저장 준비
            return planet; // 게임 카탈로그에 등록할 행성 참조
        } // 행성 에셋 작성 끝

        private static StageData RequireTemplate(GameDatabase database, int chapter, int number) // 사용 가능한 기존 일반 스테이지 확인
        { // 일반 전투 원본 확인 시작
            var template = database.Stages.FirstOrDefault(stage => stage != null && stage.ChapterNumber == chapter && stage.StageIndexInChapter == number); // 고정된 챕터와 진행 순번의 원본 조회
            if (template == null || !template.CompleteOnGoalBattle || template.BossRoom != null) // 일반 목표 전투를 제공하는 원본 검증
            { // 잘못된 일반 템플릿 처리 시작
                throw new InvalidOperationException($"행성의 일반 스테이지 원본을 확인하세요. {chapter:00}-{number:00}"); // 누락된 기존 스테이지 위치 안내
            } // 잘못된 일반 템플릿 처리 끝
            return template; // 전투와 보상 데이터의 복사 원본
        } // 일반 전투 원본 확인 끝

        private static Sprite RequireSprite(string path, ISet<Sprite> used) // 스테이지별 고유 그림의 등록 여부 확인
        { // 이미지 확인 시작
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); // 이미 가져온 Unity 스프라이트 조회
            if (sprite == null || !used.Add(sprite)) throw new InvalidOperationException($"행성 스프라이트가 없거나 중복됐습니다. {path}"); // 누락되거나 재사용한 그림 위치 안내
            return sprite; // 등록할 고유 스프라이트 참조
        } // 이미지 확인 끝

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject // 경로를 유지하며 원본 에셋 조회 또는 생성
        { // Unity 에셋 조회 시작
            var asset = AssetDatabase.LoadAssetAtPath<T>(path); // 저장된 원본과 GUID 재사용
            if (asset != null) return asset; // 처음 만든 참조의 유지
            asset = ScriptableObject.CreateInstance<T>(); // 에셋을 처음 작성할 때만 새 객체 생성
            AssetDatabase.CreateAsset(asset, path); // 고정 경로에 에셋 기록
            return asset; // 메타데이터 연결용 에셋 참조
        } // Unity 에셋 조회 끝

        private static void EnsureFolder(string parent, string name) // 에셋 주소의 폴더 존재 확인
        { // 에셋 폴더 준비 시작
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name); // 처음 실행할 때만 폴더 생성
        } // 에셋 폴더 준비 끝

        private static void AssignAssets<T>(SerializedProperty property, IReadOnlyList<T> assets) where T : UnityEngine.Object // 에셋 참조를 지정한 순서로 목록에 등록
        { // 에셋 목록 등록 시작
            property.arraySize = assets.Count; // 등록할 에셋 수 적용
            for (var index = 0; index < assets.Count; index++) property.GetArrayElementAtIndex(index).objectReferenceValue = assets[index]; // 순서와 연결 대상 저장
        } // 에셋 목록 등록 끝
    } // 행성 에셋 작성 끝
} // 행성 카탈로그 도구 끝
