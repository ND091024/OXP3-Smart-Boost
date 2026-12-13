using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace OXP3Boost
{
    internal sealed class ConsoleBoostStore : IDisposable
    {
        // OneXConsole 0.10.4-fix3. The CPU settings panel loads this row on show.
        internal static readonly string DefaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "gamerzone", "db", "core.db");
        private const string Library = "winsqlite3.dll";
        private const int Row = 100, Done = 101;
        private IntPtr db;

        private ConsoleBoostStore(string path, bool writable)
        {
            // OPEN_READWRITE has no CREATE flag. A missing OEM DB must stay missing.
            int rc = sqlite3_open_v2(Bytes(path), out db, writable ? 2 : 1, IntPtr.Zero);
            try {
                Check(rc);
                Check(sqlite3_busy_timeout(db, 450));
                Run("PRAGMA trusted_schema=OFF", false);
            } catch { Dispose(); throw; }
        }

        private static byte[] Bytes(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
        private static void Check(int rc)
        {
            if (rc == 5 || rc == 6) throw new IOException(AppLang.T(0,"콘솔 설정 저장 중 · 잠시 후 재시도합니다."));
            if (rc != 0) throw new IOException(AppLang.T(1,"원엑스콘솔 설정 DB 접근 실패 (SQLite ") + rc + ").");
        }

        private string Run(string sql, bool scalar)
        {
            IntPtr statement = IntPtr.Zero;
            try {
                Check(sqlite3_prepare_v2(db, Bytes(sql), -1, out statement, IntPtr.Zero));
                int rc = sqlite3_step(statement);
                if (!scalar && rc == Done) return null;
                if (scalar && rc == Row) {
                    var result = Marshal.PtrToStringUni(sqlite3_column_text16(statement, 0));
                    rc = sqlite3_step(statement);
                    if (rc == Done) return result;
                    if (rc == Row) throw new IOException(AppLang.T(2,"원엑스콘솔 설정이 여러 개여서 대상 행을 식별할 수 없습니다."));
                }
                if (rc != Row && rc != Done) Check(rc);
                throw new IOException(AppLang.T(3,"원엑스콘솔 CPU 설정 형식이 예상과 다릅니다."));
            } finally { if (statement != IntPtr.Zero) sqlite3_finalize(statement); }
        }

        private bool ReadChecked()
        {
            const string schema = "SELECT count(*) FROM main.sqlite_master WHERE type='table' AND name='setting' " +
                "AND lower(ltrim(sql)) LIKE 'create table%' AND NOT EXISTS " +
                "(SELECT 1 FROM main.sqlite_master WHERE type='trigger' AND lower(tbl_name)='setting')";
            if (Run(schema, true) != "1" ||
                Run("SELECT version FROM main.SysTable WHERE tableName='setting'", true) != "88")
                throw new IOException(AppLang.T(4,"확인된 OneXConsole CPU 설정 구조와 다릅니다."));
            string value = Run("SELECT CASE WHEN typeof(cpuBoost)='integer' THEN cpuBoost ELSE -1 END FROM main.setting", true);
            if (value != "0" && value != "1") throw new IOException(AppLang.T(5,"콘솔 CPU 부스트 저장값을 확인할 수 없습니다."));
            return value == "1";
        }

        internal static bool Read(string path)
        {
            using (var store = new ConsoleBoostStore(path, false)) return store.ReadChecked();
        }

        internal static void Sync(string path, bool on, Action applyPower, Func<bool> wanted)
        {
            using (var store = new ConsoleBoostStore(path, true)) {
                store.Run("BEGIN IMMEDIATE", false);
                bool before = store.ReadChecked();
                if (!wanted()) throw new IOException(AppLang.T(6,"게임 상태 변경 · 전환 보류"));
                if (before != on) {
                    store.Run(on ? "UPDATE main.setting SET cpuBoost=1 WHERE cpuBoost=0" :
                        "UPDATE main.setting SET cpuBoost=0 WHERE cpuBoost=1", false);
                    if (sqlite3_changes(store.db) != 1) throw new IOException(AppLang.T(7,"콘솔 설정 행 변경을 확인하지 못했습니다."));
                }
                // Other connections continue to see the previous row until power has been applied.
                applyPower();
                if (!wanted()) throw new IOException(AppLang.T(8,"게임 상태 변경 · 전환 재확인 대기"));
                store.Run("COMMIT", false);
            }
            if (Read(path) != on) throw new IOException(AppLang.T(9,"원엑스콘솔 저장값 재확인 실패"));
        }

        public void Dispose()
        {
            // Closing also rolls back an unfinished transaction.
            if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; }
        }
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_busy_timeout(IntPtr db,int ms);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int bytes,out IntPtr stmt,IntPtr tail);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern IntPtr sqlite3_column_text16(IntPtr stmt,int index);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_changes(IntPtr db);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)] private static extern int sqlite3_close(IntPtr db);
    }
}
