param(
    [ValidateSet("local", "staging", "production")]
    [string]$Target = "local",

    [string]$BaseUrl,

    [switch]$Verbose
)

$arguments = @("test/test_api.py", "--target=$Target")

if ($Verbose) {
    $arguments += "-v"
}

if ($BaseUrl) {
    $arguments += "--base-url=$BaseUrl"
}

python -m pytest @arguments
exit $LASTEXITCODE