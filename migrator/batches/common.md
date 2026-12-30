## 每一批都适用

1. 新代码只放在 `src/` 下。老目录、`baseline/`、`migrator/`、`src/level.txt` 都不许动。以前各批已经合并的代码，只在本批确实需要时才改，并在最后说明里写出改了什么、为什么。
2. **行为和老的完全一样，包括 bug。** 老系统的回答录在 `baseline/golden/`，每个文件是一个请求的状态码和正文。`KnownBug_` 开头的测试是有意照录的 bug，不要修。发现新的可疑之处，不要改，写进最后说明。
3. 工程文件只写必要的属性、`PackageReference`、`ProjectReference`。不要写 `Target`、`Import`、`Condition`、`$(...)`。包和版本只能用“可用的包”里列的。不要开 `Nullable`。
4. JSON 只用 `Newtonsoft.Json`，不要用 `System.Text.Json`。
5. 代码里不许出现密码、密钥、连接串，测试用的也不行。它们都从配置读。唯一的例外是批 2 `SeedData` 里种子账号的密码，老代码里就有，照搬。
6. 新文件一律 UTF-8。
7. 只读本批要用的文件，不要把整个仓库读一遍。长文件用 `rg` 找到位置，再读那一段。命令输出很长时接 `| tail -60`。

## 验收

运行 `bash migrator/verify.sh > /tmp/v.log 2>&1; tail -100 /tmp/v.log`，最后一行要有“验收通过”。它会构建 `src`，再在真的 SQL Server 上跑本批和以前各批的全部检查，约需几分钟，所以先用 `dotnet build src/InstantDelivery.slnx` 确认能编译。

SQL Server 已经起好，连接串在环境变量 `BASELINE_SQL` 里（没有指定数据库）。验收会反复把数据库 `InstantDeliveryDb` 恢复成冻结的样子，所以你可以随便改里面的数据。

最后用几句话说明：做了什么，哪些地方和老代码的写法不同，哪些地方你不确定。
