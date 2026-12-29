#!/usr/bin/env bash
# 把 Windows 上备份的 InstantDeliveryDb.bak 恢复到 Linux 的 SQL Server container 里。
# 用法：先起一个名叫 sql 的 container，把 baseline/ 只读挂到 /bak，再 PW=... bash migrator/restore.sh
set -euo pipefail
q() { docker exec -e SQLCMDPASSWORD="$PW" sql /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -h -1 -W -s '|' "$@"; }

for i in $(seq 60); do q -Q 'SELECT 1' >/dev/null 2>&1 && break; [ "$i" = 60 ] && { docker logs --tail 30 sql; exit 1; }; sleep 2; done

# .bak 里记的是 C:\Users\...：每个文件都要用 MOVE 换成 Linux 路径
moves=$(q -Q "SET NOCOUNT ON; RESTORE FILELISTONLY FROM DISK = N'/bak/InstantDeliveryDb.bak'" |
  awk -F'|' 'NF > 2 { printf ", MOVE N'\''%s'\'' TO N'\''/var/opt/mssql/data/%s.%s'\''", $1, $1, ($3 == "L" ? "ldf" : "mdf") }')
[ -n "$moves" ] || { echo "读不出 .bak 里的文件清单"; exit 1; }
q -Q "RESTORE DATABASE InstantDeliveryDb FROM DISK = N'/bak/InstantDeliveryDb.bak' WITH REPLACE$moves"

got=$(q -d InstantDeliveryDb -Q "SET NOCOUNT ON; SELECT (SELECT COUNT(*) FROM Packages), (SELECT COUNT(*) FROM AspNetUsers)")
echo "包裹|账号 = $got"
[ "$got" = "200|108" ]
