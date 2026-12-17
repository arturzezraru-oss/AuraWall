$ErrorActionPreference = 'Stop'
$xml = @"
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <URI>\AuraWall_FastStart</URI>
  </RegistrationInfo>
  <Principals>
    <Principal id="Author">
      <UserId>S-1-5-21-1390129685-484945029-2412426836-1001</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <Priority>4</Priority>
    <IdleSettings>
      <StopOnIdleEnd>true</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
  </Settings>
  <Triggers>
    <LogonTrigger>
      <UserId>OKYMA\artur</UserId>
    </LogonTrigger>
  </Triggers>
  <Actions Context="Author">
    <Exec>
      <Command>C:\gemini wok\AuraWall\bin\AuraWall.exe</Command>
      <Arguments>--minimized</Arguments>
      <WorkingDirectory>C:\gemini wok\AuraWall\bin</WorkingDirectory>
    </Exec>
  </Actions>
</Task>
"@
$tmp = Join-Path $env:TEMP 'AuraWall_FastStart_Elevated.xml'
[System.IO.File]::WriteAllText($tmp, $xml, [System.Text.Encoding]::Unicode)
Stop-Process -Name AuraWall -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 400
schtasks /Create /TN "AuraWall_FastStart" /XML $tmp /F | Out-Null
Remove-Item $tmp -Force -ErrorAction SilentlyContinue
schtasks /Run /TN "AuraWall_FastStart" | Out-Null
