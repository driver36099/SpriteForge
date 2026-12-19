using System.Text.RegularExpressions;

namespace SpriteForge.Core;

// libarchive normally runs these independent C function checks in sequence after
// curl. Start the very same CMake macros in private build trees while curl runs.
// Each worker only publishes finished results, never a cache from another build.
internal sealed class ParallelProbes
{
    const string ReviewedScript = "7FF9952E197BE67ABC6A73174CAFBFFB9325BAB477419D42270AC1623BBA56A3";
    const string ReviewedMacro = "861A941A11C51A4850D3AD6DD494ED95EAF0BF54F504C9102A6B20A10E8DA306";
    const string ReviewedStub = "32F18B0B8E4CD29FB70E07D5AD1873F6A930CAF3816F3F2CC379EB550460BCF4";
    static readonly Regex Check = new(@"^CHECK_FUNCTION_EXISTS(?:_GLIBC)?\([a-z0-9_]+ (HAVE_[A-Z0-9_]+)\)$", RegexOptions.CultureInvariant);
    internal static string[] Checks(IEnumerable<string> lines) => lines.Where(s => Check.IsMatch(s)).ToArray();
    internal static int Workers(int jobs) => Math.Clamp(jobs - 1, 0, 2);

    readonly string folder;
    readonly int count;
    public string Hook => Path.Combine(folder, "import.cmake");

    ParallelProbes(string folder, int count) => (this.folder, this.count) = (folder, count);

    public static ParallelProbes? Prepare(string work, int jobs, ForgeLog log)
    {
        int count = Workers(jobs);
        if (count == 0 || work.Contains(';') || File.Exists(Path.Combine(work, "out", "CMakeCache.txt"))) return null;
        try
        {
            string lib = Path.Combine(work, "src", "third_party", "libarchive");
            string script = Path.Combine(lib, "CMakeLists.txt");
            if (!File.Exists(script) || Paths.Hash(script) != ReviewedScript ||
                Paths.Hash(Path.Combine(lib, "build", "cmake", "CheckFuncs.cmake")) != ReviewedMacro ||
                Paths.Hash(Path.Combine(lib, "build", "cmake", "CheckFuncs_stub.c.in")) != ReviewedStub)
                return null;
            string[] checks = Checks(File.ReadLines(script));
            if (checks.Length != 87) return null;
            var probes = new ParallelProbes(Path.Combine(work, "probes-" + Guid.NewGuid().ToString("N")[..8]), count);
            Directory.CreateDirectory(probes.folder);
            for (int i = 0; i < count; i++)
            {
                var group = checks.Where((_, n) => n % count == i).ToArray();
                var dir = Path.Combine(probes.folder, i.ToString());
                Directory.CreateDirectory(dir);
                File.WriteAllLines(Path.Combine(dir, "CMakeLists.txt"), new[] { Project }.Concat(group));
                File.WriteAllLines(Path.Combine(dir, "keys.txt"), group.Select(s => Check.Match(s).Groups[1].Value));
            }
            File.WriteAllText(probes.Hook, Import);
            return probes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warn("Parallel probes unavailable. Using standard configuration. " + ex.Message);
            return null;
        }
    }

    public Task Run(ToolSet tools, IDictionary<string, string> env, ForgeLog log, CancellationToken ct)
    {
        log.Info($"Running {count} CMake probe workers alongside the main configuration.");
        return Task.WhenAll(Enumerable.Range(0, count).Select(async i =>
        {
            var dir = Path.Combine(folder, i.ToString());
            try
            {
                int result = await Processes.Run(tools.CMake!, ["-S", dir, "-B", Path.Combine(dir, "out"), "-G", "Ninja",
                    "-DCMAKE_BUILD_TYPE=RelWithDebInfo", "-DCMAKE_TRY_COMPILE_CONFIGURATION=Release",
                    "-DCMAKE_MAKE_PROGRAM=" + tools.Ninja], dir, ct, _ => { }, env);
                if (result == 0) File.WriteAllText(Path.Combine(dir, "ready"), "");
                else log.Warn($"Probe worker {i} exited with {result}. CMake will run its checks normally.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception ex) { log.Warn($"Probe worker {i} unavailable. Using standard checks. " + ex.Message); }
        }));
    }

    const string Project = """
        cmake_minimum_required(VERSION 3.20)
        get_filename_component(src "${CMAKE_CURRENT_SOURCE_DIR}/../../src" ABSOLUTE)
        set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
        set(CMAKE_USER_MAKE_RULES_OVERRIDE "${src}/laf/cmake/c_flag_overrides.cmake")
        project(SpriteForgeProbes C)
        if(NOT MSVC OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
          message(FATAL_ERROR "Unsupported toolchain")
        endif()
        set(CMAKE_C_FLAGS_RELEASE "${CMAKE_C_FLAGS_RELEASE} /Oi")
        include("${src}/third_party/libarchive/build/cmake/CheckFuncs.cmake")
        """;

    // An empty INTERNAL entry is a real negative check. load_cache drops those
    // entries, so read only the two allowed forms as data. Never overwrite a
    // previous subproject's result. Missing or late results fall through.
    const string Import = """
        function(sf_import_checks)
          set(count 0)
          foreach(index RANGE 0 1)
            set(dir "${CMAKE_CURRENT_LIST_DIR}/${index}")
            if(EXISTS "${dir}/ready")
              file(STRINGS "${dir}/keys.txt" keys REGEX "^HAVE_[A-Z0-9_]+$")
              file(STRINGS "${dir}/out/CMakeCache.txt" entries REGEX "^HAVE_[A-Z0-9_]+:INTERNAL=1?$")
              foreach(entry IN LISTS entries)
                if(entry MATCHES "^(HAVE_[A-Z0-9_]+):INTERNAL=(1?)$")
                  set(key "${CMAKE_MATCH_1}")
                  set(value "${CMAKE_MATCH_2}")
                else()
                  continue()
                endif()
                if(key IN_LIST keys AND NOT DEFINED ${key})
                  set(${key} "${value}" CACHE INTERNAL "C function checked by SpriteForge")
                  math(EXPR count "${count} + 1")
                endif()
              endforeach()
            endif()
          endforeach()
          message(STATUS "Reused ${count} parallel C function checks for libarchive")
        endfunction()
        sf_import_checks()
        """;
}
