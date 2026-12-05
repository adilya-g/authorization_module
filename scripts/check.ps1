param([string]$GatewayUrl = 'http://localhost:5070')

$ErrorActionPreference = 'Stop'
$GatewayUrl = $GatewayUrl.TrimEnd('/')

function Send-Request {
    param([string]$Method, [string]$Path, $Body)
    $parameters = @{
        Uri = "$GatewayUrl$Path"
        Method = $Method
        UseBasicParsing = $true
        TimeoutSec = 30
    }
    if ($script:accessToken) {
        $parameters.Headers = @{ Authorization = "Bearer $script:accessToken" }
    }
    if ($null -ne $Body) {
        $parameters.ContentType = 'application/json; charset=utf-8'
        $parameters.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json))
    }
    try {
        $response = Invoke-WebRequest @parameters
        $content = if ($response.Content) { $response.Content | ConvertFrom-Json } else { $null }
        return @{ Status = [int]$response.StatusCode; Body = $content }
    }
    catch {
        if ($null -eq $_.Exception.Response) { throw }
        return @{ Status = [int]$_.Exception.Response.StatusCode; Body = $null }
    }
}

function Check-Status {
    param([string]$Name, $Response, [int]$Expected)
    if ($Response.Status -ne $Expected) {
        throw "$Name : expected $Expected, received $($Response.Status)"
    }
    Write-Host "OK: $Name ($Expected)"
}

$email = 'check-' + [guid]::NewGuid().ToString('N') + '@example.com'
$password = [guid]::NewGuid().ToString('N') + '!Aa1'
$user = @{ FirstName = 'Alice'; LastName = 'Smith'; Email = $email; RawPassword = $password }
$userId = $null
$script:accessToken = $null
$productId = $null

try {
    Check-Status 'Gateway' (Send-Request GET '/health') 200
    $response = Send-Request POST '/api/auth/register' $user
    $userId = $response.Body.userId
    Check-Status 'Registration' $response 200
    Check-Status 'Duplicate email' (Send-Request POST '/api/auth/register' $user) 409

    $invalid = $user.Clone()
    $invalid.FirstName = 'A' * 101
    Check-Status 'Name longer than 100' (Send-Request POST '/api/auth/register' $invalid) 400
    $invalid = $user.Clone()
    $invalid.Email = 'not-an-email'
    Check-Status 'Invalid email' (Send-Request POST '/api/auth/register' $invalid) 400

    $login = Send-Request POST '/api/auth/login' @{ email = $email; password = $password }
    Check-Status 'Login' $login 200
    $script:accessToken = $login.Body.accessToken
    if (-not $script:accessToken) { throw 'Login did not return an access token' }
    Check-Status 'Wrong password' (Send-Request POST '/api/auth/login' @{ email = $email; password = 'wrong-password' }) 401
    Check-Status 'Period without timezone' (Send-Request GET '/api/users/created/period?startDate=2020-01-01&endDate=2100-01-01') 200
    Check-Status 'Updated period without timezone' (Send-Request GET '/api/users/updated/period?startDate=2020-01-01&endDate=2100-01-01') 200
    Check-Status 'Reversed period' (Send-Request GET '/api/users/created/period?startDate=2027-01-01&endDate=2026-01-01') 400

    Check-Status 'Edit user' (Send-Request PUT '/api/auth/user' @{ UserId = $userId; FirstName = 'Updated'; LastName = 'Smith'; Email = $email }) 200
    Check-Status 'Password after editing' (Send-Request POST '/api/auth/login' @{ email = $email; password = $password }) 200

    $product = @{ Name = 'Temporary check product'; Price = 10; StockQuantity = 2; Category = 'Checks' }
    $response = Send-Request POST '/api/products' $product
    $productId = $response.Body.id
    Check-Status 'Product without description' $response 201
    $before = Send-Request GET "/api/products/$productId"
    Check-Status 'Read product' $before 200
    $product.Id = $productId
    $product.Name = 'Updated check product'
    Check-Status 'Edit product without description' (Send-Request PUT "/api/products/$productId" $product) 200
    $after = Send-Request GET "/api/products/$productId"
    if ($before.Body.createdAt -ne $after.Body.createdAt) { throw 'CreatedAt changed after editing' }
    Check-Status 'Read products by IDs' (Send-Request GET "/api/products/by-ids?ids=$productId") 200

    Write-Host 'All checks passed.'
}
finally {
    if ($null -ne $productId) {
        Check-Status 'Delete temporary product' (Send-Request DELETE "/api/products/$productId") 200
    }
    if ($null -ne $userId) {
        Check-Status 'Delete temporary user' (Send-Request DELETE "/api/auth/user/$userId") 200
    }
}
