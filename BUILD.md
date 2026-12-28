# Reproduce the release

Use the [matching source ZIP](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1-Source.zip) for the fixed 5400-second BotStop build. Check its SHA-256 against [the release manifest](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/SHA256.txt) before building.

Use the .NET 10 SDK, Python 3.10+ and a local stock SPT 5.0.0 installation. The reference build used SDK 10.0.405 on Windows x64. Use an unmodified database and the exact sources from this release. The build does not require Fika, a server process, a profile, or a NuGet feed.

Run from the extracted source directory. Replace the example runtime path with the directory containing SPTarkov.Server.Core.dll.

~~~powershell
python package.py "D:\SPT\SPT_Runtime"
~~~

The script builds Mod, runs the console tests with local location data, then writes both archives and SHA256.txt to dist. The server installation is read only. Use the same SDK, runtime references, source bytes and Python compression environment to compare archive bytes. The independent test executable is excluded from the player ZIP.

The test suite is pinned to the released preset. To try other values, edit the installed JSON files in a disposable server copy. For a fork, review the preset assertions, update the source links and review LICENSE.md before publishing. Keep the complete corresponding source available under the same terms for public modifications.

## 中文

请下载 [固定 5400 秒停刷的对应源码包](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1-Source.zip)，核对 SHA-256 后解压。在源码目录运行上面的命令，参数指向自备 SPT 5.0.0 的 SPT_Runtime 目录。需要 .NET 10 SDK 和 Python 3.10 或更高版本。脚本只读本地运行库和地图数据，先编译并执行预设回归检查，再输出玩家包、源码包及校验值。无需 Fika、存档或联网还原第三方包。生成文件在 dist 目录。自定义服主参数请修改测试服的 JSON，不要直接改源码包的回归基准。

Build the distribution DLL against 5.0.0 to keep the minimum assembly reference at 5.0.0. Run the same tests against a separate 5.0.1 runtime for patch compatibility.

分发版使用 5.0.0 编译，以便两个版本都能加载。可在独立副本使用 5.0.1 运行相同的测试。
