Run source\build.cmd on Windows x64 with .NET Framework 4.8 to compile the app, checks, and microbenchmark.
Replay.cmd separately uses a simulation with the CPU watcher code and mock OS functions. It does not operate the actual device.
Preview.cs uses production drawing routines with fixed layout rectangles and synthetic sample data. It is not part of the app.
MigrationTest.cs, DbTest.cs and typography.cs are fixture sources from the development environment. Migration requires an isolated temporary profile. DbTest requires a temporary SQLite fixture and a test-only path override. Never run it against a real console database.
The measured time in costs-results.txt is a policy-only microbenchmark. CPU times below clock resolution may be reported as zero. Device-level resource measurements are in resources.csv after actual use.
