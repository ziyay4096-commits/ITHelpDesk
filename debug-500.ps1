Continue = ''Stop''
try {
    Invoke-RestMethod -Uri http://localhost:5001/api/tickets?page=1&pageSize=5
}
catch {
    Write-Host (Type: {0} -f .Exception.GetType().FullName)
    if (.Exception.Response -ne ) {
        Write-Host (StatusCode: {0} -f .Exception.Response.StatusCode.value__)
         = New-Object System.IO.StreamReader(.Exception.Response.GetResponseStream())
         = .ReadToEnd()
        Write-Host 
    }
    else {
        Write-Host ''Response is null''
        Write-Host .Exception.Message
    }
}