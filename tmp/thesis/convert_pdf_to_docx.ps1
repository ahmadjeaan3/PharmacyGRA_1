$ErrorActionPreference = 'Stop'
$sourcePdf = 'C:\Users\Re\Desktop\4_6012809611441085368.pdf'
$outputDocx = 'C:\Users\Re\source\repos\PharmacyGRA_1\tmp\thesis\thesis_imported.docx'
$statusFile = 'C:\Users\Re\source\repos\PharmacyGRA_1\tmp\thesis\conversion_status.txt'

$word = $null
$document = $null
try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    $word.DisplayAlerts = 0
    $document = $word.Documents.Open($sourcePdf, $false, $true)
    $document.SaveAs2($outputDocx, 16)
    [System.IO.File]::WriteAllText($statusFile, "completed`r`n$outputDocx")
}
catch {
    [System.IO.File]::WriteAllText($statusFile, "failed`r`n$($_.Exception.ToString())")
}
finally {
    if ($document) { $document.Close($false) }
    if ($word) { $word.Quit() }
    [System.GC]::Collect()
    [System.GC]::WaitForPendingFinalizers()
}
