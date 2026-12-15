@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
"%fx%\csc.exe" /nologo /target:winexe /resource:Settings.xaml,Settings.xaml /r:System.Windows.Forms.dll /r:System.Drawing.dll /codepage:65001 /optimize+ /platform:anycpu /win32icon:KeyView.ico /out:MeowKeys.exe /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\WindowsBase.dll" /r:"%fx%\System.Xaml.dll" KeyView.cs Pet.cs Settings.cs Life.cs Friends.cs Studio.cs Board.cs Desktop.cs MotionBoard.cs Care.cs Tabs.cs ImeBubbles.cs
exit /b %errorlevel%
