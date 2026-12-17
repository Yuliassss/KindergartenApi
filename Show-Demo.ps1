# Quick local demo. Uses the same collection as Postman.
$ErrorActionPreference = 'Stop'
$collection = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'KindergartenApi.postman_collection.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$variables = @{}
foreach ($variable in $collection.variable) { $variables[$variable.key] = $variable.value }
$variables.birthDate = "$((Get-Date).Year - 4)-01-01"

function Expand-CollectionValue([string] $Value) {
    [regex]::Replace($Value, '\{\{(\w+)\}\}', {
        param($match)
        $variables[$match.Groups[1].Value]
    })
}

foreach ($item in $collection.item) {
    $request = $item.request
    $params = @{ Uri = (Expand-CollectionValue $request.url); Method = $request.method; TimeoutSec = 5; UseBasicParsing = $true }
    if ($request.auth.type -eq 'bearer') {
        $params.Headers = @{ Authorization = 'Bearer ' + (Expand-CollectionValue $request.auth.bearer[0].value) }
    }
    if ($request.body) {
        $params.ContentType = 'application/json; charset=utf-8'
        $params.Body = [Text.Encoding]::UTF8.GetBytes((Expand-CollectionValue $request.body.raw))
    }
    try {
        $response = Invoke-WebRequest @params
        $status = [int] $response.StatusCode
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        $status = [int] $_.Exception.Response.StatusCode
    }
    $test = $item.event[0].script.exec[0]
    $expected = [int] ([regex]::Match($test, 'HTTP (\d+)').Groups[1].Value)
    if ($status -ne $expected) { throw "$($item.name) - expected $expected, got $status" }
    if ($status -eq 200 -and $request.url.EndsWith('/auth/login')) {
        $login = [Text.Encoding]::UTF8.GetString($params.Body) | ConvertFrom-Json
        $session = $response.Content | ConvertFrom-Json
        if ($session.role -ine $login.username -or !$session.token) { throw 'Incorrect login response' }
        $variables[($login.username + 'Token')] = $session.token
    }
    if ($status -eq 201) {
        $id = ($response.Content | ConvertFrom-Json).id
        if ($request.url.EndsWith('/groups')) { $variables.groupId = $id }
        else { $variables.childId = $id }
    }
    Write-Host "$status  $($item.name)" -ForegroundColor Green
}
Write-Host "$($collection.item.Count) HTTP status checks passed." -ForegroundColor Green
