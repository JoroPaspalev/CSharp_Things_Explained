using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SoftwareServerAsBackgroundService
{
  public class MyFtpServerWorker : BackgroundService
  {
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
      Console.OutputEncoding = Encoding.UTF8;

      int port = 44444;
      TcpListener listener = new TcpListener(IPAddress.Any, port);     

      try
      {
        // listener.Start() — Сървърът започва да „слуша“ на зададения порт (напр. 44444) и заявява пред операционната система: „Всички входящи пакети към този порт са мои!“.
        listener.Start(); // Казва на операционната система: "Аз съм на този порт 44444 и оттук нататък чакам някой да ми звънне."
        Console.WriteLine($"Сървъра е стартиран и слуша на порт {port}");

        // Външен цикъл: чака нови клиенти
        while (!stoppingToken.IsCancellationRequested)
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
          TcpClient client = await listener.AcceptTcpClientAsync(stoppingToken);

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
