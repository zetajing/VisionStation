$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
$taskAi = Join-Path $taskRoot 'src\PersonTrack.AI'
$taskModel = Join-Path $taskAi 'models\yolo11s.pt'
if (-not (Test-Path -LiteralPath $taskModel)) {
    throw '未找到 models\yolo11s.pt。请先把 YOLO11s 模型放到 src\PersonTrack.AI\models\ 目录。'
}
Push-Location $taskAi
try {
    & python main.py --host 127.0.0.1 --port 8765 --model $taskModel
}
finally {
    Pop-Location
}
