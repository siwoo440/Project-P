namespace ProjectP.Gameplay.Room // 도전 세션의 난수 분리 영역
{ // 도전 난수 시작
    public static class RunRandom // 맵·재등장·보석 보드에 독립적으로 시드 부여
    { // 분리 난수 스트림 시작
        public static int MapSeed(int runSeed) => Derive(runSeed, 0x4D4150u, 0, 0); // 도전 시작 시 한 번 만들 지도

        public static int RespawnSeed(int runSeed, int roomId, int visit) => Derive(runSeed, 0x52455350u, roomId, visit); // 같은 방의 빈 상태 방문 수만 참고

        internal static int ShopSeed(int runSeed, int roomId, bool refresh) => Derive(runSeed, 0x53484F50u, roomId, refresh ? 1 : 0); // 상점 첫 진열과 갱신용 독립 난수

        public static int BoardSeed(int runSeed, int roomId, int battle, int attempt) => unchecked(Derive(runSeed, 0x424F4152u, roomId, battle) + attempt * (int)0x9E3779B9u) & int.MaxValue; // 같은 전투의 보드 시도마다 다른 양수 범위 시드

        private static int Derive(int seed, uint stream, int key, int number) // 난수 종류와 객체 및 순번을 조합
        { // 시드 조합 시작
            var initial = Mix(unchecked((uint)seed) ^ stream); // 같은 Run Seed에서도 작업 종류별 시작값 분리
            var instance = Mix(initial ^ unchecked((uint)key)); // 방 번호 등 현재 객체 추가
            return unchecked((int)Mix(instance ^ (uint)number)); // 방문 또는 조우 번호를 포함한 재현 시드
        } // 시드 조합 끝

        private static uint Mix(uint value) // 작은 입력 차이를 여러 비트로 섞기
        { // 부호 없는 정수 섞기 시작
            unchecked // 고정된 32비트 범위에서 연산
            { // 산술 오버플로 허용 영역 시작
                value ^= value >> 16; // 상위 비트를 하위에 반영
                value *= 0x7FEB352Du; // 첫 번째 정수 혼합
                value ^= value >> 15; // 앞서 곱한 상위 비트를 다시 혼합
                value *= 0x846CA68Bu; // 두 번째 정수 혼합
                return value ^ (value >> 16); // 최종 비트 분포 계산
            } // 산술 오버플로 허용 영역 끝
        } // 부호 없는 정수 섞기 끝
    } // 분리 난수 스트림 끝
} // 도전 난수 끝
