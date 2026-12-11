$c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 44444)
$s = $c.GetStream()

$msg = [System.Text.Encoding]::UTF8.GetBytes("Здрасти от клиента")
$s.Write($msg, 0, $msg.Length)
$s.Flush()

$buf = New-Object byte[] 1024
$n = $s.Read($buf, 0, $buf.Length)

[System.Text.Encoding]::UTF8.GetString($buf, 0, $n)

$c.Close()