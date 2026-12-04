using System;
using System.IO;
using System.Linq;
using System.Reflection;

// Unity 없이 NUnit [Test] 메서드를 직접 실행하는 최소 러너. Unity 네이티브 기능이 필요한 테스트는 건너뛴다.
static class Runner
{
    static int Main(string[] args)
    {
        var searchDirs = args.Skip(1).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            var file = new AssemblyName(e.Name).Name + ".dll";
            foreach (var dir in searchDirs) { var p = Path.Combine(dir, file); if (File.Exists(p)) return Assembly.LoadFrom(p); }
            return null;
        };

        var unityOnly = new[] { "PuzzleConfig_DefaultsToSixRowsTwelveColumns" };
        int pass = 0, fail = 0, skip = 0;
        foreach (var type in Assembly.LoadFrom(args[0]).GetTypes())
        foreach (var method in type.GetMethods())
        {
            var attributes = method.GetCustomAttributesData(); // 인스턴스 생성 없이 테스트 속성 목록 확인
            var needsPlayMode = attributes.Any(a => a.AttributeType.Name == "UnityTestAttribute"); // 실제 Unity 실행 전용 테스트 확인
            if (!needsPlayMode && !attributes.Any(a => a.AttributeType.Name == "TestAttribute")) continue; // 테스트 메서드만 선택
            var name = $"{type.Name}.{method.Name}";
            if (needsPlayMode || unityOnly.Contains(method.Name)) // Unity 네이티브 테스트는 실행 생략
            { // 실행 생략 처리 시작
                skip++; // 실행하지 않은 테스트 집계
                Console.WriteLine($"SKIP {name} (Unity 에디터 전용)"); // Unity로 확인해야 하는 항목 출력
                continue; // 다음 테스트 진행
            } // 실행 생략 처리 끝
            try { method.Invoke(Activator.CreateInstance(type), null); pass++; Console.WriteLine($"PASS {name}"); }
            catch (TargetInvocationException e) { fail++; Console.WriteLine($"FAIL {name}\n     {e.InnerException.GetType().Name}: {e.InnerException.Message.Trim()}"); }
        }

        Console.WriteLine($"\n결과: 통과 {pass} / 실패 {fail} / 건너뜀 {skip}");
        return fail == 0 ? 0 : 1;
    }
}
