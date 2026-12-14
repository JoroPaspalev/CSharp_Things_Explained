using System.Net;
using System.Net.Sockets;
using System.Text;
using TestLibrary;

namespace SofwareServer
{
	internal class Program
	{
		/// <summary>
		/// Каква е разликата между отваряне на TCP връзка и изпращане на данни по нея?
		/// 
		/// Разликата между отварянето на TCP връзка и изпращането на данни по нея е фундаментална и може да се сравни с телефонен разговор:
		///Отваряне на TCP връзка(Handshake / Набиране и вдигане на слушалката):
		///Това е първоначалният процес на изграждане на контакт между клиента и сървъра(известен в TCP като Three-way handshake).
		///Клиентът праща сигнал „искам да се свържа“, сървърът отговаря „разрешавам“, и клиентът потвърждава.
		///В този момент все още не се обменят никакви полезни данни(никакви съобщения, файлове или заявки). 
		///Създава се само защитен и надежден комуникационен канал(мрежова пътека) между двете машини.
		///Точно този етап чака методът AcceptTcpClient().
		///Изпращане на данни по нея(Разговорът):
		///Това се случва след като връзката вече е успешна и отворена.
		///През вече изградения канал(обекта TcpClient и неговия NetworkStream) двете страни започват да си подават пакети с реална информация(например текст, заявки, команди като в нашия пример с stream.Read и stream.Write).
		///Данните могат да текат и в двете посоки, колкото пъти е необходимо, докато една от страните не затвори връзката.
		/// </summary>
		/// <param name="args"></param>
		static void Main(string[] args)
		{
			Console.OutputEncoding = Encoding.UTF8;

			int port = 44444;
			TcpListener listener = new TcpListener(IPAddress.Any, port);

			var dog = new Dog("Шаро", 3);

			dog.Bark();

			try
			{
        // listener.Start() — Сървърът започва да „слуша“ на зададения порт (напр. 44444) и заявява пред операционната система: „Всички входящи пакети към този порт са мои!“.
        listener.Start(); // Казва на операционната система: "Аз съм на този порт 44444 и оттук нататък чакам някой да ми звънне."
        Console.WriteLine($"Сървъра е стартиран и слуша на порт {port}");

				// Външен цикъл: чака нови клиенти
				while (true)
				{
          //.AcceptTcpClient() е точката на „задържане“ (блокиране) в кода.
          // Той казва на програмата: „Спри дотук и изчакай на този ред, докато някой клиент
          // не се опита да се свърже с порт 1111.“ Действа както Console.ReadLine()
          // AcceptTcpClient() не чака да се изпрати конкретно съобщение, а чака самото установяване
          // на мрежова връзка (клиентът да се свърже към порта).
          // В момента, в който връзката бъде осъществена, методът се отключва и ви връща обекта TcpClient,
          // който представлява „канала“ към този конкретен клиент.
          // След това, използвайки получения TcpClient и неговия мрежов поток (NetworkStream),
          // вашата програма вече може да чете самите съобщения (както е направено в кода с stream.Read).

          // Всеки път, когато нов клиент се свърже към вашия сървър и методът AcceptTcpClient() се отключи, операционната система създава
          // и ви връща нов, напълно отделен обект TcpClient, който съответства само и единствено на този конкретен клиент.
          // Ако към вашия сървър се свързат 5 различни клиента едновременно, вие ще получите 5 различни обекта TcpClient(по един за всеки канал)

          //Какво ви дава като функционалност TcpClient?
          //Този обект е вашият „дистанционен контролер“ за връзката с конкретния клиент.Основните неща, които можете да правите с него, са:
          //GetStream(): Взема мрежовия поток(NetworkStream).Чрез него реално четете входящите съобщения(stream.Read) и изпращате отговори към този клиент(stream.Write).
          //Close()(или Dispose()): Затваря връзката с този клиент и освобождава заетите мрежови ресурси, когато приключите работа с него.
          //Connected: Проверява дали клиентът все още е свързан или връзката е прекъсната.
          //Client.RemoteEndPoint: Позволява ви да разберете IP адреса и порт номера на самия клиент, който се е свързал към вас.

          // listener.AcceptTcpClient() — Сървърът чака някой реален клиент да звънне. Когато клиентът се свърже, този метод „вдига слушалката“ и създава отделен канал за комуникация с него.
          TcpClient client = listener.AcceptTcpClient();

					Console.WriteLine("TCP клиент се свърза.");

          // От client обекта мога да си взема Stream-а, а чрез stream-а мога да чета и пиша данни към клиента.
          //using (NetworkStream stream = client.GetStream())
          //{
          //	byte[] buffer = new byte[1024];
          //	int bytesRead = stream.Read(buffer, 0, buffer.Length); // Прочети 1024 байта от stream-а на клиента и ги запиши в buffer променливата, като нулата казва почни от index нула на масива buffer.
          //	string requestData = Encoding.UTF8.GetString(buffer, 0, bytesRead);
          //	Console.WriteLine($"Получените данни са: {requestData}");


          //	string serverResponse = "Здрасти, аз съм софтуерния сървър на JP - т.е. програмата която постоянно слуша на порт 44444";
          //	byte[] responseBytes = Encoding.UTF8.GetBytes(serverResponse);
          //	stream.Write(responseBytes, 0, responseBytes.Length);
          //}

          using (NetworkStream stream = client.GetStream())
          {
            byte[] buffer = new byte[1024];

            // 🔄 Вътрешен цикъл за четене на многократни съобщения от същия клиент
            while (true)
            {
              int bytesRead = stream.Read(buffer, 0, buffer.Length);
							// Трите параметъра означават:
							// 1.buffer – масивът, в който ще бъдат записани прочетените данни от стрийма.
							// 2. 0(offset) – индексът в buffer, от който да започне записването.
							// 3.buffer.Length(count) – максималният брой байтове, които да бъдат прочетени от стрийма и записани в масива.
							// Методът се опитва да прочете максимум 1024 байта, а bytesRead показва колко байта действително са прочетени.
							// Важно уточнение: Read() не гарантира, че ще прочете всичките 1024 байта. Може да прочете например само 500 и да върне 500.

							// Ако bytesRead е 0, това означава, че клиентът е затворил връзката от неговата страна.
							// bytesRead = 0 е официалният сигнал от операционната система (TCP FIN пакет), че другата страна е затворила „телефонната слушалка“ (client.Close() или приключване на програмата).
							// Клиентът вика $c.Close() -> тогава stream.Read се събужда и връща 0, което ти казва: „Връзката е прекъсната, излизаме от цикъла“.
							if (bytesRead == 0)
              {
                Console.WriteLine("Клиентът затвори връзката.");
                break;
              }

              string requestData = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
              Console.WriteLine($"Получените данни са: {requestData}");

              // Проверка дали клиентът праща QUIT за изход
              if (requestData.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
              {
                string byeResponse = "221 Goodbye.\r\n";
                byte[] byeBytes = Encoding.UTF8.GetBytes(byeResponse);
                stream.Write(byeBytes, 0, byeBytes.Length);
                break; // Излизаме от вътрешния цикъл
              }

              // Връщаме примерен отговор за съответната команда
              string serverResponse = $"OK: Received -> {requestData}\r\n";
              byte[] responseBytes = Encoding.UTF8.GetBytes(serverResponse);
              stream.Write(responseBytes, 0, responseBytes.Length);
            }
          }

          client.Close();
				}

			}
			catch (Exception ex)
			{
				Console.WriteLine($"Възникна грешка: {ex.Message}");
			}


		}
	}
}


// Това ми е TCP клиента в PowerShell, който се свързва към сървъра и му праща съобщениe
//$c = New - Object System.Net.Sockets.TcpClient('127.0.0.1', 44444)
//$s = $c.GetStream()
//$msg = [System.Text.Encoding]::UTF8.GetBytes("Здрасти от клиента")
//$s.Write($msg, 0, $msg.Length); $s.Flush()
//$buf = New - Object byte[] 1024
//$n = $s.Read($buf, 0, $buf.Length)
//[System.Text.Encoding]::UTF8.GetString($buf, 0, $n)
//$c.Close()

// Използвай този скрипт файл - tcp_client.ps1 за TCP клиент
// Използвай този скрипт файл - ftp_client.ps1 за FTP клиент
// И двата файла са в папката на проекта
// Извикват се през Powershell така:  D:\...\SofwareServer> ./tcp_client.ps1 или  D:\...\SofwareServer> ./ftp_client.ps1
