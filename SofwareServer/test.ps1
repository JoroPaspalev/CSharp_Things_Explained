# 1. Набираме номера (отваряме TCP връзката)
$c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 44444)

# 2. Вземаме "тръбата" за пренос на данни
$s = $c.GetStream()

# 3. Използваме тръбата ($s), за да ИЗПРАТИМ байтове
$msg = [System.Text.Encoding]::UTF8.GetBytes("USER anonymous`r`n")
$s.Write($msg, 0, $msg.Length)  # <--- Тук реално данните потичат по мрежата!