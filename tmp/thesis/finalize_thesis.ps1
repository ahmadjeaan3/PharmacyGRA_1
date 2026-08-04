$ErrorActionPreference = 'Stop'

$docxPath = 'C:\Users\Re\source\repos\PharmacyGRA_1\output\documents\أطروحة_مشروع_حياة_دوائية_مصححة.docx'
$pdfDir = 'C:\Users\Re\source\repos\PharmacyGRA_1\output\pdf'
$pdfPath = Join-Path $pdfDir 'أطروحة_مشروع_حياة_دوائية_مصححة.pdf'

New-Item -ItemType Directory -Force -Path $pdfDir | Out-Null

$word = $null
$document = $null
try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    $word.DisplayAlerts = 0
    $document = $word.Documents.Open($docxPath, $false, $false)

    $document.Repaginate()
    [void]$document.Fields.Update()
    foreach ($toc in $document.TablesOfContents) {
        [void]$toc.Update()
    }
    $document.Repaginate()
    [void]$document.Fields.Update()
    foreach ($toc in $document.TablesOfContents) {
        [void]$toc.UpdatePageNumbers()
    }

    $document.Save()
    $document.ExportAsFixedFormat(
        $pdfPath,
        17,
        $false,
        0,
        0,
        1,
        $document.ComputeStatistics(2),
        0,
        $true,
        $true,
        1,
        $true,
        $true,
        $false
    )

    Write-Output $docxPath
    Write-Output $pdfPath
    Write-Output ("Pages=" + $document.ComputeStatistics(2))
}
finally {
    if ($document -ne $null) {
        $document.Close($false)
        [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($document)
    }
    if ($word -ne $null) {
        $word.Quit()
        [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($word)
    }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
}
