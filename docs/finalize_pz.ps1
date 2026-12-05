# Finalizes the explanatory note: copies the generated .docx next to this script,
# updates the table of contents in Word, saves it and exports a PDF copy.
# Usage: powershell -File finalize_pz.ps1   (after: node build_pz.js)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Get-ChildItem (Join-Path $here 'build') -Filter '*.docx' | Where-Object { $_.Name -notlike '~$*' } | Select-Object -First 1
$docx = Join-Path $here $src.Name
$pdf = [System.IO.Path]::ChangeExtension($docx, '.pdf')
Copy-Item $src.FullName $docx -Force

$w = New-Object -ComObject Word.Application
try {
    $w.Visible = $false
    $w.DisplayAlerts = 0
    $d = $w.Documents.Open($docx, $false, $false, $false)
    $d.Repaginate()
    $toc = $d.TablesOfContents.Item(1)
    $toc.Update()
    $d.Repaginate()
    $toc.UpdatePageNumbers()
    $d.Save()
    $pages = $d.ComputeStatistics(2)
    $d.ExportAsFixedFormat($pdf, 17)
    $d.Close($false)
    "pages: $pages"
} finally {
    $w.Quit()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($w)
}
