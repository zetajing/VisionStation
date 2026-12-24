$ErrorActionPreference = 'Stop'
# 启动 PersonTrack.AI 服务（127.0.0.1:8765）。优先使用包内嵌入式 Python。
$root = $PSScriptRoot
$embedded = Join-Path $root 'python\python.exe'
$py = if (Test-Path -LiteralPath $embedded) { $embedded } else { 'python' }
$main = Join-Path $root 'app\AI\main.py'
$model = Join-Path $root 'app\AI\models\yolo11s.pt'
if (-not (Test-Path -LiteralPath $main)) { throw '未找到 app\AI\main.py。' }
if (-not (Test-Path -LiteralPath $model)) { throw '未找到 app\AI\models\yolo11s.pt。' }
& $py $main --host 127.0.0.1 --port 8765 --model $model
