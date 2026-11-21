$targetUrl = "file:///D:/Ahmed%20Gamal/ProjectSan3ty/documentation/San3ty_Viva_Questions_And_Answers.html"
$outputPdf = "D:\Ahmed Gamal\ProjectSan3ty\documentation\San3ty_Viva_Questions_And_Answers.pdf"
$artifactDest = "C:\Users\ACS - WIN 10\.gemini\antigravity\brain\b36c9989-6f06-41fd-a277-3f716dff4130\San3ty_Viva_Questions_And_Answers.pdf"

$arg1 = "--headless=new"
$arg2 = "--no-sandbox"
$arg3 = "--disable-gpu"
$arg4 = "--print-to-pdf=""$outputPdf"""

Write-Output "Running Chrome headless to compile PDF..."
$proc = Start-Process -FilePath "C:\Program Files\Google\Chrome\Application\chrome.exe" -ArgumentList $arg1, $arg2, $arg3, $arg4, $targetUrl -RedirectStandardError "D:\Ahmed Gamal\ProjectSan3ty\chrome_err.txt" -PassThru -Wait

Write-Output "Exit code: $($proc.ExitCode)"
if (Test-Path "D:\Ahmed Gamal\ProjectSan3ty\chrome_err.txt") {
    Get-Content "D:\Ahmed Gamal\ProjectSan3ty\chrome_err.txt"
}

if (Test-Path $outputPdf) {
    $size = (Get-Item $outputPdf).Length
    Write-Output "SUCCESS: PDF created at $outputPdf (Size: $size bytes)"
    Copy-Item $outputPdf $artifactDest -Force
    Write-Output "Copied to Artifacts: $artifactDest"
} else {
    Write-Error "PDF compilation failed!"
}
