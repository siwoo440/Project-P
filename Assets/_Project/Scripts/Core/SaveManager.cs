using System; // 저장 후보의 버전과 오류 처리
using System.Collections.Generic; // 새 저장의 캐릭터 정의 목록
using System.IO; // 진행·백업·설정의 파일 입출력
using ProjectP.Data; // 영구 진행과 도전 세션
using UnityEngine; // Unity JSON 직렬화와 저장 위치

namespace ProjectP.Core // 게임 공통 저장 서비스
{ // 저장 서비스 영역 시작
    public class SaveManager : MonoBehaviour // 진행과 설정의 파일 저장
    { // 게임 저장 시작
        private const string SaveFileName = "save.json"; // 메인 진행 파일 이름
        private const string SettingsFileName = "settings.json"; // 공통 설정 파일 이름
        private const string BackupSuffix = ".bak"; // 직전 정상 저장의 파일 접미사

        private string savePath; // 현재 프로필의 진행 위치
        private string settingsPath; // 현재 프로필의 설정 위치
        private IReadOnlyList<CharacterData> characters; // 새 저장의 시작 캐릭터 원본

        public SaveData Data { get; private set; } // 검증된 현재 영구 진행
        public SettingsData Settings { get; private set; } // 현재 그래픽·소리 설정
        public bool HasSaveFile { get; private set; } // 정상 진행 파일을 읽거나 저장했는지 표시

        public void Initialize(GameDatabase database, string directory = null) // 프로필 저장 위치와 시작 진행 복원
        { // 저장 초기화 시작
            var root = directory ?? Application.persistentDataPath; // 기본 사용자 프로필 또는 격리 테스트 위치
            Directory.CreateDirectory(root); // 저장 파일의 상위 경로 확보
            savePath = Path.Combine(root, SaveFileName); // 메인 진행 파일 위치
            settingsPath = Path.Combine(root, SettingsFileName); // 별도 설정 파일 위치
            Settings = ReadSettings(settingsPath); // 앞서 저장한 소리 설정 조회
            if (Settings == null) // 새 프로필 또는 손상된 설정
            { // 기본 설정 저장 시작
                Settings = new SettingsData(); // 공통 설정의 기본값 사용
                SaveSettings(); // 첫 설정 파일의 정상 기록 확인
            } // 기본 설정 저장 끝

            var restored = ReadProgress(savePath); // 메인 진행 파일 우선 조회
            if (restored == null) // 메인 파일이 없거나 정상 형식이 아닌 경우
            { // 직전 정상 백업 복원 시작
                restored = ReadProgress(savePath + BackupSuffix); // 백업에서 직전 진행 조회
                if (restored != null) WriteAtomic(savePath, JsonUtility.ToJson(restored, true)); // 백업을 유지하며 정상 메인 복구
            } // 직전 정상 백업 복원 끝
            HasSaveFile = restored != null; // 복구 가능한 진행에만 이어하기 허용
            Data = restored ?? new SaveData(); // 초기 진행 또는 복원한 저장 사용
            characters = database.Characters; // 새 게임의 시작 캐릭터 정의
            CharacterRoster.AddStartingCharacters(Data, characters); // 이전 저장의 기본 보유 목록 보완
        } // 저장 초기화 끝

        public void Save() => Commit(Data); // 현재 진행의 영구 저장

        public SaveData CopyForUpdate() => Copy(Data); // 영구 상태 변경을 준비할 독립 후보

        public void Commit(SaveData candidate) // 정상 이전본을 보존하며 영구 진행 확정
        { // 저장 후보 확정 시작
            if (candidate == null) throw new ArgumentNullException(nameof(candidate)); // 비어 있는 저장 데이터 금지
            var backupPath = ReadProgress(savePath) != null ? savePath + BackupSuffix : null; // 이전 메인이 정상일 때만 백업 교체
            WriteAtomic(savePath, JsonUtility.ToJson(candidate, true), backupPath); // 진행 파일과 정상 백업을 한 번에 교체
            Data = candidate; // 쓰기 결과가 성공한 뒤 현재 진행 갱신
            HasSaveFile = true; // 타이틀에서 불러올 정상 진행이 생겼음을 표시
        } // 저장 후보 확정 끝

        public void SaveCheckpoint(SessionData session) // 방과 조우의 확정 상태를 이어하기에 복사
        { // 진행 세션 저장 시작
            if (session == null) throw new ArgumentNullException(nameof(session)); // 유효한 도전 상태 필요
            var candidate = CopyForUpdate(); // 현재 영구 성장과 분리한 저장 후보
            candidate.hasSuspendedSession = true; // 이어갈 스테이지가 있음을 명시
            candidate.suspendedSession = Copy(session); // 실제 게임 진행과 분리된 방 스냅샷
            Commit(candidate); // 영구 진행과 이어하기 스냅샷 함께 확정
        } // 진행 세션 저장 끝

