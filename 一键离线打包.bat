@echo off
setlocal
chcp 65001 >nul
title PersonTrack 一键离线打包
rem 从批处理所在目录发布，避免双击快捷方式时工作目录不正确。
pushd "%~dp0" || goto failed
echo 正在生成 PersonTrack 离线包，下载依赖时请保持联网。
pwsh.exe -NoLogo -NoProfile -File ".\scripts\Publish-PersonTrack.ps1" -Offline
if errorlevel 1 (
    popd
    goto failed
)
popd
echo 打包成功，请在 artifacts\release 目录中查看上方列出的 ZIP 文件。
pause
exit /b 0

:failed
echo 打包失败，请检查上方错误信息。打包电脑需要 PowerShell 7、.NET SDK、Python 3.12 和 VC++ 运行库。
pause
exit /b 1
