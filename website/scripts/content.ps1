$ErrorActionPreference = 'Stop'
$previous = $env:LYRIC_HOVER_CONTENT_TOKEN
try {
  if (!$previous) {
    $file = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LyricHoverContent\production.dpapi'
    $secret = Get-Content -LiteralPath $file | ConvertTo-SecureString
    $env:LYRIC_HOVER_CONTENT_TOKEN = [Net.NetworkCredential]::new('', $secret).Password
  }
  node "$PSScriptRoot/content.mjs" @args
  if ($LASTEXITCODE) { throw 'Content command failed' }
} finally {
  $env:LYRIC_HOVER_CONTENT_TOKEN = $previous
}
