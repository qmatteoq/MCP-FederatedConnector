# Hosts the persistent "customerdatamcp" dev tunnel on port 5000.
#
# Works around two confirmed devtunnel CLI bugs:
#   * #641 - bare-name commands fail with "An item with the same key has already
#            been added. Key: host". Workaround: always use the cluster-qualified
#            tunnel ID (e.g. "customerdatamcp.euw") and keep the tunnel single-port.
#   * #642 - "create" can place the tunnel in a different cluster. We resolve the
#            actual cluster-qualified ID from "devtunnel list" instead of assuming one.
#
# The CLI prints a "Welcome to dev tunnels!" banner before output on the first call
# in a fresh shell, which breaks "-j | ConvertFrom-Json". We parse the plain text
# output with a regex instead, which simply ignores the banner lines.

$ErrorActionPreference = 'Stop'
$tunnelName = 'customerdatamcp'

function Resolve-TunnelId {
    devtunnel list 2>$null |
        Select-String -Pattern "$tunnelName\.\S+" |
        ForEach-Object { $_.Matches[0].Value } |
        Select-Object -First 1
}

$id = Resolve-TunnelId

if (-not $id) {
    Write-Host "Tunnel '$tunnelName' not found - creating it..."
    devtunnel create $tunnelName --allow-anonymous --expiration 30d | Out-Null
    $id = Resolve-TunnelId
    if (-not $id) { throw "Failed to create tunnel '$tunnelName'." }
    devtunnel port create $id -p 5000 --protocol http | Out-Null
}

Write-Host "Hosting tunnel: $id"
devtunnel host $id