        public void SaveSettings() => WriteAtomic(settingsPath, JsonUtility.ToJson(Settings, true)); // 진행과 독립된 옵션 저장

        public void CreateNewSave(bool guide = false) // 시작 캐릭터와 첫 플레이 안내를 담은 새 저장
        { // 신규 진행 저장 시작
            var fresh = new SaveData { firstPlayGuide = guide }; // 새 게임이 요청한 튜토리얼 설정
            CharacterRoster.AddStartingCharacters(fresh, characters); // 시작 보유 캐릭터와 기본 스킬 등록
            Commit(fresh); // 정상 파일이 만들어진 뒤 실제 진행 반영
        } // 신규 진행 저장 끝

        private static SaveData ReadProgress(string path) // 메인과 백업 진행의 유효성 확인
        { // 진행 파일 조회 시작
            if (!File.Exists(path)) return null; // 저장이 없는 프로필
            try // 불완전한 데이터에서 진행 복구
            { // 진행 JSON 읽기 시작
                var json = File.ReadAllText(path).Trim(); // 파일의 실제 JSON 본문
                if (json.Length < 2 || json[0] != '{' || json[^1] != '}') return null; // JSON 객체의 기본 형식 확인
                var header = JsonUtility.FromJson<SaveHeader>(json); // 명시적으로 적힌 저장 버전 읽기
                return header?.saveVersion == SaveData.CurrentVersion ? JsonUtility.FromJson<SaveData>(json) : null; // 지원하는 저장 포맷만 불러오기
            } // 진행 JSON 읽기 끝
            catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException) // 손상되었거나 읽을 수 없는 파일
            { // 진행 파일 읽기 실패 시작
                return null; // 백업 또는 새 게임 확인으로 이어지는 처리
            } // 진행 파일 읽기 실패 끝
        } // 진행 파일 조회 끝

        private static SettingsData ReadSettings(string path) // 진행과 별도로 옵션을 읽기
        { // 옵션 파일 조회 시작
            if (!File.Exists(path)) return null; // 첫 실행에서 기본값 사용
            try // 저장된 설정 JSON 읽기
            { // 옵션 JSON 읽기 시작
                return JsonUtility.FromJson<SettingsData>(File.ReadAllText(path)) ?? throw new InvalidDataException("설정이 비어 있습니다."); // 유효한 설정만 적용
            } // 옵션 JSON 읽기 끝
            catch (Exception error) when (error is ArgumentException or InvalidDataException) // 설정 파일의 잘못된 형식 처리
            { // 손상 옵션 보존 시작
                File.Copy(path, path + BackupSuffix, true); // 손상된 옵션 원본 보관
                File.Delete(path); // 올바른 기본 옵션을 새로 쓸 수 있도록 정리
                return null; // 새 설정 초기값 사용
            } // 손상 옵션 보존 끝
        } // 옵션 파일 조회 끝

        private static T Copy<T>(T data) => JsonUtility.FromJson<T>(JsonUtility.ToJson(data)); // 진입과 저장 사이에서 사용하는 값 복사

        private static void WriteAtomic(string path, string json, string backupPath = null) // 임시 파일로 쓴 뒤 정상 저장 교체
        { // 파일 쓰기 시작
            var tempPath = path + ".tmp"; // 같은 폴더에 만드는 임시 저장 파일
            try // 기존 파일을 건드리기 전 전체 내용 기록
            { // 임시 내용 기록 시작
                File.WriteAllText(tempPath, json); // 완성된 JSON을 임시 파일에 쓰기
                if (File.Exists(path)) File.Replace(tempPath, path, backupPath); // 필요 시 정상 메인을 백업으로 함께 보존
                else File.Move(tempPath, path); // 새 파일로 한 번에 생성
            } // 임시 내용 기록 끝
            finally // 실패하거나 성공한 임시 파일 처리
            { // 남은 임시 파일 정리 시작
                if (File.Exists(tempPath)) File.Delete(tempPath); // 다음 자동 저장에 남을 미완료 내용 제거
            } // 남은 임시 파일 정리 끝
        } // 파일 쓰기 끝

        [Serializable] // Unity가 저장 버전을 독립해서 읽는 전용 헤더
        private sealed class SaveHeader // 실제 파일에서만 받는 포맷 버전
        { // 저장 헤더 시작
            public int saveVersion; // 파일 안의 명시적인 저장 버전
        } // 저장 헤더 끝
    } // 게임 저장 끝
} // 저장 서비스 영역 끝
