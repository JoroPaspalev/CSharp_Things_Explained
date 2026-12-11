<# # 1. Свързваме се към нашия C# софтуерен сървър на порт 44444

# New-Object System.Net.Sockets.TcpClient('127.0.0.1', 44444):
	# Това е моментът, в който клиентът набира номера и слуша как телефонът звъни. 
	# В мрежовия свят това задейства т.нар. TCP 3-way handshake (тристепенното ръкостискане):
	# Клиентът праща пакет: „Искам да се свържа!“ (SYN)
	# Сървърът отговаря: „Чух те, разрешавам!“ (SYN-ACK)
	# Клиентът потвърждава: „Разбрахме се, започваме!“ (ACK)
# $c e TcpClient обект - Самият TcpClient отговаря само за управлението на връзката (отваряне, затваряне,
	# проверка дали сме свързани). Той обаче не знае как да чете и пише данни сам.
# $c.GetStream() — прави нещо много конкретно: тя ти дава „слушалката и микрофона“ на тази отворена връзка.
	# За да изпратиш или получиш информация през тази отворена връзка, ти трябва обектът NetworkStream, който предоставя два # основни метода: 
	# $s.Write(...) (Микрофонът): Превръща твоя текст в байтове и ги „изстрелва“ през тръбата към сървъра.
	# $s.Read(...) (Слушалката):  Чака сървърът да върне байтове по тръбата и ги прочита, за да можеш да ги превърнеш обратно в текст.


$c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 44444)
$s = $c.GetStream()

# 2. Подготвяме списък с типични FTP команди, които клиентите пращат
$ftpCommands = @(
    "USER anonymous",
    "PASS guest@example.com",
    "SYST",
    "PWD",
    "QUIT"
)

# 3. Изпращаме ги една по една с малко пауза между тях
foreach ($cmd in $ftpCommands) {
    # Добавяме каретка и нов ред (\r\n), което е стандартният завършек в мрежовите протоколи
    $msg = [System.Text.Encoding]::UTF8.GetBytes("$cmd`r`n")
    $s.Write($msg, 0, $msg.Length)
    $s.Flush()
    
    Write-Host "Изпратена команда към сървъра: $cmd" -ForegroundColor Cyan
	
# Създаваш буфер за входящите данни
	$buffer = New-Object byte[] 1024

# Четеш отговора, който сървърът е върнал със stream.Write
	$bytesRead = $s.Read($buffer, 0, $buffer.Length)

# Превръщаш получените байтове в текст и го принтираш на екрана
	$responseMessage = [System.Text.Encoding]::UTF8.GetString($buffer, 0, $bytesRead)
	Write-Host "Отговор от сървъра: $responseMessage"

    Start-Sleep -Milliseconds 3000
}

# 4. Затваряме връзката
$c.Close() #>

########################################################################################################################

# Настройки за връзка със сървъра

try {
    # Свързване към C# FTP сървъра
    $client = New-Object System.Net.Sockets.TcpClient("127.0.0.1", 44444)
    $stream = $client.GetStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $writer = New-Object System.IO.StreamWriter($stream)
    $writer.AutoFlush = $true

    Write-Host "`nГотово за въвеждане на команди! Въведи QUIT за изход.`n" -ForegroundColor Yellow

    # Безкраен цикъл, който чака да въведеш команда от клавиатурата
    while ($true) {
        # Read-Host === Console.ReadLine() - спира изпълнението и чака да въведеш текст и да натиснеш Enter
        $inputCommand = Read-Host "Въведи команда"

        # Прескачаме, ако просто си натиснал Enter без да пишеш нищо
        if ([string]::IsNullOrWhiteSpace($inputCommand)) {
            continue
        }

        # Пращаме командата (напр. PWD) към C# сървъра
        $writer.WriteLine($inputCommand)

        # Прочитаме отговора от C# сървъра
        $serverResponse = $reader.ReadLine()
        Write-Host "Server: $serverResponse" -ForegroundColor Cyan

        # Ако въведеш QUIT, затваряме връзката и излизаме от цикъла
        if ($inputCommand.Trim().ToUpper() -eq "QUIT") {
			Write-Host "Вие въведохте QUIT командата, затова прекъсваме връзкката със сървъра!"
            break
        }
    }
}
catch {
    Write-Host "Грешка при връзката: $_" -ForegroundColor Red
}
finally {
    # Чистим ресурсите
    if ($null -ne $reader) { $reader.Close() }
    if ($null -ne $writer) { $writer.Close() }
    if ($null -ne $client) { $client.Close() }
    Write-Host "Връзката е затворена." -ForegroundColor Gray
}