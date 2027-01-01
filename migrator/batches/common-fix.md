## 每一批修 bug 都适用

1. 只改本批写明的行为，其他一律不动。发现别的问题，不要改，写进最后说明。
2. 正确行为由人定，写在本批的“要求”里。`docs/端点清单.md` 的“批 16 的决定”是出处，其他条目属于别的批次，不要顺手做。
3. 基线测试里，录下本批这些 bug 的 `KnownBug_` 用例已经不再运行；其他用例和 golden 不变，必须仍然通过。
4. 代码里说明“照录的 bug”的注释，修好以后要一起改掉。
5. 不改表结构，不加列：测试每次都恢复冻结的数据库，加的列会消失。不改 `InstantDelivery.Model`、`InstantDelivery.Common` 的公开类型。
6. 代码里不许出现密码、密钥、连接串。新文件一律 UTF-8。
7. 只读本批要用的文件。长文件用 `rg` 找到位置，再读那一段。命令输出很长时接 `| tail -60`。

## 验收

先用 `dotnet build src/InstantDelivery.slnx` 确认能编译，再运行 `bash migrator/verify.sh --api > /tmp/v.log 2>&1; tail -100 /tmp/v.log`，约需几分钟，最后一行要有“API 通过”。你没有改前端，所以不用跑完整的 `verify.sh`，外层程序会替你跑。

SQL Server 已经起好，连接串在环境变量 `BASELINE_SQL` 里（没有指定数据库）。验收会反复把数据库 `InstantDeliveryDb` 恢复成冻结的样子，所以你可以随便改里面的数据。

最后用几句话说明：每条要求改在哪，哪些地方你不确定。
